$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnInformationAsciiFallback.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/windows-information-ascii.bytes')
$old=[Sea2.Prototype.JohnInformationAsciiFallback]::new($bank)
$f=[Sea2.Prototype.JohnInformationAsciiFallback]::new($bank,$true)
# Independent row strings; each output cell has one blank column at either side
# and a blank eighth row. No covered-ink downsampling merging counters/strokes.
$rows=@('01110/10001/10011/10101/11001/10001/01110','00100/01100/00100/00100/00100/00100/01110','01110/10001/00001/00010/00100/01000/11111','11110/00001/00001/01110/00001/00001/11110','00010/00110/01010/10010/11111/00010/00010','11111/10000/10000/11110/00001/00001/11110','01110/10000/10000/11110/10001/10001/01110','11111/00001/00010/00100/01000/01000/01000','01110/10001/10001/01110/10001/10001/01110','01110/10001/10001/01111/00001/00001/01110')
$seen=@{};$checks=0
for($d=0;$d-lt10;$d++){$g=$f.Glyph(48+$d);$pattern=$rows[$d].Split('/');for($y=0;$y-lt8;$y++){for($x=0;$x-lt8;$x++){$expected=$false;if($y-lt7-and$x-ge1-and$x-le5){$expected=$pattern[$y][$x-1]-eq'1'};if((($g[$y]-band(128-shr$x))-ne0)-ne$expected){throw "Digit$d pixel$x,$y"};$checks++}};$id=[BitConverter]::ToString($g);if($seen.ContainsKey($id)){throw 'Duplicate digits'};$seen[$id]=$true;$g[0]=255;if($f.Glyph(48+$d)[0]-eq255){throw 'Mutable digit alias'}}
foreach($c in 32,45,46,58,65,77,80){if([BitConverter]::ToString($f.Glyph($c))-ne[BitConverter]::ToString($old.Glyph($c))){throw "Non-digit$c changed"};$checks++}
Write-Output "PASS readable digits $checks independent pixel/non-digit assertions/10distinct5x7-original8x8cells/blankgutters/clone/legacybankunchanged; user-requested readability NOT originalROM"
