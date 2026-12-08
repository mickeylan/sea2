$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnMarketComment.cs,Assets/Scripts/JohnTradeSpeaker.cs
$ui=[IO.File]::ReadAllBytes($r+'john-dialogue-ui.bytes');$original=[IO.File]::ReadAllBytes($r+'john-market-comment.bytes');$variants=[IO.File]::ReadAllBytes($r+'john-market-variants.bytes')
$view=[Sea2.Prototype.JohnMarketComment]::new($ui,$original);$view.LoadMarketVariants($variants)
$read=[IO.BinaryReader]::new([IO.MemoryStream]::new($variants));[void]$read.ReadBytes(8);$n=$read.ReadUInt16();$raw=@{};for($i=0;$i-lt$n;$i++){$id=$read.ReadUInt16();$raw[[int]$id]=$read.ReadBytes($read.ReadUInt16())};$n=$read.ReadUInt16();$font=@{};for($i=0;$i-lt$n;$i++){$id=$read.ReadUInt16();$font[[int]$id]=$read.ReadBytes(28)};$read.Close()
$c=New-Object byte[] 307200;for($i=0;$i-lt$c.Length;$i++){$c[$i]=($i*5)-band15};$before=[byte[]]$c.Clone();$state=$d.State();$ds=[byte[]]$state.Clone();$count=0
foreach($market in @(0,40,41,60,61,100,255)){
 $expected=24;if($market-le40){$expected=23}elseif($market-le60){$expected=25}
 $view.OpenMarketFromRoster($c,$state,$market)
 if($view.Message-ne$expected-or!$view.Waiting){throw "Source market$market message"}
 # Independent per-bit Chinese glyph oracle; no ASCII or fabricated speaker.
 $text=$raw[$expected]
 for($j=0;$j-lt$text.Length;$j+=2){$g=$font[256*$text[$j]+$text[$j+1]];for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){
  $color=7;if(($g[2*$y+[int][Math]::Floor($x/8)]-band(128-shr($x%8)))-ne0){$color=0}
  if($c[(248+$y)*640+248+8*$j+$x]-ne$color){throw "Market glyph pixel$market/$j/$x/$y"}
 }}}
 if($view.CompleteWait($c,32)){throw 'Space skipped'}
 if(!$view.CompleteWait($c,27)){throw 'Esc must advance'}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$before[$i]){throw "Market restore$i"};$count++}
}
for($i=0;$i-lt65536;$i++){if($state[$i]-ne$ds[$i]){throw "DSwrite$i"}}
Write-Output "PASS source3marketmessages/7thresholdcases/actual07..11DSroster/glyphbits/$count restoredpalettepixels/65536DSunchanged/Escadvances/Spaceignored; noASCII dependency, not normalpurchase certification"
