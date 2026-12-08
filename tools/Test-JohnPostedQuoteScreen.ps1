$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPostedQuoteScreen.cs,Assets/Scripts/JohnPostedQuote.cs,Assets/Scripts/JohnPostedQuoteCursor.cs
$u=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes');$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-posted-quote-catalog.bytes')
$v=[Sea2.Prototype.JohnPostedQuoteScreen]::new($u,$b);$q=[Sea2.Prototype.JohnPostedQuote]::new($b)
$r=[IO.BinaryReader]::new([IO.MemoryStream]::new($b));[void]$r.ReadBytes(8);[void]$r.ReadBytes($r.ReadUInt16());$n=$r.ReadUInt16();for($i=0;$i-lt$n;$i++){[void]$r.ReadUInt16();[void]$r.ReadBytes($r.ReadUInt16())};$n=$r.ReadUInt16();$font=@{};for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$font[[int]$id]=$r.ReadBytes(28)};$r.Close()
# Clearly synthetic ASCII provider; NEVER exported as original ROM.
$provider=[Func[byte,byte[]]]{param($code) $a=New-Object byte[] 8;for($j=0;$j-lt8;$j++){$a[$j]=($code+17*$j)-band255};return ,$a}
$c=New-Object byte[] 307200;for($i=0;$i-lt307200;$i++){$c[$i]=($i*3)-band15};$base=[byte[]]$c.Clone()
foreach($bad in @($null,[Func[byte,byte[]]]{param($code)return ,([byte[]]@(0))})){
 $failed=$false;try{[void]$v.Draw($c,11,36,24,$bad)}catch{$failed=$true};if(!$failed){throw 'Invalid ROM accepted'}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw "Partial quote paint$i"}}
}
$count=0
foreach($word in @(36,32768,65535)){
 $want=[byte[]]$base.Clone()
 # Source 0000:8F03 DX8 frame/DX10h text ->7358/443C->0164 bank+40.
 # Keep logical row for independent DATA1 decoding; paint physical row+40.
 for($y=8;$y-lt136;$y++){for($x=240;$x-lt480;$x++){
  $tile=-1;$row=0
  if($y-lt16){$tile=0x2ca0;$row=$y-8;if($x-lt248){$tile=0x2c20}elseif($x-ge472){$tile=0x2c40}}
  elseif($y-ge128){$tile=0x2d00;$row=$y-128;if($x-lt248){$tile=0x2c60}elseif($x-ge472){$tile=0x2c80}}
  elseif($x-lt248){$tile=0x2cc0;$row=($y-16)%8}elseif($x-ge472){$tile=0x2ce0;$row=($y-16)%8}
  $color=7;if($tile-ge0){$color=0;for($p=0;$p-lt4;$p++){$color=$color-bor((($u[$tile+4*$row+$p]-shr(7-$x%8))-band1)-shl$p)}};$want[($y+40)*640+$x]=$color
 }}
 $raw=$q.FormatGoodWord(11,[UInt16]$word);$x=32;$y=16
 for($i=0;$i-lt$raw.Length;$i++){
  $code=[int]$raw[$i];if($code-eq10){if($x-ne32){$x=32;$y+=24};continue}
  $width=8;$height=16
  if($code-ge129){$code=256*$code+$raw[++$i];$g=$font[$code];$width=16;$height=14}else{$g=$provider.Invoke([byte]$code)}
  for($yy=0;$yy-lt$height;$yy++){for($xx=0;$xx-lt$width;$xx++){
   $at=[int][Math]::Floor($yy/2);if($width-eq16){$at=2*$yy+[int][Math]::Floor($xx/8)}
   $color=7;if(($g[$at]-band(128-shr($xx%8)))-ne0){$color=0};$want[($y+40+$yy)*640+8*$x+$xx]=$color
  }}
  $x+=$width/8;if($x-gt56){$x=32;$y+=24}
 }
 $c=[byte[]]$base.Clone();$layout=$v.Draw($c,11,[UInt16]$word,24,$provider)
 if($layout.XByte-ne$x-or$layout.Y-ne$y){throw 'Quote renderer cursor'}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$want[$i]){throw "Quote pixel word$word at$i"};$count++}
}
Write-Output "PASS originalMESSAGE96+PAT+DATA1frame/$count fullpalettepixels/source-bank40-top48-text56/3signedpricecases/2ROMrejectbeforeVRAM; syntheticASCII fixture ONLY not verifiedROM/normalUI transaction"
