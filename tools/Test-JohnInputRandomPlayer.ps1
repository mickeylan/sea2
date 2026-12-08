$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')
$folder=[IO.Path]::GetFullPath('Builds/JohnInputRandomValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath $exe -ArgumentList @('-sea2InputRandomTest','-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(60000)){throw "Input random test timeout PID=$($p.Id) pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'Missing fresh Player log'}
$text=[IO.File]::ReadAllText($log)
if($p.ExitCode-ne0-or$text.Contains('JOHN_INPUT_RANDOM_FAILED')-or!$text.Contains('PASS JOHN_INPUT_RANDOM_PLAYER24frames/')-or!$text.Contains('PASS JOHN_CONFIRMATION_CURSOR_PLAYER16128pixels/')-or!$text.Contains('PASS JOHN_CONFIRMATION_SCREEN_yes 8064pixels/')-or!$text.Contains('PASS JOHN_CONFIRMATION_SCREEN_no 8064pixels/')){
 $text -split "`n"|Where-Object {$_ -match 'FAILED|Exception|random|Random'}|Write-Output
 throw "Input random Player exit=$($p.ExitCode); required live assertions missing or failed"
}
$text -split "`n"|Where-Object {$_ -match 'PASS JOHN_INPUT_RANDOM_PLAYER|PASS JOHN_CONFIRMATION_CURSOR_PLAYER|PASS JOHN_CONFIRMATION_SCREEN_'}|Write-Output
Write-Output 'PASS actual Player covered input-owner test exit0; method-driven navigation not native input; NOT city entry RNG certification'
