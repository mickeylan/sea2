$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnGoodsGrid.cs,Assets/Scripts/JohnGoodsScreen.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-goods-grid.bytes');$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$screen=[Sea2.Prototype.JohnGoodsScreen]::new($bank,$ui);$s=$d.State();$s[0xcae]=0;$grid=[Sea2.Prototype.JohnGoodsGrid]::new($s)
$c=New-Object byte[] 307200;for($i=0;$i-lt307200;$i++){$c[$i]=9}
$failed=$false;try{$screen.Draw($c,$grid,$null)}catch{$failed=$_.Exception.Message.Contains('ROM ASCII')};if(!$failed){throw 'Missing realROM silently substituted'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne9){throw 'MissingROM partially drew VRAM'}}
$bad=[Func[int,byte[]]]{param($ch) return [byte[]]@(0)};$failed=$false;try{$screen.Draw($c,$grid,$bad)}catch{$failed=$_.Exception.Message.Contains('8x8 ROM')};if(!$failed){throw 'InvalidROM accepted'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne9){throw 'InvalidROM partially drew VRAM'}}
# Marked synthetic fixture only: never installed in normal player or called realROM.
$synthetic=[Func[int,byte[]]]{param($ch) $g=New-Object byte[] 8;if($ch-ne32){for($j=0;$j-lt8;$j++){$g[$j]=(($ch*13+$j*17)-band255)}};return $g}
$r=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$r.ReadBytes(8);$picture=$r.ReadBytes(368*152);$n=$r.ReadUInt16();$texts=@{};for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$texts[[int]$id]=$r.ReadBytes($r.ReadUInt16())};$n=$r.ReadUInt16();$font=@{};for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$font[[int]$id]=$r.ReadBytes(28)};$r.Close()
$expected=[byte[]]$c.Clone()
function Raw($raw,$xx,$yy,$wrap){
 $origin=$xx;$fg=0;$bg=7;$i=0
 while($i-lt$raw.Length){$a=$raw[$i];$i++
  if($a-eq27){$kind=$raw[$i];$color=$raw[$i+1]-48;$i+=2;if($kind-eq67){$fg=$color}else{$bg=$color};continue}
  if($a-lt128){$w=8;$h=16;$glyph=$synthetic.Invoke($a)}else{$w=16;$h=14;$glyph=$font[256*$a+$raw[$i]];$i++}
  for($y=0;$y-lt$h;$y++){for($x=0;$x-lt$w;$x++){
   if($w-eq8){$at=[int][Math]::Floor($y/2)}else{$at=2*$y+[int][Math]::Floor($x/8)}
   $color=$bg;if(($glyph[$at]-band(128-shr($x%8)))-ne0){$color=$fg};$expected[($yy+$y)*640+$xx+$x]=$color
  }};$xx+=$w;if($wrap-and$xx-gt448){$xx=$origin;$yy+=24}
 }
}
# Topframe independently selected source tile by pixel region.
for($y=8;$y-lt136;$y++){for($x=240;$x-lt480;$x++){
 $tile=-1;$row=0
 if($y-lt16){$tile=0x2ca0;if($x-lt248){$tile=0x2c20}elseif($x-ge472){$tile=0x2c40};$row=$y-8}
 elseif($y-ge128){$tile=0x2d00;if($x-lt248){$tile=0x2c60}elseif($x-ge472){$tile=0x2c80};$row=$y-128}
 elseif($x-lt248){$tile=0x2cc0;$row=($y-16)%8}elseif($x-ge472){$tile=0x2ce0;$row=($y-16)%8}
 $color=7;if($tile-ge0){$color=0;for($p=0;$p-lt4;$p++){$color=$color-bor((($ui[$tile+4*$row+$p]-shr(7-$x%8))-band1)-shl$p)}};$expected[$y*640+$x]=$color
}}
# MESSAGE5 exact known template first8glyph + local2glyph + punctuation.
$msg=[Collections.Generic.List[byte]]::new();$raw=$texts[0x105]
for($i=0;$i-lt$raw.Length;$i++){if($raw[$i]-eq37-and$raw[$i+1]-eq115){$msg.AddRange([byte[]]$texts[16]);$i++}else{$msg.Add($raw[$i])}}
Raw $msg.ToArray() 256 16 $true
for($y=0;$y-lt152;$y++){[Array]::Copy($picture,368*$y,$expected,(176+$y)*640+104,368)}
Raw $texts[0x200] 144 184 $false;Raw $texts[0x200] 336 184 $false
# Fixed10 source names and independent current price array read by hand from expression owner.
$goods=@(11,12,14,15,21,24,25,41,44,16)
for($j=0;$j-lt10;$j++){
 $name=$texts[$goods[$j]];$row=[Collections.Generic.List[byte]]::new();for($k=$name.Length;$k-lt10;$k++){$row.Add(32)};$row.AddRange([byte[]]$name);$row.Add(32)
 # Price calculation already independently covered by PostedPurchase test; here measure formatting pixels.
 $row.AddRange([Text.Encoding]::ASCII.GetBytes($grid.Price($j).ToString().PadLeft(5)))
 Raw $row.ToArray() (128+176*($j-band1)) (208+24*[int][Math]::Floor($j/2)) $false
}
for($y=208;$y-lt224;$y++){for($x=128;$x-lt256;$x++){$expected[$y*640+$x]=$expected[$y*640+$x]-bxor7}}
$screen.Draw($c,$grid,$synthetic)
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "Goods full source+synthetic pixel$i"}}
Write-Output 'PASS goods screen 921600 palette comparisons/two fail-before-draw ROM guards/GRAPH22 ten names+prices/headerC6C0/localMSG5/128x16XOR7; SYNTHETIC ASCII ONLY, normal UI not certified'
