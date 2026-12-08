$ErrorActionPreference='Stop'
if(@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue).Count){throw 'Existing editor/player present; serialize without terminating user processes'}
$folder=[IO.Path]::GetFullPath('Builds/FacilityClockedStoryValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'readable-purchase.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-facilityClockedStoryTest','-facilityReadablePurchaseTest','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(180000)){throw "Owned readable-purchase PID=$($p.Id) pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh readable purchase log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'FACILITY_READABLE|FACILITY_INFORMATION_MONEY|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Readable purchase Player failed exit=$($p.ExitCode)"}
foreach($marker in @('PASS FACILITY_READABLE_DIGITS actual-host-ten-digits/','PASS FACILITY_READABLE_PURCHASE_RETURN full65536DS-projection/ordered-fleet-and-independent-weather-RNG/','PASS FACILITY_READABLE_PURCHASE natural-story1000-to964/','PASS FACILITY_INFORMATION_MONEY natural-purchase/actual964/','PASS FACILITY_INFORMATION_MONEY natural-purchase-return/actual964/','FACILITY_ENTRANCE_RESULT pass=True')){if(!$text.Contains($marker)){throw "Missing marker $marker"}}
if([regex]::Matches($text,'PASS FACILITY_CLOCKED_RETURN slot=').Count-ne14){throw 'Missing natural connected story'}
foreach($name in @('natural-readable-purchase-committed.png','natural-readable-purchase-return.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh capture $name"}}
Write-Output 'PASS actual readable purchase after natural story/fullDS-log-componentoracle/exact-menuRNG/independent-money-pixels/commonreturn/no forced money-ship-time-eligibility; NOT full transaction visual oracle or whole port'
