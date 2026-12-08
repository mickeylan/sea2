$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$portable=Join-Path $root 'Builds/PortableOpeningValidation/Windows'
$dir=Join-Path $root 'Builds/PortableOpeningValidation/Captures'
New-Item -ItemType Directory -Force -Path $portable,$dir|Out-Null
Copy-Item -Path (Join-Path $root 'Builds/Windows/*') -Destination $portable -Recurse -Force
if(Test-Path (Join-Path (Split-Path $portable -Parent) 'OriginalUiEvidence')){throw 'Portable test unexpectedly has diagnostic source banks'}
if(Test-Path (Join-Path (Split-Path $portable -Parent) 'OpeningAudio')){throw 'Portable test unexpectedly has diagnostic listening exports'}
$assets=Join-Path $portable 'Sea2_Data/StreamingAssets/Opening'
$manifest=Get-Content (Join-Path $assets 'manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($manifest.assets.Count -ne 15 -or $manifest.audio.loop -ne $false -or $manifest.audio.frames -ne 8063155){throw 'Portable manifest contract'}
foreach($a in $manifest.assets){$f=Join-Path $assets $a.file;if((Get-FileHash $f -Algorithm SHA256).Hash.ToLowerInvariant() -ne $a.sha256){throw "Portable asset hash: $($a.id)"}}
$log=Join-Path $dir 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process (Join-Path $portable 'Sea2.exe') -WorkingDirectory $portable -ArgumentList @('-screen-width','1280','-screen-height','800','-screen-fullscreen','0',
    '-sea2OpeningMenuSmokeDir',('"'+$dir+'"'),'-logFile',('"'+$log+'"')) -PassThru
if(-not $p.WaitForExit(205000)){$p.Kill();throw 'Portable opening Player timeout205s'}
$p.Refresh();if($p.ExitCode -ne 0){throw "Player exit $($p.ExitCode)"}
$s=Get-Content $log -Raw
if(-not $s.Contains('PASS portable normal opening-to-menu:12callbacks/48934IRQ/8063155WAVframes/oneDSP/stopped/') -or $s.Contains('Exception:') -or [regex]::IsMatch($s,'(?m)^FAIL')){throw 'Missing normal startup/menu/music assertion or application failure'}
if(-not $s.Contains('OPENING_TO_MENU callbacks=12 irq=48934 musicFrames=8063155 loop=False stopped=True')){throw 'No complete opening-to-menu transition'}
if(-not $s.Contains('Sea2 input ready')){throw 'Menu frontend failed to start'}
$f=Get-Item (Join-Path $dir 'menu.png');if($f.Length -eq 0 -or $f.LastWriteTimeUtc -lt $start){throw 'Stale/empty menu capture'}
& python 'tools/Test-MenuPixels.py' '--screen' (Join-Path $dir 'menu.png')
if($LASTEXITCODE -ne 0){throw "Menu source frame oracle exit $LASTEXITCODE"}
Write-Output 'PASS portable normal opening:exit0/12callbacks/168seconds/fullconditionalWAV/stopped/menuenabled/freshmenuframe/15SHAverifiedassets/noBuildsresourcefallback;NOT originalruntime1:1'
