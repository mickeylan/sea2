$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnInformationAsciiFallback.cs
Add-Type -Path Assets/Scripts/JohnWindowsAsciiFallback.cs
$prefix='Assets/StreamingAssets/OriginalCity/windows-information-ascii'
$bank=[IO.File]::ReadAllBytes($prefix+'.bytes');$meta=Get-Content ($prefix+'.json') -Raw|ConvertFrom-Json
if($meta.originalRom-ne$false-or$meta.kind-ne'user-authorized-windows-default-compatibility-fallback'){throw 'Explicit compatibility provenance required'}
$f=[Sea2.Prototype.JohnInformationAsciiFallback]::new($bank)
$old=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/windows-ascii-fallback.bytes');$purchase=[Sea2.Prototype.JohnWindowsAsciiFallback]::new($old)
$expected=@(32,45,46,48,49,50,51,52,53,54,55,56,57,58,65,77,80)
if($bank.Length-ne162-or$old.Length-ne117-or($meta.codes-join ',')-ne($expected-join ',')){throw 'Exact repertoire/length'}
$seen=@{};$checks=0
foreach($c in $expected){
 $g=$f.Glyph($c);if($g.Length-ne8){throw 'Glyph rows'}
 if($c-eq32){if(($g|Measure-Object -Sum).Sum-ne0){throw 'Space not blank'}}else{if(($g|Measure-Object -Sum).Sum-eq0){throw "Empty glyph$c"};$id=[BitConverter]::ToString($g);if($seen.ContainsKey($id)){throw "Duplicate glyph$c"};$seen[$id]=$true}
 $g[0]=$g[0]-bxor255;if($g[0]-eq$f.Glyph($c)[0]){throw 'Output clone'};$checks++
}
foreach($c in 32,45,48,49,50,51,52,53,54,55,56,57){if([BitConverter]::ToString($purchase.Glyph($c))-ne[BitConverter]::ToString($f.Glyph($c))){throw "Purchase glyph$c changed"};$checks++}
$bank[10]=$bank[10]-bxor255;if($f.Glyph(32)[0]-ne0){throw 'Input clone'}
for($i=0;$i-lt256;$i++){
 $refused=$false;try{[void]$f.Glyph($i)}catch{$refused=$true}
 if($refused-eq($expected-contains$i)){throw "Repertoire admission$i"};$checks++
}
$valid=[IO.File]::ReadAllBytes($prefix+'.bytes')
for($i=0;$i-lt$valid.Length;$i++){$bad=[byte[]]$valid.Clone();$bad[$i]=$bad[$i]-bxor1;$refused=$false;try{[void][Sea2.Prototype.JohnInformationAsciiFallback]::new($bad)}catch{$refused=$true};if(!$refused){throw "Corrupt byte$i admitted"};$checks++}
foreach($bad in @([byte[]]@(),[byte[]]$valid[0..160],([byte[]]($valid+0)))){$refused=$false;try{[void][Sea2.Prototype.JohnInformationAsciiFallback]::new($bad)}catch{$refused=$true};if(!$refused){throw 'Wrong bank length admitted'};$checks++}
Write-Output "PASS information ASCII $checks checks/17glyphs/16distinctnonempty/blankspace/input+outputclones/all256codes/all162singlebytecorruptions/lengthrefusal/12purchaseglyphsunchanged; explicit WindowsDefault compatibility NOT originalROM; not complete869F"
