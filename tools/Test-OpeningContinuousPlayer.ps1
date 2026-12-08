$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$dir=Join-Path $root 'Builds/EraScrollValidation/continuous'
New-Item -ItemType Directory -Force -Path $dir|Out-Null
$log=Join-Path $dir 'player.log'
$start=[DateTime]::UtcNow
$p=Start-Process (Join-Path $root 'Builds/Windows/Sea2.exe') -ArgumentList @('-screen-width','1280','-screen-height','800',
    '-screen-fullscreen','0','-sea2OpeningContinuous','-sea2OpeningContinuousSmokeDir',('"'+$dir+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(55000)){$p.Kill();throw 'Continuous opening subset timed out55s'}
$p.Refresh()
if($p.ExitCode -ne 0){throw "Player exit $($p.ExitCode)"}
$s=Get-Content $log -Raw
$marker='PASS continuous opening subset:8319IRQs/prefixThenCb1/noAudioRestart/mixerSamples='
if(-not $s.Contains($marker) -or $s.Contains('Exception:') -or [regex]::IsMatch($s,'(?m)^FAIL(?:\s|:)')){throw 'Missing continuous assertion or application failure'}
if($s.Contains('Sea2 input ready')){throw 'Ordinary frontend unexpectedly enabled'}
foreach($name in @('era0','era1','era2','era3','era4','ending')){
    $f=Get-Item (Join-Path $dir ($name+'.png'))
    if($f.Length -lt 1024 -or $f.LastWriteTimeUtc -lt $start){throw "Missing fresh capture:$name"}
}
& python 'tools/Test-OpeningCb1TailPixels.py' --continuous
if($LASTEXITCODE -ne 0){throw "Continuous final pixel oracle exit $LASTEXITCODE"}
& python 'tools/Test-OpeningEraScrollPixels.py' --continuous
if($LASTEXITCODE -ne 0){throw "Continuous moving pixel oracle exit $LASTEXITCODE"}
Write-Output 'PASS continuous subset:Player exit0/8319IRQs/6freshcaptures/6x307200RGBexact/one scheduled music start/mixer nonzero assertion'
Write-Output 'Scope:logo+cb1 only;conditional clocks/WAV/cleared-entry;NOT complete era/character introduction or speaker recording.'
