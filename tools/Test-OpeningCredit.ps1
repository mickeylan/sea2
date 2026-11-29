param([string]$Evidence = 'Builds/OriginalUiEvidence/opening-credit-manifest.json')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path @((Join-Path $root 'Assets/Scripts/OriginalOpeningLogo.cs'),
    (Join-Path $root 'Assets/Scripts/OriginalOpeningCredit.cs'))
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
# Fixture/model consistency ONLY. Run Trace-OriginalOpeningCredit.py separately
# for fixed original source hashes. FILE target is conditional, not runtime proof.
$f = Get-Content -LiteralPath $Evidence -Raw | ConvertFrom-Json
$folder = Split-Path -Parent $Evidence
Check ($f.kind -eq 'bounded-credit5657-56bf-conditional-file-palette-not-player') 'fixture scope'
foreach ($a in $f.artifacts) {
    Check ((Get-FileHash -LiteralPath (Join-Path $folder $a.path) -Algorithm SHA256).Hash.ToLowerInvariant() -eq $a.sha256) 'derived artifact identity'
}
[byte[]]$p = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-credit-subpicture3.indices'))
[byte[]]$target = 0..47 | ForEach-Object { [Convert]::ToByte($f.targetBrgHex.Substring(2 * $_, 2), 16) }
Check ($p.Length -eq 9600 -and (Sha $p) -eq '3ce3ac07452015fb77333759c10e82aa321241cfdc6e3400b35bcb187c9e8ebb') 'subpicture3 identity'
$rawSha = Sha ([IO.File]::ReadAllBytes((Join-Path $folder 'opening-credit-RAW-VRAM.indices')))
$clearSha = Sha (New-Object byte[] 307200)
$m = New-Object Sea2.Prototype.OriginalOpeningCredit($p, $target)
# Mutating caller arrays cannot change copied picture/target.
$p[0] = 15; $target[21] = 0
$colors = @($f.events | Where-Object { $_.kind -in @('palette', 'stage', 'clear') })
$waits = @($f.events | Where-Object { $_.kind -eq 'wait' })
$ci = -1; $wi = -1; $requests = 0; $ins = 0; $outs = 0; $changed = 0
foreach ($irq in 0..815) {
    if ($irq -gt 0) { Check ($m.AdvanceInterrupts(1) -eq 1) 'one consumed IRQ' }
    while ($ci + 1 -lt $colors.Count -and $colors[$ci + 1].irqOffset -le $irq) {
        $ci++
        if ($colors[$ci].kind -eq 'palette') {
            if ($colors[$ci].stage -eq 'FadeIn') { $ins++ } else { $outs++ }
            if ($colors[$ci].changed) { $changed++ }
        }
    }
    while ($wi + 1 -lt $waits.Count -and $waits[$wi + 1].irqOffset -le $irq) {
        $wi++; $requests += $waits[$wi].request
    }
    $phase = if ($irq -lt 155) { 'FadeIn' } elseif ($irq -lt 735) { 'Hold' } elseif ($irq -lt 815) { 'FadeOut' } else { 'Cleared' }
    Check ($m.Phase.ToString() -eq $phase) 'different fade-in/hold/fast fade-out boundaries'
    Check ((Hex ($m.CopyPalette())) -ceq $colors[$ci].brgHex) 'every IRQ color matches separate Python model'
    Check ($m.ElapsedInterrupts -eq $irq -and $m.RequestedCounts -eq $requests) 'IRQ/reset-per-wait requests'
    Check ($m.FadeInCalls -eq $ins -and $m.FadeOutCalls -eq $outs -and $m.ChangedCalls -eq $changed) 'pre-step changed/final unchanged counts'
    if ($irq -in @(0, 154, 155, 734, 735, 814, 815)) {
        $expected = if ($irq -lt 815) { $rawSha } else { $clearSha }
        Check ((Sha ($m.CopyRawIndices())) -eq $expected) 'all307200 indices unchanged until56bc clear'
    }
}
Check ($m.RequestedCounts -eq 167 -and $m.FadeInCalls -eq 16 -and $m.FadeOutCalls -eq 16 -and $m.ChangedCalls -eq 30) 'conditional file-target terminal budget'
Check ($m.AdvanceInterrupts(1000) -eq 0 -and $m.ElapsedInterrupts -eq 815) 'terminal overshoot left unconsumed'
$p = [IO.File]::ReadAllBytes((Join-Path $folder 'opening-credit-subpicture3.indices'))
foreach ($max in 0..15) {
    # Independent max-component closed form,including allblack target/no-change entry.
    [byte[]]$t = New-Object byte[] 48
    foreach ($i in 0..47) { $t[$i] = [byte]$max }
    $batch = New-Object Sea2.Prototype.OriginalOpeningCredit($p, $t)
    $hold = 10 * $max + 5
    Check ($batch.AdvanceInterrupts($hold) -eq $hold -and $batch.Phase.ToString() -eq 'Hold') 'max-component hold boundary'
    Check ((Hex ($batch.CopyPalette())) -ceq (Hex $t)) 'exact target at hold'
    Check ($batch.AdvanceInterrupts(580) -eq 580 -and $batch.Phase.ToString() -eq 'FadeOut') 'hold always120requests/580IRQs'
    $remaining = 5 * ($max + 1)
    Check ($batch.AdvanceInterrupts([int]::MaxValue) -eq $remaining -and $batch.Phase.ToString() -eq 'Cleared') 'fast fade final no-change consumes5IRQs'
    Check ($batch.RequestedCounts -eq (3 * $max + 122) -and $batch.ElapsedInterrupts -eq (15 * $max + 590)) 'independent formula including max0'
}
[byte[]]$target = 0..47 | ForEach-Object { [Convert]::ToByte($f.targetBrgHex.Substring(2 * $_, 2), 16) }
foreach ($chunk in @(2, 17, 500, [int]::MaxValue)) {
    $batch = New-Object Sea2.Prototype.OriginalOpeningCredit($p, $target)
    $total = 0
    while ($batch.Phase.ToString() -ne 'Cleared') { $total += $batch.AdvanceInterrupts($chunk) }
    Check ($total -eq 815 -and $batch.RequestedCounts -eq 167) 'chunk independence including overshoot'
}
$copy = $m.CopyRawIndices(); $copy[0] = 15
Check ($m.CopyRawIndices()[0] -eq 0) 'raw defensive copy'
$copy = $m.CopyPalette(); $copy[0] = 15
Check ($m.CopyPalette()[0] -eq 0) 'palette defensive copy'
$initial = New-Object Sea2.Prototype.OriginalOpeningCredit($p, $target)
Check ($initial.AdvanceInterrupts(0) -eq 0 -and $initial.ElapsedInterrupts -eq 0) 'zero advance'
Check ([Sea2.Prototype.OriginalOpeningCredit]::PlaneByteOffset -eq ((174 + 40) * 80 + 15)) 'raw byte offset not display origin'
Reject { New-Object Sea2.Prototype.OriginalOpeningCredit($null, $target) }
Reject { New-Object Sea2.Prototype.OriginalOpeningCredit($p, $null) }
Reject { New-Object Sea2.Prototype.OriginalOpeningCredit((New-Object byte[] 9599), $target) }
Reject { New-Object Sea2.Prototype.OriginalOpeningCredit($p, (New-Object byte[] 47)) }
$bad = [byte[]]$p.Clone(); $bad[0] = 16
Reject { New-Object Sea2.Prototype.OriginalOpeningCredit($bad, $target) }
$bad = [byte[]]$target.Clone(); $bad[0] = 16
Reject { New-Object Sea2.Prototype.OriginalOpeningCredit($p, $bad) }
Reject { $m.AdvanceInterrupts(-1) }
Write-Host "PASS opening credit C#: $script:checks assertions;816IRQ boundaries;7x307200raw indices;conditional FILE palette,not Player/display/runtime proof"
