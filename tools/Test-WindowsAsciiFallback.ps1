$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnWindowsAsciiFallback.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/windows-ascii-fallback.bytes')
$meta=Get-Content Assets/StreamingAssets/OriginalCity/windows-ascii-fallback.json -Raw|ConvertFrom-Json
if($meta.originalRom-ne$false-or$meta.kind-ne'user-authorized-windows-default-compatibility-fallback'){throw 'Fallback provenance must be explicit'}
$f=[Sea2.Prototype.JohnWindowsAsciiFallback]::new($bank);$seen=@{}
foreach($c in 45,48,49,50,51,52,53,54,55,56,57){$g=$f.Glyph($c);if($g.Length-ne8-or($g|Measure-Object -Sum).Sum-eq0){throw "Missing glyph$c"};$id=[BitConverter]::ToString($g);if($seen.ContainsKey($id)){throw "Duplicate glyph$c"};$seen[$id]=$true}
if(($f.Glyph(32)|Measure-Object -Sum).Sum-ne0){throw 'Space must be blank'}
$g=$f.Glyph(48);$g[0]=$g[0]-bxor255;if($g[0]-eq$f.Glyph(48)[0]){throw 'Glyph must clone'}
$bad=[byte[]]$bank.Clone();$bad[20]=$bad[20]-bxor1;$refused=$false;try{[void][Sea2.Prototype.JohnWindowsAsciiFallback]::new($bad)}catch{$refused=$true};if(!$refused){throw 'Corrupt fallback accepted'}
$refused=$false;try{[void]$f.Glyph(65)}catch{$refused=$true};if(!$refused){throw 'Uncovered letter accepted'}
Write-Output 'PASS WindowsDefault12glyphs/11distinctnonempty/blankspace/clone/corruptbank+uncoveredcharrefused/explicitNOTROMprovenance; actualWindowsdefault raster not synthetic fixture'
