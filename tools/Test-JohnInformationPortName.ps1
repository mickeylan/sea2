$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnInformationPortName.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-information-port0.bytes')
$s=New-Object byte[] 65536;$t=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-slot7-event.bytes');[Array]::Copy($t,8,$s,0xca4,32117);$s[0xcae]=0
$v=New-Object Sea2.Prototype.JohnInformationPortName(,$b)
$c=New-Object byte[] 307200;for($i=0;$i-lt$c.Length;$i++){$c[$i]=[byte]($i%16)}
$before=$c.Clone();if(!$v.Draw($c,$s)){throw 'Source port0 refused'}
# Independently raster raw serialized glyphs and exact original source calls.
for($y=0;$y-lt480;$y++){for($x=0;$x-lt640;$x++){
 $want=$before[$y*640+$x]
 if($y-ge64-and$y-lt80-and$x-ge488-and$x-lt632){$want=7}
 $at=-1;$top=0
 if($y-ge48-and$y-lt62-and$x-ge488-and$x-lt536){$at=10+30*[int][Math]::Floor(($x-488)/16);$top=48}
 if($y-ge64-and$y-lt78-and$x-ge488-and$x-lt552){$at=10+30*(3+[int][Math]::Floor(($x-488)/16));$top=64}
 if($at-ge0){$want=7;if(($b[$at+2*($y-$top)+[int][Math]::Floor((($x-488)%16)/8)]-band(128-shr(($x-488)%8)))-ne0){$want=0}}
 if($c[$y*640+$x]-ne$want){throw "Port title/name pixel $x,$y"}
}}
for($i=0;$i-lt65536;$i++){if($i-eq0xcae){continue};$expected=0;if($i-ge0xca4-and$i-lt(0xca4+32117)){$expected=$t[8+$i-0xca4]};if($s[$i]-ne$expected){throw "Input DS changed $i"}}
$s[0xcae]=1;$before=$c.Clone();if($v.Draw($c,$s)){throw 'Unsupported port accepted'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$before[$i]){throw 'Unsupported port changed canvas'}}
$s[0xcae]=0;$s[0x5f58]=0x81;$s[0x5f59]=0x30;$rejected=$false;try{$v.Draw($c,$s)}catch{$rejected=$true};if(!$rejected){throw 'Unknown name accepted'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$before[$i]){throw 'Unknown glyph partially painted'}}
# Width includes the appended suffix: eight name glyphs+ninth suffix fit144px;
# nine name glyphs+tenth suffix must refuse atomically, not wrap canvas rows.
for($i=0;$i-lt20;$i++){$s[0x5f58+$i]=0}
for($i=0;$i-lt8;$i++){$s[0x5f58+2*$i]=0x96;$s[0x5f59+2*$i]=0x7a}
if(!$v.Draw($c,$s)){throw 'Eight glyph name refused'};$before=$c.Clone()
$s[0x5f68]=0x96;$s[0x5f69]=0x7a;$rejected=$false;try{$v.Draw($c,$s)}catch{$rejected=$true};if(!$rejected){throw 'Tenth total glyph accepted'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$before[$i]){throw 'Oversized name partially painted'}}
Write-Output 'PASS original port0 title/name/0906 fill 307200 independent palette pixels/65536 DS unchanged/unsupported port-glyph-width atomic refusal/nine total glyph boundary; not all information'
