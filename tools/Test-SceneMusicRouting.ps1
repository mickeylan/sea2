$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/OriginalSceneMusic.cs
$m=[Sea2.Prototype.OriginalSceneMusic]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/scene-music-routing.bytes'))
$map=@(21,19,22,18,2,3,4,7,6,5,11,9,8,10,1,13,14,15,16,20,17,12,0,0)
for($i=0;$i-lt24;$i++){if($m.DriverResource($i)-ne$map[$i]){throw "Driver map$i"}}
for($i=0;$i-lt6;$i++){if($m.SeaLogical($i)-ne(4+$i)){throw "Sixprotagonistsea$i"}}
if($m.TitleLogical-ne3-or$m.DriverResource($m.TitleLogical)-ne18){throw 'Title context'}
$d=New-Object byte[] 65536;$logical=@(10,10,10,11,12,11,11,11,11,12,13,14,14)
for($port=0;$port-lt100;$port++){$d[0xcae]=$port;for($c=0;$c-lt13;$c++){$d[0x6a80+37*$port+0x21]=$c;if($m.CityLogical($d)-ne$logical[$c]){throw "City$port/culture$c"}}}
for($port=100;$port-lt256;$port++){$d[0xcae]=$port;if($m.CityLogical($d)-ne15){throw 'Othercitycontext'}}
for($slot=0;$slot-lt12;$slot++){$expected=-1;if($slot-eq1){$expected=19};if($slot-eq5){$expected=18};if($m.FacilityLogical($slot)-ne$expected){throw "Facility$slot must inherit or select source logical"}}
$d[0xcae]=255;if($m.FacilityReturnLogical($d)-ne-1){throw 'Departure must not restorecitymusic'}
$d[0xcae]=0;$d[0x6aa1]=0;if($m.FacilityReturnLogical($d)-ne10){throw 'Port0 cityrestore'}
$d[0x3e4]=1;$d[0xca4]=4;$cases=0
foreach($playing in @($false,$true)){foreach($pending in @(0,255)){for($last=0;$last-lt24;$last++){for($requested=0;$requested-lt24;$requested++){
 $d[0x8c1e]=$last;$d[0x8c1f]=$pending;$p=$m.Plan($d,$requested,$playing);$starts=!($playing-and$last-eq$requested-and$pending-eq0)
 if($p.Starts-ne$starts-or$p.RecordsLogical-ne$starts-or$p.Deferred){throw '9670 sameplaying/pending decision'}
 if($starts){$stop=0;if($playing){$stop=20};if($p.DriverResource-ne$map[$requested]-or$p.StopParameter-ne$stop){throw 'Resource/stop14h is not track20'}}
 $cases++
}}}}
$before=[byte[]]$d.Clone();[void]$m.Plan($d,3,$true);for($i=0;$i-lt65536;$i++){if($d[$i]-ne$before[$i]){throw 'Pure routing mutatedDS'}}
$d[0xca4]=0;$p=$m.Plan($d,255,$true);if(!$p.RecordsLogical-or!$p.Deferred-or$p.Starts){throw 'Disabled branch precedes invalidID check'}
$d[0x3e4]=0;$p=$m.Plan($d,3,$true);if($p.RecordsLogical-or$p.Starts){throw 'Uninitialized driver must no-op'}
$d[0x3e4]=1;$d[0xca4]=4;$p=$m.Plan($d,24,$true);if($p.RecordsLogical-or$p.Starts){throw 'Enabled invalidID must no-op'}
Write-Output "PASS SceneMusic 24driverIDs/6sea/1300culturecities/156othercontexts/12facilities/$cases requestdecisions/65536DSunchanged/init+disabled+invalidguards; no runtimeaudio or scene integration claimed"
