$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnQuantityInput.cs,Assets/Scripts/JohnQuantityScreen.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-quantity-screen.bytes');$screen=[Sea2.Prototype.JohnQuantityScreen]::new($b)
$keys='789*?456/>123-,0=+'+([char]13);$hits=0
for($j=0;$j-lt19;$j++){$x=512+24*($j%5);$y=336+24*[int][Math]::Floor($j/5)
 foreach($dx in @(0,23)){foreach($dy in @(0,23)){if([Sea2.Prototype.JohnQuantityScreen]::Hit(($x+$dx),($y+$dy))-ne[int]$keys[$j]){throw "Hit$j/$dx/$dy"};$hits++}}
}
foreach($p in @(@(511,384),@(632,336),@(608,408),@(512,432))){if([Sea2.Prototype.JohnQuantityScreen]::Hit($p[0],$p[1])-ne-1){throw 'Outside hit'}}
$c=New-Object byte[] 307200;for($i=0;$i-lt$c.Length;$i++){$c[$i]=9};$q=[Sea2.Prototype.JohnQuantityInput]::new(27)
$failed=$false;try{$screen.Draw($c,$q,$null)}catch{$failed=$_.Exception.Message.Contains('ROM ASCII')};if(!$failed){throw 'MissingROM admitted'}
for($i=0;$i-lt$c.Length;$i++){if($c[$i]-ne9){throw 'MissingROM modified canvas'}}
$synthetic=[Func[int,byte[]]]{param($ch) $g=New-Object byte[] 8;if($ch-ne32){for($j=0;$j-lt8;$j++){$g[$j]=($ch+31*$j)-band255}};return $g}
$comparisons=307200
foreach($value in @(0,1,27,28,-1)){
 $q=[Sea2.Prototype.JohnQuantityInput]::new(27);foreach($ch in ([Math]::Abs($value)).ToString().ToCharArray()){[void]$q.Key([int]$ch)};if($value-lt0){[void]$q.Key(44)}
 $expected=New-Object byte[] 307200;for($i=0;$i-lt$expected.Length;$i++){$expected[$i]=9;$c[$i]=9}
 for($y=0;$y-lt152;$y++){[Array]::Copy($b,8+136*$y,$expected,(288+$y)*640+504,136)}
 $last=525;if($value-ge0){$end=525+[int][Math]::Truncate($value*100/27);$last=$end;if($end-gt625){$last=625}}
 for($y=296;$y-le304;$y++){for($x=525;$x-le625;$x++){$color=0;if($x-le$last){$color=2};$expected[$y*640+$x]=$color}}
 $text=$value.ToString().PadLeft(9)
 for($j=0;$j-lt9;$j++){$g=$synthetic.Invoke([int]$text[$j]);for($y=0;$y-lt16;$y++){for($x=0;$x-lt8;$x++){$color=7;if(($g[[int][Math]::Floor($y/2)]-band(128-shr$x))-ne0){$color=0};$expected[(312+$y)*640+552+8*$j+$x]=$color}}}
 $screen.Draw($c,$q,$synthetic)
 for($i=0;$i-lt$c.Length;$i++){if($c[$i]-ne$expected[$i]){throw "Quantity source/synthetic pixel$value/$i"};$comparisons++}
}
Write-Output "PASS GRAPH1/default quantity screen $comparisons fullframe palette comparisons/$hits hitrect corners/four outside bounds/5signed+range slider cases/ROM fail-before-draw; SYNTHETIC ASCII ONLY/no normalUI certification"
