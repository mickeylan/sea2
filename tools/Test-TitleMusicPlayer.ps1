$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')
$folder=[IO.Path]::GetFullPath('Builds/TitleMusicValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
Write-Output 'Starting batch audio test, no interactive preview; production input unchanged; visual tests separate.'
$p=Start-Process -WindowStyle Minimized -FilePath $exe -ArgumentList @('-batchmode','-titleMusicTest','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(150000)){throw "Title music test timed out; owned PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh title music log'}
$text=[IO.File]::ReadAllText($log)
if($p.ExitCode-ne0-or$text -match 'TITLE_MUSIC_FAILED|TITLE_MUSIC_VALIDATION_FAILED|DllNotFoundException|EntryPointNotFoundException|NullReferenceException'){$text -split "`n"|Where-Object {$_ -match 'FAILED|Exception|TITLE_MUSIC'}|Write-Output;throw "Title music Player exit=$($p.ExitCode) or managed/audio fault"}
foreach($marker in @('PASS TITLE_MUSIC_CONTINUOUS resource18/repeats=','PASS TITLE_MUSIC_PLAYER normal-opening/no-overlap/Esc-menu/original18/3FF-continuous/frontend-inherit/characters-details-confirm-name-review-cancel-exit-return/no-restart')){if(!$text.Contains($marker)){throw "Missing $marker"}}
$text -split "`n"|Where-Object {$_ -match 'TITLE_MUSIC|OPENING_ESC'}|Write-Output
Write-Output 'PASS title music real Windows Player exit0/batch audio-only/Unity nonzero mixer/three FF/no overlap/menu ownership; compatibility initialization not exact DOS entry'
