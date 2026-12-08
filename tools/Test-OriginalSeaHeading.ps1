$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/OriginalSeaHeading.cs
$count=0
$xy=@(@(0,-1),@(1,-1),@(1,0),@(1,1),@(0,1),@(-1,1),@(-1,0),@(-1,-1))
for($h=0;$h-lt8;$h++){
 if([Sea2.Prototype.OriginalSeaHeading]::DeltaX($h)-ne$xy[$h][0]-or[Sea2.Prototype.OriginalSeaHeading]::DeltaY($h)-ne$xy[$h][1]){throw 'Compass'};$count++
 for($mask=0;$mask-lt8;$mask++){
  $seen=[Collections.Generic.List[int]]::new();$blocked=[Collections.Generic.List[int]]::new()
  $probe=[Func[int,bool]]{param($dir)$idx=$seen.Count;$seen.Add($dir);return (($mask-band(1-shl$idx))-ne0)}
  $fail=[Action]{$blocked.Add(1)}
  $result=[Sea2.Prototype.OriginalSeaHeading]::TryDirections(255,$h,$probe,$fail)
  $order=@($h,(($h+1)%8),(($h+7)%8));$success=-1
  for($i=0;$i-lt3;$i++){if(($mask-band(1-shl$i))-ne0){$success=$i;break}}
  $expected=8;$calls=3;if($success-ge0){$expected=$order[$success];$calls=$success+1}
  if($result-ne$expected-or$seen.Count-ne$calls-or$blocked.Count-ne[int]($success-lt0)){throw "Probe h$h mask$mask"}
  for($i=0;$i-lt$calls;$i++){if($seen[$i]-ne$order[$i]){throw 'Wrong directional order'}};$count++
 }
}
for($port=0;$port-lt255;$port++){for($h=0;$h-le8;$h++){
 $result=[Sea2.Prototype.OriginalSeaHeading]::TryDirections([byte]$port,$h,$null,$null)
 if($result-ne8){throw 'City entered sea step'};$count++
}}
if([Sea2.Prototype.OriginalSeaHeading]::TryDirections(255,8,$null,$null)-ne8){throw 'Stop sentinel'};$count++
foreach($bad in @(-1,9)){$refused=$false;try{[void][Sea2.Prototype.OriginalSeaHeading]::TryDirections(255,$bad,$null,$null)}catch{$refused=$true};if(!$refused){throw 'Bad heading accepted'};$count++}
Write-Output "PASS OriginalSeaHeading $count checks/8compass/64collisionmasks/2295cityguards/stop8/clockwise-then-counterclockwise/noextrascan; direction owner ONLY not speed/map/realdeparture"
for($h=0;$h-lt8;$h++){for($win=0;$win-lt4;$win++){
 $seen=[Collections.Generic.List[int]]::new();$blocked=[Collections.Generic.List[int]]::new()
 $raw=[System.Func[int,System.UInt16]]{param($dir)$idx=$seen.Count;$seen.Add($dir);if($idx-eq$win){return [System.UInt16]0};return [System.UInt16]65535}
 $r=[Sea2.Prototype.OriginalSeaHeading]::TryReturnCodes(255,$h,$raw,[Action]{$blocked.Add(1)})
 $order=@($h,(($h+1)%8),(($h+7)%8));$expect=8;$calls=3;$fails=1
 if($win-lt3){$expect=$order[$win];$calls=$win+1;$fails=0}
 if($r-ne$expect-or$seen.Count-ne$calls-or$blocked.Count-ne$fails){throw 'Raw AX inversion'}
}}
Write-Output 'PASS sea32raw-AXpatterns/AX0success/FFFFfailure/3JEtarget31A3B semantics; no collision formula claim'
