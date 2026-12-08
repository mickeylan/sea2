$ErrorActionPreference='Stop'
if(@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue).Count){throw 'Existing editor/player present; serialize without terminating user processes'}
$folder=[IO.Path]::GetFullPath('Builds/FacilityClockedStoryValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'postship-port-player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-facilityClockedStoryTest','-facilityPostShipPortTest','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(180000)){throw "Owned postship-port Player PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh postship-port log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'FACILITY_POSTSHIP_PORT|FACILITY_CLOCKED|JOHN_PORT_BLOCK|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Postship-port Player failed exit=$($p.ExitCode)"}
foreach($marker in @('JOHN_ACTIVITY_RETURN_BEGIN sequence=','JOHN_ACTIVITY_RETURN_COMPLETE sequence=')){if([regex]::Matches($text,[regex]::Escape($marker)).Count-ne16){throw "Missing fourteen story activities, accommodation and postship port: $marker"}}
if([regex]::Matches($text,'PASS FACILITY_CLOCKED_RETURN slot=').Count-ne14-or[regex]::Matches($text,'PASS FACILITY_ACTUAL_ACCOMMODATION ').Count-ne1-or[regex]::Matches($text,'JOHN_CALENDAR_CONTINUED ').Count-ne1){throw 'Missing preserved fourteen story returns and actual overnight'}
if(!$text.Contains('PASS FACILITY_POSTSHIP_PORT natural3B/88-89-twoACK/bit4-preserved')-or!$text.Contains('FACILITY_ENTRANCE_RESULT pass=True')){throw 'Missing natural3B port proof'}
foreach($name in @('postship-port-88','postship-port-89','postship-port-return')){$pict=Join-Path $folder ($name+'.png');if(!(Test-Path $pict)-or(Get-Item $pict).LastWriteTimeUtc-lt$start){throw "Missing fresh capture $name"}}
Write-Output 'PASS actual natural3B postship port two original pages/retainedbit4/fullDS/strictACK/commonreturn/sharedRNG; fourteen story activities and accommodation preserved; NOT sea departure or wholeport acceptance'
