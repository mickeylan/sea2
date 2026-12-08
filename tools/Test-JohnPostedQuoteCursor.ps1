$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPostedQuote.cs,Assets/Scripts/JohnPostedQuoteCursor.cs
$q=[Sea2.Prototype.JohnPostedQuote]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-posted-quote-catalog.bytes'))
# Explicit source boundary negative controls: wrap AFTER increment, only when>56.
$a=[Sea2.Prototype.JohnPostedQuoteCursor]::new([Text.Encoding]::ASCII.GetBytes(('1'*24)),24)
if($a.XByte-ne56-or$a.Y-ne16){throw 'Equality56 wrapped early'}
$a=[Sea2.Prototype.JohnPostedQuoteCursor]::new([Text.Encoding]::ASCII.GetBytes(('1'*25)),24)
if($a.XByte-ne32-or$a.Y-ne40-or$a.Cells[24].XByte-ne56){throw 'Draw before wrap strict57'}
$a=[Sea2.Prototype.JohnPostedQuoteCursor]::new([byte[]]@(10,10,49,10,10),24)
if($a.XByte-ne32-or$a.Y-ne40-or$a.Cells[0].Y-ne16){throw 'LF already atleft must no-op'}
$a=[Sea2.Prototype.JohnPostedQuoteCursor]::new([byte[]]@(49,10,49,10),384)
if($a.Y-ne400){throw 'Y400 legal; beyond400 no advance'}
$count=0
foreach($good in @(11,12,14,15,21,24,25,41,44,16)){
 foreach($word in @(0,9,10,36,45,999,32767,32768,65535)){
  foreach($step in @(0,16,24,384,400)){
   $raw=$q.FormatGoodWord($good,[UInt16]$word);$layout=[Sea2.Prototype.JohnPostedQuoteCursor]::new($raw,$step)
   # Independent token-count oracle; compare every actual source cell and final cursor.
   $x=32;$y=16;$j=0;$cells=$layout.Cells
   for($i=0;$i-lt$raw.Length;$i++){
    if($raw[$i]-eq10){if($x-ne32){$x=32;if($y+$step-le400){$y+=$step}};continue}
    $code=[int]$raw[$i];$width=1;if($code-gt128){$code=256*$code+$raw[++$i];$width=2}
    if($cells[$j].XByte-ne$x-or$cells[$j].Y-ne$y-or$cells[$j].Code-ne$code-or$cells[$j].WidthBytes-ne$width){throw "Cell good$good word$word step$step index$j"}
    $j++;$x+=$width;if($x-gt56){$x=32;if($y+$step-le400){$y+=$step}}
   }
   if($j-ne$cells.Length-or$x-ne$layout.XByte-or$y-ne$layout.Y){throw 'Final quote cursor'};$count++
  }
 }
}
Write-Output "PASS quote cursor $count layouts/10goods/9signedwordcases/5inheritedsteps/strictpostdraw>56/LFleftnoop/Y400cap; layoutonly noROMpixels or normalpurchase certification"
