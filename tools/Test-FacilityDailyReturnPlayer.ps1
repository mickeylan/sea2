param([switch]$Extended)
$ErrorActionPreference='Stop'
$ids=if($Extended){@(5,2,3,4,6,8,9)}else{@(5,2,3,4)}
$count=$ids.Count;$word=if($Extended){'seven'}else{'four'}
$argument=if($Extended){'-facilityExtendedReturnTest'}else{'-facilityDailyReturnTest'}
$existing=@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue)
if($existing.Count){throw 'Existing editor/player present; serialize owned runs without killing user processes'}
$folder=[IO.Path]::GetFullPath($(if($Extended){'Builds/FacilityExtendedReturnValidation'}else{'Builds/FacilityDailyReturnValidation'}));[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @($argument,'-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(180000)){throw "Owned daily-return test PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh daily-return Player log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'FACILITY_CLOCKED|JOHN_ACTIVITY_RETURN|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Daily-return Player failed exit=$($p.ExitCode)"}
foreach($id in $ids){
 if([regex]::Matches($text,"PASS FACILITY_CLOCKED_RETURN slot=$id ").Count-ne1){throw "Missing unique actual clocked outeractivity $id"}
 $capture=Join-Path $folder "clocked-return-$id.png"
 if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh actual return capture $id"}
}
foreach($marker in @('JOHN_ACTIVITY_RETURN_BEGIN sequence=','JOHN_ACTIVITY_RETURN_COMPLETE sequence=')){if([regex]::Matches($text,[regex]::Escape($marker)).Count-ne$count){throw "Missing exactly $count genuine host lifecycles: $marker"}}
if(!$text.Contains("PASS FACILITY_CLOCKED_RETURNS ${word}actual-port-activities/nestedMENU9-MENU4-not-terminal/no-time-or-eligibility-forcing; NOT sleep-dayreturn-calendar-or-naturalexpiry")-or!$text.Contains('FACILITY_ENTRANCE_RESULT pass=True')){throw 'Missing bounded actual four-activity acceptance signal'}
Write-Output "PASS actual $word connected outerfacility returns: persistent fleet cursor, source B303-duration order, latest DS, independent weather/shared RNG, next B332/shared IRQ, all API/final-frame exclusion, nested MENU9/MENU4 not terminal. NOT whole port, sleep, calendar or natural expiry."
