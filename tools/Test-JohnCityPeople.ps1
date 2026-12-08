$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnCityPeople.cs,Assets/Scripts/JohnNpcWalkingRule.cs
$sprites=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-npcs.bytes')
$p=New-Object Sea2.Prototype.JohnCityPeople -ArgumentList (,$sprites)
$xs=@(39,52,79,34,43,56,255,38);$ys=@(60,35,64,47,60,35,255,47)
$states=@(2,2,2,2,0,1,2,3)
$count=0
foreach($time in @(11,12,24,59,60)){
 for($y=0;$y -lt 96;$y++){for($x=0;$x -lt 96;$x++){
  $expected=0
  if($time -ge 12 -and $time -lt 60){
   for($i=0;$i -lt 8;$i++){
    if($x -ge $xs[$i]-1 -and $x -le $xs[$i]+1 -and $y -ge $ys[$i]-1 -and $y -le $ys[$i]+1){
     if($i -gt 3 -and $states[$i] -eq 2){$expected=7}else{$expected=$i+1};break
    }
   }
  }
  if($p.Contact($x,$y,$time) -ne $expected){throw "Contact mismatch $x,$y time=$time"};$count++
 }}
}
for($i=0;$i -lt 8;$i++){
 if($i -lt 4){$source=(4+4*($i%2)+$states[$i])*1280;if(($xs[$i]+$ys[$i])%2 -eq 0){$source+=640}}
 else{$source=($states[$i]+12)*2*640}
 if($p.Source($i) -ne $source){throw "Source mismatch NPC$i"};$count++
}
# Independent single visible NPC4 sample in initial viewport. Its block0 starts
# rec6+2800h; source offset is combined buffer3C00h minus1400h, NOT plus1400h.
$c=New-Object byte[] 307200
for($i=0;$i -lt $c.Length;$i++){$c[$i]=9}
$p.Paint($c,42,54)
for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){
 $block=[int][Math]::Floor($y/16)*2+[int][Math]::Floor($x/16)
 $at=0x2800+160*$block;$pixelRow=$y%16;$bit=7-($x%8)
 $pos=$pixelRow*2+[int][Math]::Floor(($x%16)/8)
 $mask=($sprites[$at+128+$pos] -shr $bit) -band 1;$want=0
 for($plane=0;$plane -lt 4;$plane++){
  $dataBit=($sprites[$at+32*$plane+$pos] -shr $bit) -band 1
  $backgroundBit=(9 -shr $plane) -band 1
  $want=$want -bor ((($backgroundBit -band $mask) -bor $dataBit) -shl $plane)
 }
 if($c[(144+$y)*640+112+$x] -ne $want){throw "NPC mask/source mismatch x=$x y=$y"};$count++
}}
# Invisible FF/FF object must not cause an out-of-buffer write.
$p.Paint((New-Object byte[] 307200),72,72)
Write-Output "PASS JohnCityPeople $count checks: all96x96 contacts/time edges;8exact source offsets;1024sprite pixels independent common-mask oracle;FF sentinel outside viewport. Static baseline, conditional override/RNG pending."
