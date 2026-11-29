param([string]$Evidence = 'Builds/OriginalUiEvidence/opening-display-manifest.json')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path @((Join-Path $root 'Assets/Scripts/OriginalOpeningLogo.cs'),
    (Join-Path $root 'Assets/Scripts/OriginalOpeningPresentation.cs'))
$script:checks = 0
function Check([bool]$condition, [string]$name) {
    if (-not $condition) { throw "FAIL: $name" }; $script:checks++
}
function Hex([byte[]]$bytes) { [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant() }
function Sha([byte[]]$bytes) {
    $hasher = [Security.Cryptography.SHA256]::Create()
    try { Hex ($hasher.ComputeHash($bytes)) } finally { $hasher.Dispose() }
}
function Reject([scriptblock]$action) {
    try { & $action } catch {
        $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }
        if ($e -is [ArgumentException]) { $script:checks++; return }; throw
    }
    throw 'FAIL: invalid input accepted'
}
if (-not [IO.Path]::IsPathRooted($Evidence)) { $Evidence = Join-Path $root $Evidence }
# This checks C#/fixture consistency, NOT original-binary authenticity.
# Run Trace-OriginalOpeningDisplay.py first for fixed-source hash/byte evidence.
$f = Get-Content -LiteralPath $Evidence -Raw | ConvertFrom-Json
$folder = Split-Path -Parent $Evidence
Check ($f.kind -eq 'bounded-raw-vram-logo-signature-not-display') 'fixture scope'
Check (-not $f.video.biosModeKnown -and -not $f.video.displayStartKnown) 'no chosen display mode/origin'
foreach ($item in $f.artifacts) {
    $path = Join-Path $folder $item.path
    Check ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -eq $item.sha256) 'artifact hash not original-runtime proof'
}
[byte[]]$a = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-subpicture0.indices'))
[byte[]]$b = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-subpicture1.indices'))
Check ($a.Length -eq 23296 -and $b.Length -eq 4992) 'two subpicture dimensions'
Check ((Sha $a) -eq '00548471bc26b6a1f429e26acb62aaca2eed2a1dda6371a1978570a85f0769e8') 'logo snapshot identity'
Check ((Sha $b) -eq 'c3c1e8838efc8a632ac6162c48558d05335d58fedf0d9b35f0079e015d64e0d5') 'signature snapshot identity'
$rawHashes = @{}
foreach ($name in @('opening-logo-RAW-VRAM.indices', 'opening-logo-signature-RAW-VRAM.indices', 'opening-prefix-cleared-RAW-VRAM.indices')) {
    $rawHashes[$name] = Sha ([IO.File]::ReadAllBytes((Join-Path $folder $name)))
}
$m = New-Object Sea2.Prototype.OriginalOpeningPresentation($a, $b)
# Mutating caller input must not alter either immediate logo or later signature draw.
$a[0] = 15; $b[0] = 15
$colors = @($f.events | Where-Object { $_.kind -eq 'palette' -or $_.kind -eq 'draw' -or $_.kind -eq 'clear' })
$waits = @($f.events | Where-Object { $_.kind -eq 'wait' })
$colorIndex = -1; $waitIndex = -1; $requests = 0; $fadeCalls = 0; $fadeChanged = 0
foreach ($irq in 0..1710) {
    if ($irq -gt 0) { Check ($m.AdvanceInterrupts(1) -eq 1) 'one IRQ consumed until clear' }
    while ($colorIndex + 1 -lt $colors.Count -and $colors[$colorIndex + 1].irqOffset -le $irq) {
        $colorIndex++
        if ($colors[$colorIndex].stage -eq 'FadeOut') {
            $fadeCalls++; if ($colors[$colorIndex].changed) { $fadeChanged++ }
        }
    }
    while ($waitIndex + 1 -lt $waits.Count -and $waits[$waitIndex + 1].irqOffset -le $irq) {
        $waitIndex++; $requests += $waits[$waitIndex].request
    }
    $expected = if ($irq -lt 750) { 'Logo' } elseif ($irq -lt 1330) { 'SignatureHold' } elseif ($irq -lt 1710) { 'FadeOut' } else { 'Cleared' }
    Check ($m.Phase.ToString() -eq $expected) 'draw/hold/fade/clear boundary'
    Check ((Hex ($m.CopyPalette())) -ceq $colors[$colorIndex].brgHex) 'palette at each IRQ matches separate Python recipe'
    Check ($m.ElapsedInterrupts -eq $irq -and $m.RequestedCounts -eq $requests) 'IRQ and reset-per-wait requests'
    Check ($m.FadeCalls -eq $fadeCalls -and $m.FadeChangedSteps -eq $fadeChanged) 'pre-step changed/final no-change accounting'
    if ($irq -in @(0, 749, 750, 1329, 1330, 1709, 1710)) {
        $name = if ($irq -lt 750) { 'opening-logo-RAW-VRAM.indices' } elseif ($irq -lt 1710) { 'opening-logo-signature-RAW-VRAM.indices' } else { 'opening-prefix-cleared-RAW-VRAM.indices' }
        Check ((Sha ($m.CopyRawIndices())) -eq $rawHashes[$name]) 'all307200 raw indices match at boundary,including retained logo and opaque background'
    }
}
Check ($m.RequestedCounts -eq 348 -and $m.ElapsedInterrupts -eq 1710 -and $m.FadeCalls -eq 16 -and $m.FadeChangedSteps -eq 15) 'bounded prefix complete budget'
Check ($m.AdvanceInterrupts(500) -eq 0 -and $m.ElapsedInterrupts -eq 1710) 'completed slice leaves next scene time unconsumed'
$a = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-subpicture0.indices'))
$b = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-subpicture1.indices'))
foreach ($chunk in @(2, 7, 31, 500, [int]::MaxValue)) {
    $batch = New-Object Sea2.Prototype.OriginalOpeningPresentation($a, $b)
    $total = 0
    while ($batch.Phase.ToString() -ne 'Cleared') { $total += $batch.AdvanceInterrupts($chunk) }
    Check ($total -eq 1710 -and $batch.RequestedCounts -eq 348) 'batch size independent,including overshoot'
    Check ((Sha ($batch.CopyRawIndices())) -eq $rawHashes['opening-prefix-cleared-RAW-VRAM.indices']) 'batch completes clear'
}
$copy = $m.CopyRawIndices(); $copy[0] = 15
Check ($m.CopyRawIndices()[0] -eq 0) 'raw state defensive copy'
$copy = $m.CopyPalette(); $copy[0] = 15
Check ($m.CopyPalette()[0] -eq 0) 'palette defensive copy'
$initial = New-Object Sea2.Prototype.OriginalOpeningPresentation($a, $b)
Check ($initial.AdvanceInterrupts(0) -eq 0 -and $initial.ElapsedInterrupts -eq 0) 'zero advance'
Check ([Sea2.Prototype.OriginalOpeningPresentation]::SignaturePlaneByteOffset -eq ((224 + 40) * 80 + 27)) 'raw signature address not display Y'
Check ([Sea2.Prototype.OriginalOpeningPresentation]::RawWidth -eq 640 -and [Sea2.Prototype.OriginalOpeningPresentation]::RawRows -eq 480) 'address span not visible resolution'
Reject { New-Object Sea2.Prototype.OriginalOpeningPresentation($null, $b) }
Reject { New-Object Sea2.Prototype.OriginalOpeningPresentation($a, $null) }
Reject { New-Object Sea2.Prototype.OriginalOpeningPresentation((New-Object byte[] 23295), $b) }
Reject { New-Object Sea2.Prototype.OriginalOpeningPresentation($a, (New-Object byte[] 4991)) }
$bad = [byte[]]$a.Clone(); $bad[0] = 16
Reject { New-Object Sea2.Prototype.OriginalOpeningPresentation($bad, $b) }
$bad = [byte[]]$b.Clone(); $bad[0] = 16
Reject { New-Object Sea2.Prototype.OriginalOpeningPresentation($a, $bad) }
Reject { $m.AdvanceInterrupts(-1) }
Write-Host "PASS opening presentation C#: $script:checks assertions;1711 IRQ boundaries;307200 raw indices at7 boundaries;not visible-display/native-input/intro acceptance"
