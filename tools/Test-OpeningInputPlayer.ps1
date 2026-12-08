param([int]$TimeoutSeconds=45)
$ErrorActionPreference='Stop'
$folder=[IO.Path]::GetFullPath('Builds/OpeningInputValidation')
[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log'
$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-sea2OpeningInputTest','-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit($TimeoutSeconds*1000)){throw "Player timeout; PID=$($p.Id) remains pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'Missing fresh input Player log'}
$text=[IO.File]::ReadAllText($log)
if($p.ExitCode-ne 0){$text -split "`n"|Where-Object{$_ -match 'FAILED|Exception|Error'}|Write-Output;throw "Player exit=$($p.ExitCode)"}
if(!$text.Contains('PASS OPENING_INPUT normal-startup/animation/Esc-direct-menu/audio-stop/no-gameplay/duplicate-refused/Space-menu-and-character-confirm')){throw 'Missing exact opening/menu assertions'}
foreach($name in @('opening','menu','details')){ $path=Join-Path $folder ($name+'.png');if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $name capture"} }
$text -split "`n"|Where-Object{$_ -match 'OPENING_ESC_TO_MENU|PASS OPENING_INPUT'}|Write-Output
Write-Output 'PASS Test-OpeningInputPlayer exit0/3fresh captures; startup animation/Esc direct menu/audio stopped/Space menu+character confirmation; method-driven, not OS input'
