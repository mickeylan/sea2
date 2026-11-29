param(
    [ValidateSet('Static', 'Prepare', 'Build', 'Smoke')]
    [string]$Stage = 'Build',
    [Alias('Unity')]
    [string]$Editor = 'D:\Program Files\Tuanjie Hub\editor\2022.3.62t19\Editor\Tuanjie.exe'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs') | Out-Null
# Isolate Add-Type compilations so the kernel can be tested independently and
# then recompiled with the gameplay consumer without duplicate loaded types.
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-Engine.ps1')
if ($LASTEXITCODE -ne 0) { throw "Engine test exit $LASTEXITCODE" }
& (Join-Path $PSScriptRoot 'Test-Model.ps1')
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-OriginalCity.ps1')
if ($LASTEXITCODE -ne 0) { throw "Original city rule test exit $LASTEXITCODE" }
# Static deliberately checks engine-independent code only. Engine compilation is
# measured by Prepare/Build, not by an obsolete editor's reference assemblies.
if ($Stage -eq 'Static') {
    Write-Output 'PASS Static: engine and model/original-text suites passed; run Prepare for Tuanjie adapter compilation'
    return
}
if (-not (Test-Path -LiteralPath $Editor)) { throw "Tuanjie editor not found: $Editor" }
$version = (Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion
if ($version -notmatch '^2022\.3\.62t19(?:_|$)') { throw "Expected Tuanjie 2022.3.62t19, found $version" }

function Quoted([string]$value) { '"' + $value + '"' }
function Run-Checked([string]$exe, [string[]]$arguments, [int]$seconds) {
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    if (-not $process.WaitForExit($seconds * 1000)) {
        $process.Kill()
        throw "Process timed out after $seconds seconds: $exe"
    }
    $process.Refresh()
    if ($process.ExitCode -ne 0) { throw "Process exit $($process.ExitCode): $exe; inspect the stage log in Logs" }
}

if ($Stage -eq 'Smoke') {
    $player = Join-Path $root 'Builds/Windows/Sea2.exe'
    if (-not (Test-Path -LiteralPath $player)) { throw 'Build Windows first; player is absent.' }
    $screens = Join-Path $root 'Builds/Validation'
    $log = Join-Path $root 'Logs/player-smoke.log'
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $started = [DateTime]::UtcNow
    Run-Checked $player @('-screen-width', '1280', '-screen-height', '800', '-screen-fullscreen', '0',
        '-sea2SmokeDir', (Quoted $screens), '-logFile', (Quoted $log)) 90
    if (-not ((Get-Content -LiteralPath $log -Raw) -match 'PASS Sea2 Player smoke:')) { throw 'Player smoke PASS marker absent.' }
    foreach ($name in @('title', 'characters', 'character0', 'character1', 'character2', 'character3', 'character4', 'character5',
        'selection0', 'selection1', 'selection2', 'selection3', 'selection4', 'selection5',
        'character-confirm0', 'character-confirm1', 'character-confirm2', 'character-confirm3', 'character-confirm4', 'character-confirm5',
        'manual-name', 'manual-name-review', 'manual-name-saved',
        'harbor', 'confirmation', 'sea', 'returned')) {
        $image = Get-Item -LiteralPath (Join-Path $screens ($name + '.png'))
        if ($image.Length -le 1024 -or $image.LastWriteTimeUtc -lt $started) { throw "Fresh screenshot missing: $name" }
    }
    Write-Output 'PASS Windows Player smoke: exit 0, PASS marker and 27 fresh screenshots; visual/native-input/IME inspection still required'
    return
}

$method = if ($Stage -eq 'Prepare') { 'Prepare' } else { 'BuildWindows' }
$log = Join-Path $root ('Logs/tuanjie-' + $Stage.ToLowerInvariant() + '.log')
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
Run-Checked $Editor @('-batchmode', '-nographics', '-quit', '-projectPath', (Quoted $root),
    '-executeMethod', ('Sea2.Prototype.Editor.PrototypeBuild.' + $method), '-logFile', (Quoted $log)) 600
$content = Get-Content -LiteralPath $log -Raw
if (-not $content.Contains('PASS Sea2 Prepare:') -or -not (Test-Path 'Assets/Scenes/Prototype.unity')) {
    throw 'Tuanjie scene preparation did not produce its PASS marker and scene.'
}
if ($Stage -eq 'Build') {
    if (-not $content.Contains('PASS Sea2 editor validation:') -or -not $content.Contains('PASS Sea2 Windows build:') `
        -or -not (Test-Path 'Builds/Windows/Sea2.exe')) { throw 'Windows build evidence incomplete.' }
}
Write-Output "PASS Tuanjie $Stage stage: exit 0 and stage-specific markers/artifacts"
