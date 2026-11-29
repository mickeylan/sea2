param([string]$ResearchDirectory = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path @((Join-Path $root 'Assets/Sea2Engine/Runtime/GridKernel.cs'),
    (Join-Path $root 'Assets/Scripts/OriginalCity.cs'), (Join-Path $PSScriptRoot 'OriginalCityChecks.cs'))
$count = [OriginalCityChecks]::Run()
Write-Output "PASS OriginalCity: $count assertions; terrain/footprint, entrance, arrival, ordinary occupancy, viewport; no original runtime or saves"
if (-not $ResearchDirectory) { return }
# Opt-in, tightly scoped read-only use of derived research maps and their report.
# Never execute research scripts or read original game saves/executables.
$report = Get-Content -LiteralPath (Join-Path $ResearchDirectory 'city-map-resources-check.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($report.status -ne 'PASS' -or $report.maps.Count -ne 101 -or $report.families.Count -ne 7) { throw 'Unexpected source manifest.' }
$cells = 0
foreach ($entry in $report.maps) {
    $path = Join-Path $ResearchDirectory ('city-map-{0}.bin' -f $entry.index)
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -cne $entry.sha256) { throw "Map hash mismatch: $($entry.index)" }
    $bytes = [IO.File]::ReadAllBytes($path)
    $parameters = $report.families[$entry.family].parameters
    $cells += [OriginalCityChecks]::CheckMap($bytes, $parameters[1], $parameters[2], $parameters[3], $entry.terrainBlocked, $entry.terrainClear)
}
Write-Output "PASS OriginalCity research maps: 101 verified hashes; $cells safe-position classifications match static REA manifest; not CPU/game verification"
