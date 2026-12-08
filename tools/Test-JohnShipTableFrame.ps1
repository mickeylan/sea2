$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnShipTableFrame.cs
$u=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes');$frame=[Sea2.Prototype.JohnShipTableFrame]::new($u)
$c=New-Object byte[] 307200;for($i=0;$i-lt$c.Length;$i++){$c[$i]=($i*7+[int][Math]::Floor($i/640))-band15};$old=[byte[]]$c.Clone();$expected=[byte[]]$c.Clone()
for($y=152;$y-lt352;$y++){for($x=416;$x-lt640;$x++){$expected[$y*640+$x]=7}}
# Independent source instruction-order rectangles, physical coordinates, explicit first-row tile IDs.
$tiles=[Collections.Generic.List[object]]::new()
# Source draw order matters: vertical left border is overwritten by header separators.
$specs=@(@(0x39a0,416,152,1,0,0),@(0x39c0,424,152,26,8,0),@(0x39e0,632,152,1,0,0),@(0x3a00,416,160,23,0,8),@(0x3a20,632,160,1,0,0),@(0x3a40,416,168,1,0,0),@(0x3a60,424,168,26,8,0),@(0x3a80,632,168,1,0,0),@(0x3aa0,416,176,1,0,0),@(0x3ac0,424,176,24,8,0),@(0x3ae0,616,176,1,0,0),@(0x3b00,616,184,20,0,8),@(0x3b20,416,344,1,0,0),@(0x3a60,424,344,24,8,0),@(0x3b40,616,344,1,0,0),@(0x3b60,624,192,18,0,8),@(0x3b80,632,192,18,0,8))
foreach($spec in $specs){for($k=0;$k-lt$spec[3];$k++){$tiles.Add(@($spec[0],($spec[1]+$k*$spec[4]),($spec[2]+$k*$spec[5]),8,8))}}
# Final double-width16x16 caps override scroll sides.
$tiles.Add(@(0x3ba0,624,176,16,16));$tiles.Add(@(0x3c20,624,336,16,16))
foreach($t in $tiles){for($y=0;$y-lt$t[4];$y++){for($x=0;$x-lt$t[3];$x++){$col=0;for($p=0;$p-lt4;$p++){$a=$t[0]+4*($t[3]/8)*$y+4*[int][Math]::Floor($x/8)+$p;$col=$col-bor((($u[$a]-shr(7-$x%8))-band1)-shl$p)};$expected[($t[2]+$y)*640+$t[1]+$x]=$col}}}
for($y=193;$y-le334;$y++){for($x=629;$x-le634;$x++){$expected[$y*640+$x]=7}}
$frame.Open($c)
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "TABLE static tile pixel$i expected$($expected[$i]) got$($c[$i])"}}
$failed=$false;try{$frame.Open($c)}catch{$failed=$true};if(!$failed){throw 'Nested save overwrote original'}
$frame.Restore($c);for($i=0;$i-lt307200;$i++){if($c[$i]-ne$old[$i]){throw "TABLE restore$i"}}
Write-Output 'PASS type4 TABLE 614400 full palette pixels/19tile groups/224x200 saved10rowbackground/inclusive scrollbar629..634x193..334/15210&1527B bottomSUB8=>304 correction/restore/nested refuse; FRAME ONLY no title/ship/ROM input'
