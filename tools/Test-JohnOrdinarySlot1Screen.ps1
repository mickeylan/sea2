$ErrorActionPreference='Stop'
Add-Type -Path @('Assets/Scripts/JohnTradeScreen.cs','Assets/Scripts/JohnOrdinarySlot1Screen.cs')
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-ordinary-slot1.bytes')
$trade=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-trade-screen.bytes')
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$bankOriginal=$bank.Clone();$tradeOriginal=$trade.Clone();$uiOriginal=$ui.Clone()
$screen=New-Object Sea2.Prototype.JohnOrdinarySlot1Screen -ArgumentList $bank,$ui,$trade
$bank[0]=0;$trade[0]=0;$ui[0]=0
$c=New-Object byte[] 307200
for($i=0;$i -lt $c.Length;$i++){$c[$i]=[byte](($i*37+11)%16)}
$underlay=$c.Clone();$screen.Draw($c)
# Reconstruct source regions independently from pinned inputs and package format.
function Tile([byte[]]$dst,[int]$at,[int]$x,[int]$y,[int]$w,[int]$h){
 for($dy=0;$dy -lt $h;$dy++){for($col=0;$col -lt $w;$col++){for($bit=0;$bit -lt 8;$bit++){
  $color=0;for($p=0;$p -lt 4;$p++){$color=$color -bor ((($uiOriginal[$at+($dy%8)*4+$p] -shr (7-$bit)) -band 1) -shl $p)}
  $dst[($y+$dy)*640+$x+$col*8+$bit]=[byte]$color
 }}}
}
$want=$underlay.Clone()
for($j=0;$j -lt 6;$j++){for($i=0;$i -lt 3;$i++){
 for($row=0;$row -lt 64;$row++){for($x=0;$x -lt 64;$x++){$want[(48+64*$j+$row)*640+96+128*$i+$x]=[byte](($uiOriginal[0x3ca0+$row*8+[Math]::Floor($x/8)] -shr (7-$x%8)) -band 1)}}
 for($row=0;$row -lt 32;$row++){for($x=0;$x -lt 64;$x++){
  $want[(80+64*$j+$row)*640+160+128*$i+$x]=[byte](($uiOriginal[0x3ca0+$row*8+[Math]::Floor($x/8)] -shr (7-$x%8)) -band 1)
  $want[(48+64*$j+$row)*640+160+128*$i+$x]=[byte](($uiOriginal[0x3da0+$row*8+[Math]::Floor($x/8)] -shr (7-$x%8)) -band 1)
 }}
}}
$pos=14;$picture=New-Object byte[] (136*112);[Array]::Copy($bankOriginal,$pos,$picture,0,$picture.Length);$pos+=$picture.Length
$textLen=[BitConverter]::ToUInt16($bankOriginal,12);$text=New-Object byte[] $textLen;[Array]::Copy($bankOriginal,$pos,$text,0,$textLen);$pos+=$textLen
$count=[BitConverter]::ToUInt16($bankOriginal,$pos);$pos+=2;$glyph=@{}
for($i=0;$i -lt $count;$i++){$code=[int][BitConverter]::ToUInt16($bankOriginal,$pos);$pos+=2;$g=New-Object byte[] 28;[Array]::Copy($bankOriginal,$pos,$g,0,28);$pos+=28;$glyph[[string]$code]=$g}
for($y=0;$y -lt 112;$y++){[Array]::Copy($picture,$y*136,$want,(56+$y)*640+104,136)}
Tile $want 0x2c20 240 8 1 8;Tile $want 0x2ca0 248 8 28 8;Tile $want 0x2c40 472 8 1 8
Tile $want 0x2cc0 240 16 1 112;Tile $want 0x2ce0 472 16 1 112
for($y=16;$y -lt 128;$y++){for($x=248;$x -lt 472;$x++){$want[$y*640+$x]=7}}
Tile $want 0x2c60 240 128 1 8;Tile $want 0x2d00 248 128 28 8;Tile $want 0x2c80 472 128 1 8
$xb=32;$yy=16
for($i=0;$i -lt $text.Length-1;){if($text[$i] -eq 10){$xb=32;$yy+=24;$i++;continue};$code=[int]$text[$i]*256+[int]$text[$i+1];$g=$glyph[[string]$code]
 for($y=0;$y -lt 14;$y++){for($x=0;$x -lt 16;$x++){$want[($yy+$y)*640+$xb*8+$x]=[byte]( $(if((($g[$y*2+[Math]::Floor($x/8)] -shr (7-$x%8)) -band 1) -eq 0){7}else{0}) )}}
 $xb+=2;$i+=2;if($xb -gt 56){$xb=32;$yy+=24}
}
$checks=0
for($i=0;$i -lt 307200;$i++){if($c[$i] -ne $want[$i]){throw "pixel mismatch $i"};$checks++}
# Explicit full-underlay check outside every source-owned rectangle.
for($y=0;$y -lt 480;$y++){for($x=0;$x -lt 640;$x++){$decor=($x -ge 96 -and $x -lt 480 -and $y -ge 48 -and $y -lt 432);$dialog=($x -ge 240 -and $x -lt 480 -and $y -ge 8 -and $y -lt 136)
 if(!$decor -and !$dialog){if($c[$y*640+$x] -ne $underlay[$y*640+$x]){throw "underlay changed $x,$y"};$checks++}
}}
if([BitConverter]::ToString($bankOriginal) -eq [BitConverter]::ToString($bank)){throw 'input clone test did not alter caller bank fixture'}
$bad=$bankOriginal.Clone();$bad[$bad.Length-1]=$bad[$bad.Length-1] -bxor 1
try{New-Object Sea2.Prototype.JohnOrdinarySlot1Screen -ArgumentList $bad,$uiOriginal,$tradeOriginal|Out-Null;throw 'corrupt bank accepted'}catch{if($_.Exception.Message -like '*accepted*'){throw}}
$short=New-Object byte[] 307199
try{$screen.Draw($short);throw 'bad canvas accepted'}catch{if($_.Exception.Message -like '*accepted*'){throw}}
for($i=0;$i -lt $short.Length;$i++){if($short[$i] -ne 0){throw 'refusal mutated bad canvas'}}
Write-Output "PASS JohnOrdinarySlot1Screen $checks exact/full-underlay pixels; cloned inputs; corrupt bank and canvas refused"
