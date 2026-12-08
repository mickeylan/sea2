$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dir=Join-Path $root 'Builds/EraScrollValidation/character0'
New-Item -ItemType Directory -Force -Path $dir|Out-Null
$log=Join-Path $dir 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process (Join-Path $root 'Builds/Windows/Sea2.exe') -ArgumentList @('-screen-width','1280','-screen-height','800','-screen-fullscreen','0',
    '-sea2OpeningContinuous','-sea2OpeningCharacter','-sea2OpeningContinuousSmokeDir',('"'+$dir+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(85000)){$p.Kill();throw 'Character Player timeout85s'}
$p.Refresh();if($p.ExitCode -ne 0){throw "Player exit $($p.ExitCode)"}
$s=Get-Content $log -Raw
if(-not $s.Contains('PASS continuous character0:17464IRQs/oneDSP/WAV/originalglyphs/') -or $s.Contains('Exception:') -or [regex]::IsMatch($s,'(?m)^FAIL')){throw 'Missing character assertion/application failure'}
if($s.Contains('Sea2 input ready')){throw 'Ordinary frontend enabled unexpectedly'}
foreach($i in 0..3){foreach($ext in @('png','indices','palette','irq')){
    $f=Get-Item (Join-Path $dir "character$i.$ext")
    if($f.Length -eq 0 -or $f.LastWriteTimeUtc -lt $start){throw "Stale or empty capture:$i.$ext"}
}}
& python 'tools/Test-OpeningCharacterPixels.py'
if($LASTEXITCODE -ne 0){throw "Character source/pixel oracle exit $LASTEXITCODE"}
Write-Output 'PASS original character0 Player:exit0/17464IRQ/4freshcheckpoints/sourcefont+transitionpixels/onecontinuousWAV;NOT fullintro'
