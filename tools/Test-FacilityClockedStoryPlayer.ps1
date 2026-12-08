$ErrorActionPreference='Stop'
if(@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue).Count){throw 'Existing editor/player present; serialize without terminating user processes'}
$folder=[IO.Path]::GetFullPath('Builds/FacilityClockedStoryValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-facilityClockedStoryTest','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(180000)){throw "Owned clocked-story test PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh clocked-story log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'FACILITY_CLOCKED|JOHN_ACTIVITY_RETURN|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Clocked-story Player failed exit=$($p.ExitCode)"}
foreach($marker in @('JOHN_ACTIVITY_RETURN_BEGIN sequence=','JOHN_ACTIVITY_RETURN_COMPLETE sequence=')){if([regex]::Matches($text,[regex]::Escape($marker)).Count-ne15){throw "Missing fourteen story activities plus genuine accommodation: $marker"}}
if([regex]::Matches($text,'PASS FACILITY_CLOCKED_RETURN slot=').Count-ne14-or[regex]::Matches($text,'PASS FACILITY_ACTUAL_ACCOMMODATION ').Count-ne1-or[regex]::Matches($text,'JOHN_CALENDAR_CONTINUED ').Count-ne1){throw 'Missing fourteen story returns plus one actual overnight/day increment'}
if(!$text.Contains('PASS FACILITY_CLOCKED_RETURNS fourteenactual-port-activities')-or!$text.Contains('FACILITY_ENTRANCE_RESULT pass=True')){throw 'Missing connected fourteen-activity result'}
$ids=@(5,2,3,4,1,1,6,8,9,7,8,1,7,2)
for($i=0;$i-lt$ids.Count;$i++){$capture=Join-Path $folder "clocked-return-$($ids[$i])-$i.png";if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh actual story return capture $i"}}
Write-Output 'PASS actual connected fourteen-activity initial story/event07/09/10/11 ship route, persistent elapsed time/fleet/weather/sharedRNG/palette/IRQ, no forcing. NOT whole port or subsequent booking/business acceptance.'
