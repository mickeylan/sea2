$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
# Explicit user-authorized compatibility fallback, NOT original F000 ROM bytes.
$font=[Drawing.SystemFonts]::DefaultFont
$format=[Drawing.StringFormat]::GenericTypographic.Clone();$format.FormatFlags=$format.FormatFlags-bor[Drawing.StringFormatFlags]::MeasureTrailingSpaces
$codes=@(32,45,48,49,50,51,52,53,54,55,56,57)
$bytes=[Collections.Generic.List[byte]]::new();$bytes.AddRange([Text.Encoding]::ASCII.GetBytes('S2WINASC'));$bytes.Add(12)
foreach($code in $codes){
 $bitmap=[Drawing.Bitmap]::new(32,32);$g=[Drawing.Graphics]::FromImage($bitmap);$g.Clear([Drawing.Color]::White);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
 $text=[string][char]$code;$g.DrawString($text,$font,[Drawing.Brushes]::Black,[Drawing.PointF]::new(0,0),$format)
 $size=$g.MeasureString($text,$font,32,$format);$w=[Math]::Max(1,[int][Math]::Ceiling($size.Width));$h=[Math]::Max(1,[int][Math]::Ceiling($font.GetHeight($g)))
 $bytes.Add([byte]$code)
 for($y=0;$y-lt8;$y++){$row=0;for($x=0;$x-lt8;$x++){
  # Preserve any covered ink in each normalized8x8 cell. Existing original ASCII
  # consumers double these rows to8x16; no original-ROM equivalence is claimed.
  $ink=$false;for($sy=[int][Math]::Floor($y*$h/8);$sy-lt[Math]::Ceiling(($y+1)*$h/8);$sy++){for($sx=[int][Math]::Floor($x*$w/8);$sx-lt[Math]::Ceiling(($x+1)*$w/8);$sx++){if($bitmap.GetPixel($sx,$sy).R-lt128){$ink=$true}}}
  if($ink){$row=$row-bor(128-shr$x)}
 };$bytes.Add([byte]$row)}
 $g.Dispose();$bitmap.Dispose()
}
$bank=$bytes.ToArray();if($bank.Length-ne117){throw 'Expected12glyphs/117bytebank'}
$hash=[Security.Cryptography.SHA256]::Create();$sha=([BitConverter]::ToString($hash.ComputeHash($bank))).Replace('-','').ToLowerInvariant();$hash.Dispose()
[IO.File]::WriteAllBytes('Assets/StreamingAssets/OriginalCity/windows-ascii-fallback.bytes',$bank)
$meta=[ordered]@{kind='user-authorized-windows-default-compatibility-fallback';originalRom=$false;fontFamily=$font.FontFamily.Name;fontSize=$font.Size;fontUnit=$font.Unit.ToString();raster='System.Drawing SingleBitPerPixelGridFit; covered-ink normalize8x8; consumers double rows8x16';sha256=$sha;codes=$codes}
[IO.File]::WriteAllText('Assets/StreamingAssets/OriginalCity/windows-ascii-fallback.json',($meta|ConvertTo-Json -Depth 3),[Text.UTF8Encoding]::new($false))
$format.Dispose()
Write-Output "PASS WindowsDefault fallback font=$($font.Name)/$($font.Size) 12glyphs117bytes SHA=$sha; NOT originalROM"
