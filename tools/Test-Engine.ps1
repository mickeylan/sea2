$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path (Join-Path $root 'Assets/Sea2Engine/Runtime/GridKernel.cs')
$script:checks = 0
function Check([bool]$ok, [string]$name) {
    if (-not $ok) { throw "FAIL Engine: $name" }
    $script:checks++
}
function Throws([scriptblock]$action, [string]$name) {
    $threw = $false
    try { & $action | Out-Null } catch { $threw = $true }
    Check $threw $name
}
$w = New-Object Sea2.Engine.GridWorld(7,5)
foreach ($d in @(@(0,-1),@(1,0),@(0,1),@(-1,0))) {
    $p = New-Object Sea2.Engine.GridPosition(3,2); $q = $p
    Check ($w.TryStep($p,$d[0],$d[1],[ref]$q).ToString() -eq 'Moved') 'cardinal allowed'
    Check ($q.X -eq (3+$d[0]) -and $q.Y -eq (2+$d[1])) 'candidate coordinates'
}
foreach ($d in @(@(0,0),@(1,1),@(2,0),@(0,-2),@([int]::MinValue,0))) {
    $p = New-Object Sea2.Engine.GridPosition(3,2); $q = $p
    Check ($w.TryStep($p,$d[0],$d[1],[ref]$q).ToString() -eq 'InvalidInput') 'reject non-cardinal safely'
    Check ($q.Equals($p)) 'invalid move preserves position'
}
foreach ($v in @(@(0,0,-1,0),@(0,0,0,-1),@(6,4,1,0),@(6,4,0,1))) {
    $p = New-Object Sea2.Engine.GridPosition($v[0],$v[1]); $q = $p
    Check ($w.TryStep($p,$v[2],$v[3],[ref]$q).ToString() -eq 'Blocked' -and $q.Equals($p)) 'edge no mutation'
}
$p = New-Object Sea2.Engine.GridPosition(-1,0); $q = $p
Check ($w.TryStep($p,1,0,[ref]$q).ToString() -eq 'InvalidInput' -and $q.Equals($p)) 'invalid source rejected'
$script:occupied = $true
$script:terrainCalls = 0
$script:occupancyCalls = 0
$terrain = [Func[int,int,bool]] { param($x,$y) $script:terrainCalls++; return ($x -eq 2 -and $y -eq 1) }
$dynamic = [Func[int,int,bool]] { param($x,$y) $script:occupancyCalls++; return ($script:occupied -and $x -eq 1 -and $y -eq 2) }
$map = New-Object Sea2.Engine.GridWorld(4,3,$terrain,$dynamic)
Check ($map.IsBlocked(2,1)) 'terrain layer'
Check ($map.IsBlocked(1,2)) 'occupancy layer'
$script:occupied = $false
Check (-not $map.IsBlocked(1,2)) 'occupancy queried live'
$before = $script:terrainCalls + $script:occupancyCalls
Check ($map.IsBlocked(4,0)) 'bounds first'
Check (($script:terrainCalls + $script:occupancyCalls) -eq $before) 'bounds never calls tile delegates'
$p = New-Object Sea2.Engine.GridPosition(1,1); $q = $p
Check ($map.TryStep($p,1,0,[ref]$q).ToString() -eq 'Blocked' -and $q.Equals($p)) 'terrain step rejection'
Check ($map.TryStep($p,0,1,[ref]$q).ToString() -eq 'Moved' -and $q.Y -eq 2) 'dynamic unblock step'
Check ($p.Equals((New-Object Sea2.Engine.GridPosition(1,1)))) 'position value equality'
Check ($p.GetHashCode() -eq (New-Object Sea2.Engine.GridPosition(1,1)).GetHashCode()) 'position equal hash'
foreach ($period in @(1,3,12)) {
    $clock = New-Object Sea2.Engine.StepClock($period)
    for ($i=1; $i -le ($period*3); $i++) {
        Check ($clock.Advance() -eq ($i % $period -eq 0)) 'clock period signal'
        Check ($clock.StepInPeriod -eq $i % $period) 'clock residual'
    }
    $null = $clock.Advance(); $clock.Reset()
    Check ($clock.StepInPeriod -eq 0) 'clock reset'
}
foreach ($target in @(0,20,48,95)) {
    foreach ($half in @(0,8,12,47,48,60)) {
        $expected = if ($half -ge 48) { 47.5 } else { [Math]::Max($half-0.5,[Math]::Min(95.5-$half,$target)) }
        Check ([Sea2.Engine.GridCamera]::ClampAxis($target,96,$half) -eq $expected) 'camera center/edge/wide viewport'
    }
}
Check ([Sea2.Engine.GridCamera]::ClampAxis(0,1,12) -eq 0) 'one-cell map camera'
Throws { New-Object Sea2.Engine.GridWorld(0,3) } 'invalid width'
Throws { New-Object Sea2.Engine.GridWorld(3,-1) } 'invalid height'
Throws { New-Object Sea2.Engine.StepClock(0) } 'invalid period'
Throws { [Sea2.Engine.GridCamera]::ClampAxis(0,0,2) } 'invalid camera map'
Throws { [Sea2.Engine.GridCamera]::ClampAxis(0,4,-1) } 'negative extent'
Throws { [Sea2.Engine.GridCamera]::ClampAxis([float]::NaN,4,1) } 'NaN target'
Throws { [Sea2.Engine.GridCamera]::ClampAxis(0,4,[float]::PositiveInfinity) } 'infinite extent'
Write-Output "PASS Test-Engine: $script:checks assertions; rectangular grid, collision delegates, step clock, camera; no Unity/game dependency"
