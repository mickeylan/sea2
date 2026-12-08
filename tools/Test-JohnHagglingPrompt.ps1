$ErrorActionPreference='Stop'
. ./tools/Test-JohnPostedQuoteScreen.ps1
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-haggling-prompt.bytes')
$v.LoadHagglingPrompt($bank);$canvas=[byte[]]$base.Clone();$v.DrawHagglingPrompt($canvas,24)
$r=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$r.ReadBytes(8);$text=$r.ReadBytes($r.ReadUInt16());$n=$r.ReadUInt16();$glyphs=@{};for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$glyphs[[int]$id]=$r.ReadBytes(28)};$r.Close()
if($text.Length-ne18-or$n-ne9){throw 'MESSAGE6 count'}
for($j=0;$j-lt$text.Length;$j+=2){$g=$glyphs[256*$text[$j]+$text[$j+1]];for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){
 $color=7;if(($g[2*$y+[int][Math]::Floor($x/8)]-band(128-shr($x%8)))-ne0){$color=0}
 if($canvas[(56+$y)*640+256+8*$j+$x]-ne$color){throw "MESSAGE6 glyph$j/$x/$y"}
}}}
for($i=0;$i-lt307200;$i++){$x=$i%640;$y=[int][Math]::Floor($i/640);if($x-lt240-or$x-ge480-or$y-lt48-or$y-ge176){if($canvas[$i]-ne$base[$i]){throw "MESSAGE6 outsideframe$i"}}}
$bad=[byte[]]$bank.Clone();$bad[30]=$bad[30]-bxor1;$rejected=$false
try{$v.LoadHagglingPrompt($bad)}catch{$rejected=$true};if(!$rejected){throw 'Corrupt MESSAGE6 accepted'}
[Array]::Clear($bank,0,$bank.Length);$clone=[byte[]]$base.Clone();$v.DrawHagglingPrompt($clone,24)
for($i=0;$i-lt307200;$i++){if($clone[$i]-ne$canvas[$i]){throw "MESSAGE6 clone$i"}}
Write-Output 'PASS MESSAGE6 9PATglyphs2016bits/full307200clone/corruptbankrefusal/source-bank40-top48-text56/outsideframeunchanged/noASCII required; prompt ONLY not haggling economics'
