$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnCityMessages.cs,Assets/Scripts/JohnCityDialogue.cs
$text=New-Object Sea2.Prototype.JohnCityMessages -ArgumentList (,[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-messages.bytes'))
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$d=New-Object Sea2.Prototype.JohnCityDialogue -ArgumentList $ui,$text
$c=New-Object byte[] 307200
for($i=0;$i -lt $c.Length;$i++){$c[$i]=$i%16}
$baseline=$c.Clone();$checks=0
# Source correction:3FC5 Space->13 precedes 59D7; old Space-reject expectation was wrong.
foreach($key in @(13,27,48,32)){
 $d.Open($c,642)
 if(!$d.IsOpen){throw 'Not open'}
 # Independent record14 source primitive oracle:32B rows interleaved4planes.
 foreach($part in @(@(0x2c20,128,200,8,8),@(0x2c40,408,200,8,8),@(0x2c60,128,320,8,8),@(0x2c80,408,320,8,8),@(0x2ca0,136,200,272,8),@(0x2cc0,128,208,8,112),@(0x2ce0,408,208,8,112),@(0x2d00,136,320,272,8))){
  $at=$part[0];$left=$part[1];$top=$part[2]
  for($y=0;$y -lt $part[4];$y++){for($x=0;$x -lt $part[3];$x++){
   $value=0
   for($plane=0;$plane -lt 4;$plane++){$value=$value -bor ((($ui[$at+4*($y%8)+$plane] -shr (7-($x%8))) -band 1) -shl $plane)}
   if($c[($top+$y)*640+$left+$x] -ne $value){throw 'Frame source mismatch'};$checks++
  }}
 }
 # Source DS8B5A right shadow alternating AF/5F; DS8B4A FA/F5 and8B52 AA/55 below.
 for($y=204;$y -lt 332;$y++){for($x=416;$x -lt 424;$x++){
  $b=if($y%2 -eq 0){0xaf}else{0x5f};$want=if(($b -band (128 -shr ($x%8))) -ne 0){15}else{0}
  if($c[$y*640+$x] -ne $want){throw 'Right shadow mismatch'};$checks++
 }}
 for($y=328;$y -lt 332;$y++){for($x=128;$x -lt 416;$x++){
  if($x -lt 136){$b=if($y%2 -eq 0){0xfa}else{0xf5}}else{$b=if($y%2 -eq 0){0xaa}else{0x55}}
  $want=if(($b -band (128 -shr ($x%8))) -ne 0){15}else{0}
  if($c[$y*640+$x] -ne $want){throw 'Bottom shadow mismatch'};$checks++
 }}
 for($y=0;$y -lt 480;$y++){for($x=0;$x -lt 640;$x++){
  if($x -lt 128 -or $x -ge 424 -or $y -lt 200 -or $y -ge 332){
   if($c[$y*640+$x] -ne $baseline[$y*640+$x]){throw 'Outside saved rectangle changed'};$checks++
  }
 }}
 if($d.Close($c,49) -or $d.Close($c,0)){throw 'Unaccepted key closes'}
 if(!$d.Close($c,$key) -or $d.IsOpen){throw "Accepted key failed $key"}
 for($i=0;$i -lt $c.Length;$i++){if($c[$i] -ne $baseline[$i]){throw "Snapshot restore mismatch key=$key pixel=$i"};$checks++}
}
# MESSAGE282 first glyph golden bytes independently supplied from original1.PAT9B88.
if([BitConverter]::ToString($text.Glyph(0x9677)).Replace('-','').ToLowerInvariant() -ne '00007f9f0891089108927f940892089108917f911091109620904710'){throw 'First glyph source golden mismatch'}
Write-Output "PASS JohnCityDialogue $checks independent border/shadow/outside/restore pixels; Enter Esc 0 Space accepted per3FC5+59D7; digit1/NUL rejected; source9677 glyph golden exact; instant restore adapter, wait indicator/timed restore pending."
