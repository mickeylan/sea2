param([switch]$Player)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path @('OriginalOpeningLogo.cs','OriginalOpeningPresentation.cs','OriginalOpeningCredit.cs',
    'OriginalOpeningSeries.cs','OpeningPreviewSequence.cs' | ForEach-Object { Join-Path $root ('Assets/Scripts/' + $_) })
$script:checks = 0
function Check([bool]$condition,[string]$name) {
    if (-not $condition) { throw "FAIL: $name" }; $script:checks++
}
function Hex([byte[]]$data) { [BitConverter]::ToString($data).Replace('-','').ToLowerInvariant() }
function Sha([byte[]]$data) {
    $h=[Security.Cryptography.SHA256]::Create()
    try { Hex ($h.ComputeHash($data)) } finally { $h.Dispose() }
}
function Reject([scriptblock]$action) {
    try { & $action } catch {
        $e=$_.Exception;while($e.InnerException){$e=$e.InnerException}
        if($e -is [ArgumentException]){$script:checks++;return};throw
    };throw 'FAIL:invalid input accepted'
}
[byte[]]$bundle=[IO.File]::ReadAllBytes((Join-Path $root 'Assets/Resources/OriginalUi/OpeningPreview.bytes'))
$f=Get-Content -LiteralPath (Join-Path $root 'Builds/OriginalUiEvidence/opening-preview-assets.json') -Raw | ConvertFrom-Json
Check ($f.kind -eq 'explicit-silent-partial-opening-preview-assets-not-whole-intro') 'bundle scope'
Check ($bundle.Length -eq 61368 -and (Sha $bundle) -eq $f.sha256 -and $f.sha256 -eq [Sea2.Prototype.OpeningPreviewSequence]::BundleSha256) 'bundle exact source export identity'
foreach($a in $f.fields) {
    [byte[]]$part=New-Object byte[] $a.length
    [Buffer]::BlockCopy($bundle,$a.offset,$part,0,$a.length)
    Check ((Sha $part) -eq $a.sha256) 'fixed field identity'
}
$folder=Join-Path $root 'Builds/OriginalUiEvidence'
$fixtures=@('display','credit','series' | ForEach-Object {Get-Content -LiteralPath (Join-Path $folder ('opening-'+$_+'-manifest.json')) -Raw | ConvertFrom-Json})
$m=New-Object Sea2.Prototype.OpeningPreviewSequence(,$bundle)
# A caller cannot mutate queued later-stage resources.
$bundle[40000]=7
$stages=@('LogoSignature','ProductionCredit','SeriesCredit')
$offsets=@(0,1710,2525)
$ci=@(-1,-1,-1);$wi=@(-1,-1,-1);$request=@(0,0,0)
$colorEvents=@();$waitEvents=@()
foreach($fixture in $fixtures) {
    $colorEvents+=,@($fixture.events | Where-Object {$_.kind -in @('palette','stage','draw','clear','complete')})
    $waitEvents+=,@($fixture.events | Where-Object {$_.kind -eq 'wait'})
}
# Only13 full-buffer hashes; colors/counts are checked at EVERY integer IRQ.
$snapshots=@(0,749,750,1709,1710,1865,2445,2524,2525,3275,3855,3935,4225)
$rawNames=@('opening-logo-RAW-VRAM.indices','opening-logo-signature-RAW-VRAM.indices',
    'opening-credit-RAW-VRAM.indices','opening-series-RAW-VRAM.indices','opening-prefix-cleared-RAW-VRAM.indices')
$rawHashes=@($rawNames | ForEach-Object {Sha ([IO.File]::ReadAllBytes((Join-Path $folder $_)))})
foreach($irq in 0..4225) {
    if($irq -gt 0){Check ($m.AdvanceInterrupts(1) -eq 1) 'one consumed IRQ'}
    $stage=if($irq -lt 1710){0}elseif($irq -lt 2525){1}else{2}
    $local=$irq-$offsets[$stage]
    $events=$colorEvents[$stage];$waits=$waitEvents[$stage]
    while($ci[$stage]+1 -lt $events.Count -and $events[$ci[$stage]+1].irqOffset -le $local){$ci[$stage]++}
    while($wi[$stage]+1 -lt $waits.Count -and $waits[$wi[$stage]+1].irqOffset -le $local){
        $wi[$stage]++;$request[$stage]+=$waits[$wi[$stage]].request
    }
    $expectedSegment=if($irq -eq 4225){'Complete'}else{$stages[$stage]}
    Check ($m.Segment.ToString() -eq $expectedSegment -and $m.ElapsedInterrupts -eq $irq) 'slice boundary and IRQ'
    Check ((Hex ($m.CopyPalette())) -ceq $events[$ci[$stage]].brgHex) 'separate Python fixtures every IRQ palette'
    $before=if($stage -eq 0){0}elseif($stage -eq 1){348}else{515}
    Check ($m.RequestedCounts -eq ($before+$request[$stage])) 'concatenated per-wait request budget'
    if($irq -in $snapshots) {
        $ri=if($irq -lt 750){0}elseif($irq -lt 1710){1}elseif($irq -lt 2525){2}elseif($irq -lt 3935){3}else{4}
        Check ((Sha ($m.CopyRawIndices())) -eq $rawHashes[$ri]) 'critical full-buffer identities including instantaneous draw at transition'
    }
}
Check ($m.RequestedCounts -eq 863 -and $m.AdvanceInterrupts([int]::MaxValue) -eq 0) 'terminal budget/overshoot'
$bundle=[IO.File]::ReadAllBytes((Join-Path $root 'Assets/Resources/OriginalUi/OpeningPreview.bytes'))
foreach($chunk in @(2,7,31,500,[int]::MaxValue)) {
    $b=New-Object Sea2.Prototype.OpeningPreviewSequence(,$bundle);$total=0
    while($b.Segment.ToString() -ne 'Complete'){$total+=$b.AdvanceInterrupts($chunk)}
    Check ($total -eq 4225 -and $b.RequestedCounts -eq 863) 'batch independence/retained overshoot'
}
foreach($fps in @(20,60,144)) {
    $clock=New-Object Sea2.Prototype.OpeningPreviewClock;$n=0
    foreach($frame in 0..($fps*20)){$n+=$clock.AdvanceTo($frame/[double]$fps)}
    Check ($n -eq 4225) 'absolute engineering clock independent of frame rate'
}
$clock=New-Object Sea2.Prototype.OpeningPreviewClock
Check ($clock.AdvanceTo(0) -eq 0 -and $clock.AdvanceTo(1) -eq 291 -and $clock.AdvanceTo(1) -eq 0) 'clock fractional carry/no duplicate time'
Reject {$clock.AdvanceTo(0.5)}
Reject {(New-Object Sea2.Prototype.OpeningPreviewClock).AdvanceTo([double]::NaN)}
Reject {(New-Object Sea2.Prototype.OpeningPreviewClock).AdvanceTo([double]::PositiveInfinity)}
Reject {New-Object Sea2.Prototype.OpeningPreviewSequence(,$null)}
Reject {New-Object Sea2.Prototype.OpeningPreviewSequence(,(New-Object byte[] 61367))}
$bad=[byte[]]$bundle.Clone();$bad[10000]=16
Reject {New-Object Sea2.Prototype.OpeningPreviewSequence(,$bad)}
Reject {$m.AdvanceInterrupts(-1)}
Check ([regex]::IsMatch('FAIL opening preview capture missing','(?m)^FAIL(?:\s|:)')) 'application FAIL stays rejected'
Check (-not [regex]::IsMatch('=== NVIDIA Nsight Aftermath crash handler FAILED to initialize ===','(?m)^FAIL(?:\s|:)')) 'distinct optional engine diagnostic not an application assertion'
Write-Host "PASS opening preview sequence:$script:checks assertions;4226IRQ boundaries;3conditional fragments/863requests;no whole-intro or music claim"
if(-not $Player){return}
$playerPath=Join-Path $root 'Builds/Windows/Sea2.exe'
$directory=Join-Path $root ('Builds/OpeningPreviewValidation/'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force -Path $directory | Out-Null
$log=Join-Path $directory 'player.log'
$started=[DateTime]::UtcNow
$p=Start-Process -FilePath $playerPath -ArgumentList @('-screen-width','1280','-screen-height','800','-screen-fullscreen','0',
    '-sea2OpeningPreview','-sea2OpeningPreviewSmokeDir',('"'+$directory+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(60000)){$p.Kill();throw 'Preview player timed out60s'}
$p.Refresh();Check ($p.ExitCode -eq 0) 'real preview Player exit0'
$content=Get-Content -LiteralPath $log -Raw
Check ($content.Contains('PASS Sea2 silent partial opening preview: real-time clock reached4225IRQs/863requests;5freshcaptures')) 'real clock/completion marker'
# App assertions use exact line-start FAIL, not NVIDIA's optional crash-handler
# "FAILED to initialize" diagnostic. Do not suppress application exceptions.
Check (-not [regex]::IsMatch($content,'(?m)^FAIL(?:\s|:)') -and -not $content.Contains('Exception:')) 'no application FAIL/exception marker'
Check (-not $content.Contains('Sea2 input ready')) 'ordinary menu/world Start suppressed in explicit preview only'
foreach($name in @('logo','logo-signature','production','series','finished')) {
    $file=Get-Item -LiteralPath (Join-Path $directory ($name+'.png'))
    Check ($file.Length -gt 1024 -and $file.LastWriteTimeUtc -ge $started) '5freshactualPlayer captures'
}
$matches=[regex]::Matches($content,'PREVIEW_CAPTURE name=([^ ]+) irq=(\d+) elapsedMs=(\d+) requests=(\d+) rawSha=([0-9a-f]+) palette=([0-9a-f]+) rect=([^\r\n]+)')
Check ($matches.Count -eq 5) 'all5livecheckpoint metadata records'
foreach($match in $matches) {
    $irq=[int]$match.Groups[2].Value;$seconds=[int]$match.Groups[3].Value/1000.0
    $expected=[Math]::Floor($seconds*1193182/4096.0)
    Check ([Math]::Abs([Math]::Min(4225,$expected)-$irq) -le 3) 'observed live clock matches nominal frequency within timing/log precision'
}
Write-Host "PASS real Windows SILENT PARTIAL preview:exit0,5freshcaptures/live clock;directory=$directory;pixel/visual checks separate,not full intro/music/nativeinput"
