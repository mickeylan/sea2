$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnTradeScreen.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-trade-screen.bytes');$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes');$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-buy-intro.bytes')
$s=[Sea2.Prototype.JohnTradeScreen]::new($b,$ui)
$r=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$r.ReadBytes(10);$texts=@{};for($i=0;$i-lt2;$i++){$id=$r.ReadUInt16();$texts[[int]$id]=$r.ReadBytes($r.ReadUInt16())};$n=$r.ReadUInt16();$font=@{};for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$font[[int]$id]=$r.ReadBytes(28)};$r.Close()
$checks=0
foreach($id in @(0x2fa,0x2fb)){
 $c=New-Object byte[] 307200;for($i=0;$i-lt307200;$i++){$c[$i]=($i*7)-band15};$expected=[byte[]]$c.Clone()
 # Independent top-frame source offset oracle, not production Tile/DrawWelcome.
 for($y=8;$y-lt136;$y++){for($x=240;$x-lt480;$x++){
  $tile=-1;$dx=0;$dy=0
  if($y-lt16){$tile=0x2ca0;if($x-lt248){$tile=0x2c20}elseif($x-ge472){$tile=0x2c40};$dy=$y-8}
  elseif($y-ge128){$tile=0x2d00;if($x-lt248){$tile=0x2c60}elseif($x-ge472){$tile=0x2c80};$dy=$y-128}
  elseif($x-lt248){$tile=0x2cc0;$dy=($y-16)%8}
  elseif($x-ge472){$tile=0x2ce0;$dy=($y-16)%8}
  if($tile-lt0){$color=7}else{$color=0;for($p=0;$p-lt4;$p++){$color=$color-bor((($ui[$tile+4*$dy+$p]-shr(7-$x%8))-band1)-shl$p)}}
  $expected[$y*640+$x]=$color
 }}
 $raw=$texts[$id];for($j=0;$j-lt$raw.Length/2;$j++){
  $code=256*$raw[2*$j]+$raw[2*$j+1];$g=$font[$code];$xx=256+16*($j%13);$yy=16+24*[int][Math]::Floor($j/13)
  for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){$color=7;if(($g[2*$y+[int][Math]::Floor($x/8)]-band(128-shr($x%8)))-ne0){$color=0};$expected[($yy+$y)*640+$xx+$x]=$color}}
 }
 $s.DrawBuyIntro($c,$bank,$id)
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "Intro$id full pixel$i"};$checks++}
}
Write-Output "PASS buy intro02FA+02FB $checks full source-frame/glyph/wrap/outside palette pixels; no ASCII substitution or transaction"
