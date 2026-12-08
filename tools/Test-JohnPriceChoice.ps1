$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPriceChoice.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-price-choice.bytes')
$base=New-Object byte[] 307200;for($i=0;$i-lt$base.Length;$i++){$base[$i]=($i*7+[int][Math]::Floor($i/640))-band15}
$checks=0
# mouseX,logicalY,textLeft,textRight,currentLeft,currentY,expectedX,expectedY
$cases=@(@(0,0,32,56,32,16,0,0),@(40,32,32,56,32,16,40,32),@(41,33,32,56,32,16,1,1),@(639,398,32,56,32,16,496,344),@(639,399,32,56,32,16,312,16),@(639,399,32,56,34,16,312,40),@(639,399,0,200,1,399,496,344))
foreach($case in $cases){
 $c=[byte[]]$base.Clone();$expected=[byte[]]$base.Clone();$choice=[Sea2.Prototype.JohnPriceChoice]::new($b)
 $choice.Open($c,$case[0],$case[1],$case[2],$case[3],$case[4],$case[5])
 $xx=$case[6];$yy=$case[7];$aligned=8*[int][Math]::Floor($xx/8)
 if($choice.X-ne$xx-or$choice.LogicalY-ne$yy-or$choice.Selection-ne0){throw 'Source mouse/sentinel placement'}
 for($y=0;$y-lt56;$y++){[Array]::Copy($b,16+1621+144*$y,$expected,(40+$yy+$y)*640+$aligned,144)}
 for($y=$yy+62;$y-lt$yy+82;$y++){for($x=$xx+16;$x-lt$xx+64;$x++){$expected[$y*640+$x]=$expected[$y*640+$x]-bxor7}}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "Original GRAPH0 pixel$i"};$checks++}
 if($choice.Key($c,32)){throw 'Space accepted'}
 foreach($key in @(30,31,56,50)){if(!$choice.Key($c,$key)-or$choice.Selection-ne0){throw 'Up/down moved'}}
 [void]$choice.Key($c,28)
 for($y=$yy+62;$y-lt$yy+82;$y++){for($x=$xx+16;$x-lt$xx+64;$x++){$expected[$y*640+$x]=$expected[$y*640+$x]-bxor7};for($x=$xx+80;$x-lt$xx+128;$x++){$expected[$y*640+$x]=$expected[$y*640+$x]-bxor7}}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "ChoiceXOR pixel$i"};$checks++}
 if(!$choice.Key($c,13)-or$choice.Outcome-ne[Sea2.Prototype.JohnPriceChoice+Result]::HagglingPending){throw 'No must haggling notcancel'}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw "Choice restore$i"};$checks++}
}
foreach($key in @(13,27,48)){$c=[byte[]]$base.Clone();$choice=[Sea2.Prototype.JohnPriceChoice]::new($b);$choice.Open($c,0,0,32,56,32,16);[void]$choice.Key($c,$key);$want=[Sea2.Prototype.JohnPriceChoice+Result]::HagglingPending;if($key-eq13){$want=[Sea2.Prototype.JohnPriceChoice+Result]::PostedPriceYes};if($choice.Outcome-ne$want-or$choice.Key($c,13)){throw 'Yes/Esc/0 result or duplicate completion'}}
Write-Output "PASS REA22 GRAPH0 original8064pixels/7mouse+sentinel placements/$checks fullframe palette comparisons/XOR7two48x20buttons/restore/Yes posted/NoEsc0 haggling/noASCII provider; not normalUI transaction"
