$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
# Existing explicitly-authorized WindowsDefault compatibility method. NOT BIOS ROM.
$font=[Drawing.SystemFonts]::DefaultFont
$format=[Drawing.StringFormat]::GenericTypographic.Clone();$format.FormatFlags=$format.FormatFlags-bor[Drawing.StringFormatFlags]::MeasureTrailingSpaces
$bytes=[Collections.Generic.List[byte]]::new()
try{foreach($code in @(74,81,75)){
 $bitmap=[Drawing.Bitmap]::new(32,32);$g=[Drawing.Graphics]::FromImage($bitmap)
 try{
  $g.Clear([Drawing.Color]::White);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
  $text=[string][char]$code;$g.DrawString($text,$font,[Drawing.Brushes]::Black,[Drawing.PointF]::new(0,0),$format)
  $size=$g.MeasureString($text,$font,32,$format);$w=[Math]::Max(1,[int][Math]::Ceiling($size.Width));$h=[Math]::Max(1,[int][Math]::Ceiling($font.GetHeight($g)))
  for($y=0;$y-lt8;$y++){$row=0;for($x=0;$x-lt8;$x++){
   $ink=$false;for($sy=[int][Math]::Floor($y*$h/8);$sy-lt[Math]::Ceiling(($y+1)*$h/8);$sy++){for($sx=[int][Math]::Floor($x*$w/8);$sx-lt[Math]::Ceiling(($x+1)*$w/8);$sx++){if($bitmap.GetPixel($sx,$sy).R-lt128){$ink=$true}}}
   if($ink){$row=$row-bor(128-shr$x)}
  };$bytes.Add([byte]$row)}
 }finally{$g.Dispose();$bitmap.Dispose()}
}}finally{$format.Dispose()}
$b=$bytes.ToArray();if($b.Length-ne24){throw 'Three8x8glyphs required'}
$p='Assets/StreamingAssets/OriginalCity/windows-card-ranks.bytes'
if(Test-Path $p){$old=[IO.File]::ReadAllBytes($p);if([BitConverter]::ToString($old)-ne[BitConverter]::ToString($b)){throw 'Preserve differing existing glyphs'}}else{[IO.File]::WriteAllBytes($p,$b)}
$hash=[Security.Cryptography.SHA256]::Create();try{$sha=[BitConverter]::ToString($hash.ComputeHash($b)).Replace('-','').ToLowerInvariant()}finally{$hash.Dispose()}
foreach($offset in @(0,8,16)){if(($b[$offset..($offset+7)]|Where-Object{$_-ne0}).Count-eq0){throw 'Empty rank'}}
Write-Output "PASS three24B WindowsDefault JQK compatibility glyphs SHA=$sha; prior ASCII banks unchanged; NOT original ROM"
