param([switch]$Repeated)
$ErrorActionPreference='Stop'
$nights=if($Repeated){3}else{1}
$existing=@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue)
if($existing.Count){throw 'Existing editor/player present; serialize without killing user processes'}
$folder=[IO.Path]::GetFullPath('Builds/FacilitySleepReturnValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-facilitySleepReturnTest',$(if($Repeated){'-facilityRepeatedSleepTest'}else{'-facilitySingleSleepTest'}),'-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(180000)){throw "Owned accommodation test PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh accommodation Player log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'ACCOMMODATION|CALENDAR_CONTINUED|JOHN_ACTIVITY_RETURN|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Accommodation Player failed exit=$($p.ExitCode)"}
foreach($marker in @('JOHN_ACCOMMODATION_BEGIN','JOHN_ACCOMMODATION_BLACK_COMPLETE','JOHN_CALENDAR_CONTINUED','JOHN_ACTIVITY_RETURN_BEGIN sequence=','JOHN_ACTIVITY_RETURN_COMPLETE sequence=','PASS FACILITY_ACTUAL_ACCOMMODATION')){if([regex]::Matches($text,[regex]::Escape($marker)).Count-ne$nights){throw "Missing exactly $nights genuine overnight markers: $marker"}}
if(!$text.Contains('FACILITY_ENTRANCE_RESULT pass=True')){throw 'Missing actual accommodation pass result'}
for($night=0;$night-lt$nights;$night++){foreach($name in @('sleep-black-before-fleets','sleep-nextday-city')){$suffix=if($night-eq0){''}else{"-$night"};$capture=Join-Path $folder "$name$suffix.png";if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh capture $name$suffix"}}}
Write-Output 'PASS actual normal-career accommodation: MENU4 row2, source black/sharedIRQ, exit without reopening, persistent fleets/dayend/tail, one in-month calendar increment, shared RNG/weather, nextB332 and nextday walking. NOT monthly return or natural appointment expiry.'
