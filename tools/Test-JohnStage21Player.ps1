$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')
$folder=[IO.Path]::GetFullPath('Builds/JohnStage21Validation')
[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath $exe -ArgumentList @('-sea2JohnEvent09Texture','-sea2JohnStage21','-sea2JohnEvent09TextureCapture',$folder,'-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(120000)){throw "Stage21 test timeout; owned PID=$($p.Id) pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh stage21 log'}
$text=[IO.File]::ReadAllText($log)
if($p.ExitCode-ne0-or$text.Contains('NullReferenceException')-or$text.Contains('JOHN_EVENT09_TEXTURE_FAILED')){$text -split "`n"|Where-Object {$_ -match 'FAILED|Exception|mismatch'}|Write-Output;throw "Stage21 Player exit=$($p.ExitCode) or managed exception"}
foreach($marker in @('PASS JOHN_SLOT1_STAGE21_PLAYER realwalk/MSG3F/GRAPH7/portrait98/Space-single-return/65536DS-public+V63/retainedduration-twoB303/continuous-independentDS-RNG','PASS JOHN_STAGE21_CONTINUATION realcareer/MSG3F-return/event10-17waits/event11-prompts+ship/flag3B/ship10/62frames','PASS JOHN_EVENT09_TEXTURE pages=23 frames=62','PASS JOHN_SYSTEM_EXIT_PLAYER')){if(!$text.Contains($marker)){throw "Missing stage21 assertion: $marker"}}
$names=@('slot1-stage21-3f-texture.png','slot1-stage21-3f-return-texture.png','event09-return-texture.png','event10-return-texture.png','event11-return-texture.png')
foreach($id in 64..86){$names+=('event09-{0:x2}-texture.png' -f $id)}
foreach($id in 1..17){$names+=('event10-{0:x2}-texture.png' -f $id)}
foreach($name in $names){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
$text -split "`n"|Where-Object {$_ -match 'JOHN_SLOT1_MSG3F|JOHN_SLOT1_STAGE21_PLAYER|JOHN_STAGE21_CONTINUATION|JOHN_EVENT09_TEXTURE pages=|JOHN_EVENT09_SCREEN'}|Write-Output
Write-Output 'PASS Stage21 actual career/62fullCPU-GPUframes/MSG3F+Space-retainedduration-twoB303-commonreturn+subsequent event10+ship; separate from120frame fullport fixture; method-driven not OS keyboard'
