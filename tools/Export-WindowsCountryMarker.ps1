param([ValidateSet(37,42)][int]$Code=42)
$ErrorActionPreference='Stop'
$text=[string][char]$Code
Add-Type -AssemblyName System.Drawing
# User-authorized default Windows font only; not original BIOS/ROM.
$font=[Drawing.SystemFonts]::DefaultFont
$format=[Drawing.StringFormat]::GenericTypographic.Clone()
$format.FormatFlags=$format.FormatFlags-bor[Drawing.StringFormatFlags]::MeasureTrailingSpaces
$bitmap=[Drawing.Bitmap]::new(32,32);$g=[Drawing.Graphics]::FromImage($bitmap)
$rows=[byte[]]::new(8)
try{
 $g.Clear([Drawing.Color]::White);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
 $g.DrawString($text,$font,[Drawing.Brushes]::Black,[Drawing.PointF]::new(0,0),$format)
 $size=$g.MeasureString($text,$font,32,$format);$w=[Math]::Max(1,[int][Math]::Ceiling($size.Width));$h=[Math]::Max(1,[int][Math]::Ceiling($font.GetHeight($g)))
 for($y=0;$y-lt8;$y++){for($x=0;$x-lt8;$x++){
  $ink=$false
  for($sy=[int][Math]::Floor($y*$h/8);$sy-lt[Math]::Ceiling(($y+1)*$h/8);$sy++){for($sx=[int][Math]::Floor($x*$w/8);$sx-lt[Math]::Ceiling(($x+1)*$w/8);$sx++){if($bitmap.GetPixel($sx,$sy).R-lt128){$ink=$true}}}
  if($ink){$rows[$y]=$rows[$y]-bor(128-shr$x)}
 }}
}finally{$g.Dispose();$bitmap.Dispose();$format.Dispose()}
$nonzero=@($rows|Where-Object {$_-ne0}).Count
if($nonzero-eq0){throw 'Default font glyph must contain ink'}
$prefix=if($Code-eq42){'Assets/StreamingAssets/OriginalCity/windows-country-marker'}else{'Assets/StreamingAssets/OriginalCity/windows-port-percent'}
[IO.File]::WriteAllBytes($prefix+'.bytes',$rows)
$hash=[Security.Cryptography.SHA256]::Create();try{$sha=([BitConverter]::ToString($hash.ComputeHash($rows))).Replace('-','').ToLowerInvariant()}finally{$hash.Dispose()}
$meta=[ordered]@{kind='user-authorized-windows-default-compatibility';originalRom=$false;code=$Code;fontFamily=$font.FontFamily.Name;fontSize=$font.Size;raster='covered-ink normalize8x8; double rows for8x16';sha256=$sha;bytes=8;nonzeroRows=$nonzero}
[IO.File]::WriteAllText($prefix+'.json',($meta|ConvertTo-Json -Depth 3),[Text.UTF8Encoding]::new($false))
Write-Output "PASS authorized WindowsDefault ASCII$Code/8rows/$nonzero inkrows/SHA=$sha; no original-ROM claim or prior-bank changes"
