$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
# Same explicitly authorized WindowsDefault compatibility normalization as information ASCII.
# One missing '/' only; existing banks remain untouched. NOT original BIOS ROM.
$font=[Drawing.SystemFonts]::DefaultFont
$format=[Drawing.StringFormat]::GenericTypographic.Clone()
$format.FormatFlags=$format.FormatFlags-bor[Drawing.StringFormatFlags]::MeasureTrailingSpaces
$bitmap=[Drawing.Bitmap]::new(32,32);$g=[Drawing.Graphics]::FromImage($bitmap)
try{
 $g.Clear([Drawing.Color]::White);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
 $g.DrawString('/',$font,[Drawing.Brushes]::Black,[Drawing.PointF]::new(0,0),$format)
 $size=$g.MeasureString('/',$font,32,$format)
 $w=[Math]::Max(1,[int][Math]::Ceiling($size.Width));$h=[Math]::Max(1,[int][Math]::Ceiling($font.GetHeight($g)))
 $glyph=New-Object byte[] 8
 for($y=0;$y-lt8;$y++){for($x=0;$x-lt8;$x++){
  $ink=$false
  for($sy=[int][Math]::Floor($y*$h/8);$sy-lt[Math]::Ceiling(($y+1)*$h/8);$sy++){
   for($sx=[int][Math]::Floor($x*$w/8);$sx-lt[Math]::Ceiling(($x+1)*$w/8);$sx++){if($bitmap.GetPixel($sx,$sy).R-lt128){$ink=$true}}
  }
  if($ink){$glyph[$y]=$glyph[$y]-bor(128-shr$x)}
 }}
 if(($glyph|Where-Object{$_-ne0}).Count-lt2){throw 'Slash glyph empty'}
 [IO.File]::WriteAllBytes('Assets/StreamingAssets/OriginalCity/windows-crew-slash.bytes',$glyph)
 $sha=[Security.Cryptography.SHA256]::Create();try{$hash=([BitConverter]::ToString($sha.ComputeHash($glyph))).Replace('-','').ToLowerInvariant()}finally{$sha.Dispose()}
 Write-Output "PASS crew compatibility slash8bytes SHA=$hash; WindowsDefault not originalROM; existing information/purchase banks untouched"
}finally{$g.Dispose();$bitmap.Dispose();$format.Dispose()}
