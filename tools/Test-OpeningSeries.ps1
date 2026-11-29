param([string]$Evidence = 'Builds/OriginalUiEvidence/opening-series-manifest.json')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path @((Join-Path $root 'Assets/Scripts/OriginalOpeningLogo.cs'),
    (Join-Path $root 'Assets/Scripts/OriginalOpeningSeries.cs'))
$script:checks = 0
function Check([bool]$condition, [string]$name) {
    if (-not $condition) { throw "FAIL: $name" }; $script:checks++
}
function Hex([byte[]]$bytes) { [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant() }
function Sha([byte[]]$bytes) {
    $h = [Security.Cryptography.SHA256]::Create()
    try { Hex ($h.ComputeHash($bytes)) } finally { $h.Dispose() }
}
function Reject([scriptblock]$action) {
    try { & $action } catch {
        $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }
        if ($e -is [ArgumentException]) { $script:checks++; return }; throw
    }
    throw 'FAIL: invalid input accepted'
}
if (-not [IO.Path]::IsPathRooted($Evidence)) { $Evidence = Join-Path $root $Evidence }
# Derived fixture/model consistency only; separate Python audit authenticates originals.
$f = Get-Content -LiteralPath $Evidence -Raw | ConvertFrom-Json
$folder = Split-Path -Parent $Evidence
Check ($f.kind -eq 'bounded-series56bf-57ce-threeplane-conditional-not-player') 'fixture scope'
foreach ($a in $f.artifacts) {
    Check ((Get-FileHash -LiteralPath (Join-Path $folder $a.path) -Algorithm SHA256).Hash.ToLowerInvariant() -eq $a.sha256) 'derived artifact SHA'
}
[byte[]]$first = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-series-part0.indices'))
[byte[]]$second = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-series-part1.indices'))
Check ($first.Length -eq 8064 -and (Sha $first) -eq 'f32702ed56bc67a6b81acf92141f8dbd29335a381166c00d2e6db04afcba55f8') 'first raw-tail decoded identity'
Check ($second.Length -eq 15360 -and (Sha $second) -eq '74a5b064477300c6eedfd18bc13cf38fbe6d1892df01ddac38b685be14be6914') 'second raw-tail decoded identity'
$rawSha = Sha ([IO.File]::ReadAllBytes((Join-Path $folder 'opening-series-RAW-VRAM.indices')))
[byte[]]$expected = New-Object byte[] 307200
# Independent row-copy oracle, cleared entry: both lower3-plane rectangles,
# ALL pixels including opaque zeros and unchanged surrounding memory.
foreach ($y in 0..55) { [Buffer]::BlockCopy($first, $y * 144, $expected, (172 + $y) * 640 + 248, 144) }
foreach ($y in 0..39) { [Buffer]::BlockCopy($second, $y * 384, $expected, (228 + $y) * 640 + 128, 384) }
Check ((Sha $expected) -eq $rawSha) 'all307200 indices agree independent rectangle oracle'
$clearSha = Sha (New-Object byte[] 307200)
$m = New-Object Sea2.Prototype.OriginalOpeningSeries($first, $second)
$first[0] = 7; $second[0] = 6
Check ((Sha ($m.CopyRawIndices())) -eq $rawSha) 'constructor copies both input resources'
$colors = @($f.events | Where-Object { $_.kind -in @('palette', 'stage', 'clear', 'complete') })
$waits = @($f.events | Where-Object { $_.kind -eq 'wait' })
$ci = -1; $wi = -1; $requests = 0; $calls = 0; $changed = 0; $fades = 0; $fadeChanged = 0
foreach ($irq in 0..1700) {
    if ($irq -gt 0) { Check ($m.AdvanceInterrupts(1) -eq 1) 'one consumed IRQ' }
    while ($ci + 1 -lt $colors.Count -and $colors[$ci + 1].irqOffset -le $irq) {
        $ci++
        if ($colors[$ci].kind -eq 'palette') {
            $calls++
            if ($colors[$ci].changed) { $changed++ }
            if ($colors[$ci].stage -eq 'FadeOut') {
                $fades++
                if ($colors[$ci].changed) { $fadeChanged++ }
            }
        }
    }
    while ($wi + 1 -lt $waits.Count -and $waits[$wi + 1].irqOffset -le $irq) {
        $wi++; $requests += $waits[$wi].request
    }
    $phase = if ($irq -lt 380) { 'FadeIn' } elseif ($irq -lt 670) { 'BetweenTargets' } elseif ($irq -lt 750) { 'Reveal' } elseif ($irq -lt 1330) { 'Hold' } elseif ($irq -lt 1410) { 'FadeOut' } elseif ($irq -lt 1700) { 'ClearHold' } else { 'Complete' }
    Check ($m.Phase.ToString() -eq $phase) '52a2/hold/fastfade/clearhold boundaries'
    Check ((Hex ($m.CopyPalette())) -ceq $colors[$ci].brgHex) 'every IRQ palette agrees separate Python model'
    Check ($m.ElapsedInterrupts -eq $irq -and $m.RequestedCounts -eq $requests) 'IRQ/request resets at all waits'
    Check ($m.PaletteCalls -eq $calls -and $m.ChangedCalls -eq $changed -and $m.FadeCalls -eq $fades -and $m.FadeChangedCalls -eq $fadeChanged) 'pre-step changed and final unchanged calls'
    if ($irq -in @(0, 379, 380, 669, 670, 749, 750, 1329, 1330, 1409, 1410, 1699, 1700)) {
        $want = if ($irq -lt 1410) { $rawSha } else { $clearSha }
        Check ((Sha ($m.CopyRawIndices())) -eq $want) '13critical full307200index snapshots including clearbefore60wait'
    }
}
Check ($m.RequestedCounts -eq 348 -and $m.ElapsedInterrupts -eq 1700 -and $m.PaletteCalls -eq 48 -and $m.ChangedCalls -eq 45 -and $m.FadeCalls -eq 16 -and $m.FadeChangedCalls -eq 15) 'terminal conditional budget'
Check ($m.AdvanceInterrupts([int]::MaxValue) -eq 0) 'terminal overshoot not consumed'
$first = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-series-part0.indices'))
$second = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-series-part1.indices'))
foreach ($chunk in @(2, 7, 31, 500, [int]::MaxValue)) {
    $batch = New-Object Sea2.Prototype.OriginalOpeningSeries($first, $second)
    $total = 0
    while ($batch.Phase.ToString() -ne 'Complete') { $total += $batch.AdvanceInterrupts($chunk) }
    Check ($total -eq 1700 -and $batch.ElapsedInterrupts -eq 1700 -and $batch.RequestedCounts -eq 348) 'chunk independence/terminal overshoot'
    Check ((Sha ($batch.CopyRawIndices())) -eq $clearSha -and (Hex ($batch.CopyPalette())) -eq ('00' * 48)) 'terminal clear black'
}
$initial = New-Object Sea2.Prototype.OriginalOpeningSeries($first, $second)
$copy = $initial.CopyRawIndices(); $copy[172 * 640 + 248] = 6
Check ((Sha ($initial.CopyRawIndices())) -eq $rawSha) 'raw snapshot defensive copy'
$copy = $initial.CopyPalette(); $copy[0] = 15
Check ($initial.CopyPalette()[0] -eq 0) 'palette defensive copy'
Check ($initial.AdvanceInterrupts(0) -eq 0 -and $initial.ElapsedInterrupts -eq 0) 'zero advance'
Check ([Sea2.Prototype.OriginalOpeningSeries]::FirstPlaneByteOffset -eq (172 * 80 + 31) -and [Sea2.Prototype.OriginalOpeningSeries]::SecondPlaneByteOffset -eq (228 * 80 + 16)) 'raw offsets not visible origin'
Reject { New-Object Sea2.Prototype.OriginalOpeningSeries($null, $second) }
Reject { New-Object Sea2.Prototype.OriginalOpeningSeries($first, $null) }
Reject { New-Object Sea2.Prototype.OriginalOpeningSeries((New-Object byte[] 8063), $second) }
Reject { New-Object Sea2.Prototype.OriginalOpeningSeries($first, (New-Object byte[] 15359)) }
$bad = [byte[]]$first.Clone(); $bad[0] = 8
Reject { New-Object Sea2.Prototype.OriginalOpeningSeries($bad, $second) }
$bad = [byte[]]$second.Clone(); $bad[0] = 8
Reject { New-Object Sea2.Prototype.OriginalOpeningSeries($first, $bad) }
Reject { $initial.AdvanceInterrupts(-1) }
Write-Host "PASS opening series C#: $script:checks assertions;1701IRQ boundaries;13x307200raw snapshots;conditional FILE palette/not Player/display/BIOS/runtime proof"
