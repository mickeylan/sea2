$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnInformationNumbers.cs,Assets/Scripts/JohnInformationAsciiFallback.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-slot7-event.bytes')
$s=New-Object byte[] 65536;[Array]::Copy($b,8,$s,0xca4,32117);$s[0xcae]=0;$s[0x532]=21
$a=New-Object Sea2.Prototype.JohnInformationAsciiFallback(,[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/windows-information-ascii.bytes'))
$c=New-Object byte[] 307200;$g=[Func[int,byte[]]]{param($v)$a.Glyph($v)}
[Sea2.Prototype.JohnInformationNumbers]::Draw($c,$s,$g)
$v=@('1522','    0','  780','    0','  770','    0',' 100')
if(([Sea2.Prototype.JohnInformationNumbers]::Text($s)-join'|')-ne($v-join'|')){throw 'Raw original initial numeric values'}
for($y=0;$y-lt480;$y++){for($x=0;$x-lt640;$x++){
 $expect=0
 for($j=0;$j-lt7;$j++){
  $left=560;$top=136+32*($j-2);if($j-eq0){$left=48;$top=56};if($j-eq1){$left=48;$top=288}
  if($y-ge$top-and$y-lt($top+16)-and$x-ge$left-and$x-lt($left+8*$v[$j].Length)){
   $char=[int]$v[$j][[int][Math]::Floor(($x-$left)/8)];$bits=$a.Glyph($char);$expect=7
   if(($bits[[int][Math]::Floor(($y-$top)/2)]-band(128-shr(($x-$left)%8)))-ne0){$expect=0}
  }
 }
 if($c[$y*640+$x]-ne$expect){throw "Pixel $x,$y"}
}}
for($i=0;$i-lt256;$i++){$s[0x532]=[byte]$i;$r=[Sea2.Prototype.JohnInformationNumbers]::Text($s);if($r[0]-ne('15'+($i+1).ToString().PadLeft(2))){throw "Year $i"}}
Write-Output 'PASS information numbers seven original calls/307200 independent fullcanvas pixels/256 minimumwidthyears; WindowsDefault compatibility, labels NOT claimed'
# Source month table is a separate authenticated local artifact, not the production formatter.
$months=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes('Builds/PortEntryEvidence/DS-month-strings.bin')).Split([char]0)
for($m=0;$m-lt12;$m++){for($d=0;$d-lt256;$d++){
 $s[0x533]=[byte]$m;$s[0x534]=[byte]$d
 $expected=$months[$m]+'.'+($d+1).ToString().PadLeft(2)
 if([Sea2.Prototype.JohnInformationNumbers]::CalendarText($s)-ne$expected){throw "Calendar month=$m day=$d"}
}}
$c=New-Object byte[] 307200;[Sea2.Prototype.JohnInformationNumbers]::DrawCalendar($c,$s,$g)
$expected=' 12.256'
for($y=0;$y-lt480;$y++){for($x=0;$x-lt640;$x++){
 $pixel=0
 if($y-ge80-and$y-lt96-and$x-ge24-and$x-lt80){
  $char=[int]$expected[[int][Math]::Floor(($x-24)/8)];$bits=$a.Glyph($char);$pixel=7
  if(($bits[[int][Math]::Floor(($y-80)/2)]-band(128-shr(($x-24)%8)))-ne0){$pixel=0}
 }
 if($c[$y*640+$x]-ne$pixel){throw "Calendar pixel $x,$y"}
}}
$c=New-Object byte[] 307200;$missing=[Func[int,byte[]]]{param($v)if($v-eq46){return $null};$a.Glyph($v)}
$rejected=$false;try{[Sea2.Prototype.JohnInformationNumbers]::DrawCalendar($c,$s,$missing)}catch{$rejected=$true}
if(!$rejected-or($c|Where-Object {$_-ne0}).Count-ne0){throw 'Calendar missing glyph must reject before paint'}
$s[0x533]=12;$rejected=$false;try{[Sea2.Prototype.JohnInformationNumbers]::CalendarText($s)}catch{$rejected=$true};if(!$rejected){throw 'Calendar unsupported index'}
Write-Output 'PASS original padded month table x256 unsigned days=3072 cases/307200 calendar fullcanvas pixels/atomic missing glyph/invalid index; WindowsDefault compatibility only'
