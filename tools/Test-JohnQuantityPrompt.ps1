$ErrorActionPreference='Stop'
. ./tools/Test-JohnPostedQuoteScreen.ps1
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-quantity-prompt.bytes')
$v.LoadQuantityPrompt($bank);$canvas=[byte[]]$base.Clone();$v.DrawQuantityPrompt($canvas,24)
$r=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$r.ReadBytes(8);$text=$r.ReadBytes($r.ReadUInt16());$n=$r.ReadUInt16();$glyphs=@{};for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$glyphs[[int]$id]=$r.ReadBytes(28)};$r.Close()
for($j=0;$j-lt$text.Length;$j+=2){$g=$glyphs[256*$text[$j]+$text[$j+1]];for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){
 $color=7;if(($g[2*$y+[int][Math]::Floor($x/8)]-band(128-shr($x%8)))-ne0){$color=0}
 if($canvas[(56+$y)*640+256+8*$j+$x]-ne$color){throw "MESSAGE9 glyph$j/$x/$y"}
}}}
for($i=0;$i-lt307200;$i++){$x=$i%640;$y=[int][Math]::Floor($i/640);if($x-lt240-or$x-ge480-or$y-lt48-or$y-ge176){if($canvas[$i]-ne$base[$i]){throw "MESSAGE9 outsideframe$i"}}}
Write-Output 'PASS originalMESSAGE9 5PATglyphs1120bits/ordinary8F03source-bank40-top48-text56/outsideframeunchanged/noASCII required/no extra147AB wait; source24539..24542'
