param()
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$dir=Join-Path $root 'Builds/EraScrollValidation/current'
New-Item -ItemType Directory -Force -Path $dir|Out-Null
$log=Join-Path $dir 'player.log'
$start=[DateTime]::UtcNow
$p=Start-Process (Join-Path $root 'Builds/Windows/Sea2.exe') -ArgumentList @('-screen-width','1280','-screen-height','800',
    '-screen-fullscreen','0','-sea2EraScroll','-sea2EraSmokeDir',('"'+$dir+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(45000)){$p.Kill();throw 'cb1 preview timed out45s'}
$p.Refresh()
if($p.ExitCode -ne 0){throw "Player exit $($p.ExitCode)"}
$s=Get-Content $log -Raw
if(-not $s.Contains('PASS bounded era Player:2734IRQs/106frames/5freshcaptures') -or
    $s.Contains('Exception:') -or [regex]::IsMatch($s,'(?m)^FAIL(?:\s|:)')){throw 'Missing cb1 assertion or application failure'}
if($s.Contains('Sea2 input ready')){throw 'Ordinary frontend unexpectedly enabled'}
foreach($i in 0..4){$file=Get-Item (Join-Path $dir "era$i.png");if($file.Length -lt 1024 -or $file.LastWriteTimeUtc -lt $start){throw 'Missing fresh capture'}}
Write-Output 'PASS cb1 Windows Player:exit0/2734IRQs/106frames/5freshcaptures;run Test-OpeningEraScrollPixels.py separately'
Write-Output 'Scope: title texture scroll only; silent rawVRAM diagnostic, NOT complete era/character introduction or full intro.'
