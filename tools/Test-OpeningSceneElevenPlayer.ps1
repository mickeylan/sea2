$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dir=Join-Path $root 'Builds/EraScrollValidation/scene11'
New-Item -ItemType Directory -Force -Path $dir|Out-Null
$log=Join-Path $dir 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process (Join-Path $root 'Builds/Windows/Sea2.exe') -ArgumentList @('-screen-width','1280','-screen-height','800','-screen-fullscreen','0',
    '-sea2OpeningContinuous','-sea2OpeningSceneEleven','-sea2OpeningContinuousSmokeDir',('"'+$dir+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(200000)){$p.Kill();throw 'Scene11 Player timeout200s'}
$p.Refresh();if($p.ExitCode -ne 0){throw "Player exit $($p.ExitCode)"}
$s=Get-Content $log -Raw
if(-not $s.Contains('PASS continuous scene11:48934IRQs/oneDSP/WAV/originalglyphs/') -or $s.Contains('Exception:') -or [regex]::IsMatch($s,'(?m)^FAIL')){throw 'Missing scene11 assertion/application failure'}
if($s.Contains('Sea2 input ready')){throw 'Ordinary frontend enabled unexpectedly'}
foreach($i in 0..3){foreach($ext in @('png','indices','palette','irq')){
    $f=Get-Item (Join-Path $dir "character$i.$ext")
    if($f.Length -eq 0 -or $f.LastWriteTimeUtc -lt $start){throw "Stale or empty capture:$i.$ext"}
}}
& python 'tools/Test-OpeningScene11Pixels.py'
if($LASTEXITCODE -ne 0){throw "Scene11 source/pixel oracle exit $LASTEXITCODE"}
Write-Output 'PASS original scene11 Player:exit0/48934IRQ/4freshcheckpoints/sourcefont+32shifts+textrestore+endingfade/onefullconditionalWAV8063155frames/stopped;NOT production delivery'
