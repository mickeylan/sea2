param([string]$Evidence = 'Builds/OriginalUiEvidence/opening-logo-manifest.json')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path (Join-Path $root 'Assets/Scripts/OriginalOpeningLogo.cs')
$script:checks = 0
function Check([bool]$condition, [string]$name) {
    if (-not $condition) { throw "FAIL: $name" }
    $script:checks++
}
function Hex([byte[]]$bytes) { [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant() }
function Reject([scriptblock]$action) {
    try { & $action } catch {
        $e = $_.Exception
        while ($e.InnerException) { $e = $e.InnerException }
        if ($e -is [ArgumentOutOfRangeException]) { $script:checks++; return }
        throw
    }
    throw 'FAIL: invalid input accepted'
}
if (-not [IO.Path]::IsPathRooted($Evidence)) { $Evidence = Join-Path $root $Evidence }
if (-not (Test-Path -LiteralPath $Evidence)) {
    throw 'Missing static fixture: run python tools/Trace-OriginalOpeningLogo.py first (read-only originals).'
}
# This test checks C#/fixture consistency, NOT original-binary authenticity.
# Regenerate with Trace-OriginalOpeningLogo.py immediately beforehand for source evidence.
$fixture = Get-Content -LiteralPath $Evidence -Raw | ConvertFrom-Json
Check ($fixture.kind -eq 'bounded-static-logo-count-model-not-player') 'fixture scope'
Check ($fixture.sources.'OPEN.EXE' -eq '5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc') 'OPEN identity'
Check ($fixture.sources.'OPGRAPH.LZW' -eq 'cfc68c0208eb962b110154d781c8c1672c2151170e5dbee9ade1b36b77ea6ef4') 'OPGRAPH identity'
Check ($fixture.sources.'FMDRV.COM' -eq 'eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe') 'driver identity'
Check ($fixture.openBodies.Count -eq 21 -and $fixture.driverBodiesComAddresses.Count -eq 5) 'static body coverage only'
Check (-not $fixture.draw.displayOriginKnown) 'do not claim display origin'
Check ([Sea2.Prototype.OpeningCountdown]::PitDivisor -eq $fixture.timer.pitDivisor) 'startup divisor4096 not teardown65536'
Check ([Sea2.Prototype.OpeningCountdown]::PhaseIncrement -eq $fixture.timer.phaseIncrement) 'phase increment53'
Check ((Hex ([Sea2.Prototype.OriginalOpeningLogo]::Target($false))) -ceq $fixture.firstBrgHex) 'first target matches supplied fixture snapshot'
Check ((Hex ([Sea2.Prototype.OriginalOpeningLogo]::Target($true))) -ceq $fixture.secondBrgHex) 'second target matches supplied fixture snapshot'
Check ([Sea2.Prototype.OriginalOpeningLogo]::LogicalX -eq 216 -and [Sea2.Prototype.OriginalOpeningLogo]::LogicalY -eq 96) 'logical draw arguments'
Check ([Sea2.Prototype.OriginalOpeningLogo]::Width -eq 208 -and [Sea2.Prototype.OriginalOpeningLogo]::Height -eq 112) 'resource dimensions'
Check ([Sea2.Prototype.OriginalOpeningLogo]::VramPlaneOffset -eq ((96 + 40) * 80 + 27)) 'VRAM address not display Y'
# Independent imperative oracle, not the production closed-form implementation.
foreach ($phase in 0..255) {
    foreach ($value in @(0, 1, 4, 65535)) {
        $timer = New-Object Sea2.Prototype.OpeningCountdown($value, $phase)
        $p = $phase; $v = $value
        for ($i = 0; $i -lt 32; $i++) {
            $p += 53
            if ($p -ge 256) { $p -= 256; if ($v -gt 0) { $v-- } }
        }
        $timer.AdvanceInterrupts(32)
        Check ($timer.Value -eq $v -and $timer.Phase -eq $p) 'all phases IRQ arithmetic and zero saturation'
    }
}
foreach ($count in @(0, 1, 4, 60, 120, 65535)) {
    $timer = New-Object Sea2.Prototype.OpeningCountdown($count)
    $n = $timer.InterruptsUntilZero
    if ($n -gt 0) {
        $timer.AdvanceInterrupts($n - 1)
        Check ($timer.Value -eq 1) 'one IRQ early remains one'
        $timer.AdvanceInterrupts(1)
    }
    Check ($timer.Value -eq 0) 'expires exactly at derived IRQ'
}
$timer = New-Object Sea2.Prototype.OpeningCountdown(65535, 255)
$timer.AddRequest(1)
Check ($timer.Value -eq 0 -and $timer.Phase -eq 0) 'word wrap and phase reset'
$timer = New-Object Sea2.Prototype.OpeningCountdown(4, 255)
$timer.AddRequest(0)
Check ($timer.Value -eq 4 -and $timer.Phase -eq 0 -and $timer.InterruptsUntilZero -eq 20) 'add-zero still resets phase'
$timer.AdvanceInterrupts([int]::MaxValue)
Check ($timer.Value -eq 0 -and $timer.Phase -ge 0 -and $timer.Phase -lt 256) 'large batch does not overflow'
# Every IRQ boundary matches the separate Python translation; not CPU/runtime evidence.
$steps = @($fixture.events | Where-Object { $_.kind -eq 'palette' })
$waits = @($fixture.events | Where-Object { $_.kind -eq 'wait' })
$m = New-Object Sea2.Prototype.OriginalOpeningLogo
$stepIndex = -1; $waitIndex = -1; $requested = 0; $changed = 0
for ($irq = 0; $irq -le 750; $irq++) {
    if ($irq -gt 0) { Check ($m.AdvanceInterrupts(1) -eq 1) 'one IRQ consumed before completion' }
    while ($stepIndex + 1 -lt $steps.Count -and $steps[$stepIndex + 1].irqOffset -le $irq) {
        $stepIndex++
        if ($steps[$stepIndex].changed) { $changed++ }
    }
    while ($waitIndex + 1 -lt $waits.Count -and $waits[$waitIndex + 1].irqOffset -le $irq) {
        $waitIndex++; $requested += $waits[$waitIndex].request
    }
    $expectedPhase = if ($irq -lt 380) { 'FadeIn' } elseif ($irq -lt 670) { 'Hold' } elseif ($irq -lt 750) { 'Reveal' } else { 'Complete' }
    Check ((Hex ($m.CopyPalette())) -ceq $steps[$stepIndex].brgHex) 'palette matches independent fixture at IRQ'
    Check ($m.PaletteCalls -eq $stepIndex + 1 -and $m.ChangedSteps -eq $changed) 'changed flags include final no-change call'
    Check ($m.ElapsedInterrupts -eq $irq -and $m.RequestedCounts -eq $requested) 'elapsed IRQs and reset-per-wait requests'
    Check ($m.Phase.ToString() -eq $expectedPhase) 'stage timing matches bounded recipe'
}
Check ($m.RequestedCounts -eq 152 -and $m.PaletteCalls -eq 32 -and $m.ChangedSteps -eq 30) 'complete budget not whole intro duration'
Check ($m.AdvanceInterrupts(500) -eq 0 -and $m.ElapsedInterrupts -eq 750) 'completed slice does not consume next scene time'
$batch = New-Object Sea2.Prototype.OriginalOpeningLogo
Check ($batch.AdvanceInterrupts(1000) -eq 750 -and $batch.Phase.ToString() -eq 'Complete') 'batch overshoot returns consumed IRQs'
Check ((Hex ($batch.CopyPalette())) -ceq (Hex ($m.CopyPalette()))) 'batch and incremental results agree'
$partial = New-Object Sea2.Prototype.OriginalOpeningLogo
Check ($partial.AdvanceInterrupts(0) -eq 0 -and $partial.ElapsedInterrupts -eq 0) 'zero advancement'
$copy = $partial.CopyPalette(); $copy[7] = 15
Check ($partial.CopyPalette()[7] -eq 1) 'palette defensive copy'
$copy = [Sea2.Prototype.OriginalOpeningLogo]::Target($false); $copy[7] = 0
Check ([Sea2.Prototype.OriginalOpeningLogo]::Target($false)[7] -eq 11) 'target defensive copy'
Reject { New-Object Sea2.Prototype.OpeningCountdown(-1) }
Reject { New-Object Sea2.Prototype.OpeningCountdown(0, 256) }
Reject { $timer.AddRequest(65536) }
Reject { $timer.AdvanceInterrupts(-1) }
Reject { $m.AdvanceInterrupts(-1) }
foreach ($image in $fixture.previews) {
    $path = Join-Path (Split-Path -Parent $Evidence) $image.path
    Check ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -eq $image.sha256) 'preview identity not runtime fidelity'
}
Write-Host "PASS opening C# bounded model: $script:checks assertions; 751 IRQ boundaries; no original execution or real-time Player claim"
