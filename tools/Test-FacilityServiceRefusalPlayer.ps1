$ErrorActionPreference='Stop'
if(@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue).Count){throw 'Existing editor/player; serialize without terminating user processes'}
$folder=[IO.Path]::GetFullPath('Builds/FacilityClockedStoryValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'natural-service-refusal.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-facilityClockedStoryTest','-facilityServiceRefusalTest','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(240000)){throw "Owned service-refusal test PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh service-refusal log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'FACILITY_NATURAL_SERVICE_REFUSAL|FACILITY_NATURAL_ROW5_POOR|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|Exception'){throw "Service refusal Player failed exit=$($p.ExitCode)"}
foreach($marker in @('PASS FACILITY_READABLE_DIGITS actual-host-ten-digits/','PASS FACILITY_NATURAL_SERVICE_REFUSAL genuine-story1000-to0-via100-real10-fees/','PASS FACILITY_NATURAL_ROW5_POOR genuine100-sourcefees-wallet0/','PASS FACILITY_SERVICE_REFUSAL_MOUSE source92-93-490B-59D7-507E/92left-93rightAPI-ACK/middle-letter-refused/796D-bothbuttons-excluded/full65536DS-exactRNG-nocharge','source507E-rightmouse-ACK/middle-refusal/restore-bothbuttons-excluded','FACILITY_ENTRANCE_RESULT pass=True')){if(!$text.Contains($marker)){throw "Missing required actual Player marker $marker"}}
if([regex]::Matches($text,'PASS FACILITY_CLOCKED_RETURN slot=').Count-ne14-or[regex]::Matches($text,'JOHN_SERVICE_OPEN ').Count-ne101){throw 'Missing 14 genuine story returns or 100 paid plus one poor service openings'}
foreach($name in @('natural-service-poor-92.png','natural-service-poor-93.png','natural-service-poor-parent.png','natural-row5-poor-3f2.png','natural-row5-poor-parent.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh refusal capture $name"}}
Write-Output 'PASS actual natural wallet1000-to0 via100 real service fees/poor92ACK-9076-69-93ACK/796D10/fullDS-nocharge/exactRNG/parent-commonreturn/noForce; plus actual7701-zero-wallet3F2-ACK796D10/fullDS-RNG; NOT other portraits or whole port'
