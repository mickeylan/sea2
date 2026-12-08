$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
# Explicit Windows-default compatibility font, NOT original BIOS ROM.
# A separate bank leaves the authenticated purchase/money bank unchanged.
$oldPath='Assets/StreamingAssets/OriginalCity/windows-ascii-fallback.bytes'
$old=[IO.File]::ReadAllBytes($oldPath)
function Digest([byte[]]$b){$h=[Security.Cryptography.SHA256]::Create();try{return ([BitConverter]::ToString($h.ComputeHash($b))).Replace('-','').ToLowerInvariant()}finally{$h.Dispose()}}
if((Digest $old)-ne'4b35ce63cfbc1fff42abdce7d31424ddd123097ad202c7210914e7b55ea31077'){throw 'Purchase bank identity'}
$font=[Drawing.SystemFonts]::DefaultFont
$format=[Drawing.StringFormat]::GenericTypographic.Clone();$format.FormatFlags=$format.FormatFlags-bor[Drawing.StringFormatFlags]::MeasureTrailingSpaces
$codes=@(32,45,46,48,49,50,51,52,53,54,55,56,57,58,65,77,80)
$bytes=[Collections.Generic.List[byte]]::new();$bytes.AddRange([Text.Encoding]::ASCII.GetBytes('S2WININF'));$bytes.Add([byte]$codes.Length)
try{
 foreach($code in $codes){
  $bitmap=[Drawing.Bitmap]::new(32,32);$g=[Drawing.Graphics]::FromImage($bitmap)
  try{
   $g.Clear([Drawing.Color]::White);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
   $text=[string][char]$code;$g.DrawString($text,$font,[Drawing.Brushes]::Black,[Drawing.PointF]::new(0,0),$format)
   $size=$g.MeasureString($text,$font,32,$format);$w=[Math]::Max(1,[int][Math]::Ceiling($size.Width));$h=[Math]::Max(1,[int][Math]::Ceiling($font.GetHeight($g)))
   $bytes.Add([byte]$code)
   for($y=0;$y-lt8;$y++){$row=0;for($x=0;$x-lt8;$x++){
    $ink=$false;for($sy=[int][Math]::Floor($y*$h/8);$sy-lt[Math]::Ceiling(($y+1)*$h/8);$sy++){for($sx=[int][Math]::Floor($x*$w/8);$sx-lt[Math]::Ceiling(($x+1)*$w/8);$sx++){if($bitmap.GetPixel($sx,$sy).R-lt128){$ink=$true}}}
    if($ink){$row=$row-bor(128-shr$x)}
   };$bytes.Add([byte]$row)}
  }finally{$g.Dispose();$bitmap.Dispose()}
 }
}finally{$format.Dispose()}
$bank=$bytes.ToArray();if($bank.Length-ne162){throw 'Expected17glyphs/162bytes'}
# Every previously used glyph must remain exactly identical, not merely similar.
for($i=0;$i-lt12;$i++){$code=$old[9+9*$i];$j=[Array]::IndexOf($codes,[int]$code);for($y=0;$y-lt8;$y++){if($old[10+9*$i+$y]-ne$bank[10+9*$j+$y]){throw "Existing glyph changed: $code"}}}
$prefix='Assets/StreamingAssets/OriginalCity/windows-information-ascii'
[IO.File]::WriteAllBytes($prefix+'.bytes',$bank)
$sha=Digest $bank
$meta=[ordered]@{kind='user-authorized-windows-default-compatibility-fallback';originalRom=$false;scope='869F numeric clock/date/information; not full entry certification';fontFamily=$font.FontFamily.Name;fontSize=$font.Size;fontUnit=$font.Unit.ToString();raster='System.Drawing SingleBitPerPixelGridFit; covered-ink normalize8x8; rows doubled8x16';sha256=$sha;codes=$codes;purchaseBankUnchangedSha256=(Digest ([IO.File]::ReadAllBytes($oldPath)))}
[IO.File]::WriteAllText($prefix+'.json',($meta|ConvertTo-Json -Depth 3),[Text.UTF8Encoding]::new($false))
if($meta.purchaseBankUnchangedSha256-ne(Digest $old)){throw 'Purchase bank modified'}
Write-Output "PASS information compatibility ASCII17glyphs162bytes SHA=$sha; all12existing glyphs byte-identical; purchase bank unchanged; NOT original ROM"
