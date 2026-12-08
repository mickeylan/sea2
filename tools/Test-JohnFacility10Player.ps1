$ErrorActionPreference='Stop'
$folder=[IO.Path]::GetFullPath('Builds/Facility10Validation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList @('-facility10Test','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log) -PassThru
if(!$p.WaitForExit(180000)){throw "Owned slot10 test PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'Missing fresh slot10 Player log'}
$text=[IO.File]::ReadAllText($log)
$text -split "`n"|Where-Object{$_ -match 'FACILITY_ENTRANCE|FACILITY10|FACILITY_MENU0F_SOURCE|INITIAL_FACILITY|TITLE_MUSIC|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Facility10 Player failed exit=$($p.ExitCode)"}
if(!$text.Contains('PASS FACILITY10_CONTINUATION realwalk/5A-5E-first/59-repeat/flag80-90-91-B1-B3-BB/event07-09-10-11/ship10/postship58/no-injected-flags-time-RNG')){throw 'Missing actual natural flag7 story continuation'}
if(!$text.Contains('PASS FACILITY_MENU0F_SOURCE_POSITION actualwalk/retainedBB/greeting11/physical-top144-row0pointer160/oldY120-frame144-gap176-refused/notice-not-business/DS65536-pixels307200-restore/noRNG')){throw 'Missing actual MENU0F physical+40 pointer and restore assertion'}
foreach($count in @(5,1)){if(!$text.Contains("PASS FACILITY_ENTRANCE_PLAYER slot=10 waits=$count/")){throw "Missing actual slot10 $count waits"}}
foreach($name in @('facility10-5a','facility10-5b','facility10-5c','facility10-5d','facility10-5e','facility10-59','facility10-return','facility5-postship-bb-58','ordinary-menu0f-physical144','ordinary-menu0f-return')){
 $path=Join-Path $folder ($name+'.png');if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh source picture/page $name"}
}
if(!$text.Contains('FACILITY_ENTRANCE_RESULT pass=True')){throw 'No terminal actual route assertion'}
Write-Output 'PASS actual facility10 first/repeat/source GRAPH+PAT+windows/mixer; natural80->90->91->B1->B3->BB through07/09/10/11 and realship10/palace58; fresh1920x1080 captures; NOT all facility10 later business or nativeinput certification'
