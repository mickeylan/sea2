$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dir=Join-Path $root 'Builds/EraScrollValidation/page8'
New-Item -ItemType Directory -Force -Path $dir|Out-Null
$log=Join-Path $dir 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process (Join-Path $root 'Builds/Windows/Sea2.exe') -ArgumentList @('-screen-width','1280','-screen-height','800','-screen-fullscreen','0',
    '-sea2OpeningContinuous','-sea2OpeningEraPage','-sea2OpeningContinuousSmokeDir',('"'+$dir+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(75000)){$p.Kill();throw 'Era intro Player timeout75s'}
$p.Refresh();if($p.ExitCode -ne 0){throw "Player exit $($p.ExitCode)"}
$s=Get-Content $log -Raw
if(-not $s.Contains('PASS continuous era page:14972IRQs/oneDSP/WAV/page8originalglyphs/') -or $s.Contains('Exception:') -or [regex]::IsMatch($s,'(?m)^FAIL')){throw 'Missing era assertion/application failure'}
if($s.Contains('Sea2 input ready')){throw 'Ordinary frontend enabled unexpectedly'}
foreach($i in 0..2){foreach($ext in @('png','indices','palette')){
    $f=Get-Item (Join-Path $dir "page$i.$ext")
    if($f.Length -eq 0 -or $f.LastWriteTimeUtc -lt $start){throw "Stale or empty capture:$i.$ext"}
}}
& python 'tools/Test-OpeningEraPagePixels.py'
if($LASTEXITCODE -ne 0){throw "Era pixel/source oracle exit $LASTEXITCODE"}
Write-Output 'PASS original era intro Player:exit0/14972IRQ/3freshcheckpoints/sourcefontpixels/onecontinuousWAV;NOT Simplified/fullintro'
