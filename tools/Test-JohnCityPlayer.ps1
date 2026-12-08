param([int]$TimeoutSeconds=60)
$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')
if(!(Test-Path $exe)){throw 'Build Windows Player first: tools/Test-Prototype.ps1 -Stage Build'}
$folder=[IO.Path]::GetFullPath('Builds/JohnCityDialogueValidation')
[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log'
$started=[DateTime]::UtcNow
$p=Start-Process -FilePath $exe -ArgumentList @('-sea2JohnHandoff','-sea2JohnHandoffCapture',$folder,'-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit($TimeoutSeconds*1000)){throw "Player timed out; PID=$($p.Id) remains pending; no unrelated process input or termination performed"}
if(!(Test-Path $log) -or (Get-Item $log).LastWriteTimeUtc -lt $started){throw 'Missing fresh Player log'}
$text=[IO.File]::ReadAllText($log)
if($p.ExitCode -ne 0){
 $text -split "`n"|Where-Object {$_ -match 'FAILED|Exception|Error'}|Write-Output
 throw "Player exit=$($p.ExitCode)"
}
foreach($signal in @('PASS JOHN_CITY_HANDOFF','PASS JOHN_CITY_WALK','PASS JOHN_SPRITE_OVERLAP','PASS JOHN_NPC_DIALOGUE','PASS JOHN_FIRST_TRADE','PASS JOHN_SLOT7','PASS JOHN_SLOT7_REVISIT')){
 if(!$text.Contains($signal)){throw "Player exit0 missing required assertion marker: $signal"}
}
foreach($name in @('john-handoff-player.png','john-walking-player.png','john-npc-dialogue-player.png','john-first-trade-a7.png','john-first-trade-a8.png','john-first-trade-a9.png','john-first-trade-aa.png','john-first-trade-return.png')){
 $path=Join-Path $folder $name
 if(!(Test-Path $path) -or (Get-Item $path).LastWriteTimeUtc -lt $started){throw "Missing fresh screenshot $name"}
}
foreach($name in @((22..54 | ForEach-Object {'john-slot7-{0:x2}.png' -f $_})) + @('john-slot7-return.png','john-slot7-revisit-00.png','john-slot7-revisit-return.png')){
 $path=Join-Path $folder $name
 if(!(Test-Path $path) -or (Get-Item $path).LastWriteTimeUtc -lt $started){throw "Missing fresh slot7 screenshot $name"}
}
$text -split "`n"|Where-Object {$_ -match 'PASS JOHN'}|Write-Output
Write-Output 'PASS Test-JohnCityPlayer exit0;44fresh screenshots/7requiredPASS;normal confirmation/step/NPC/firsttrade/slot7all33waits+ship+companion+flag0/state retained;GPU source city redraw; method driven not native OS input'
