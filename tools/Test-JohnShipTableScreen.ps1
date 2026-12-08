$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnShipTableFrame.cs,Assets/Scripts/JohnShipTableScreen.cs
$u=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes');$frame=[Sea2.Prototype.JohnShipTableFrame]::new($u)
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-shiptable-text.bytes');$screen=[Sea2.Prototype.JohnShipTableScreen]::new($u,$bank)
$s=$d.State();$s[0xcae]=0;$entry=[Sea2.Prototype.JohnTradeEntry]::new([IO.File]::ReadAllBytes($r+'john-first-trade-event.bytes'),$s,24,0);$s=$entry.State();$dsBefore=[byte[]]$s.Clone()
$base=New-Object byte[] 307200;for($i=0;$i-lt307200;$i++){$base[$i]=($i*7)-band15};$c=[byte[]]$base.Clone();$expected=[byte[]]$base.Clone()
$failed=$false;try{$screen.Open($c,$s,$null)}catch{$failed=$_.Exception.Message.Contains('ROM ASCII')};if(!$failed){throw 'MissingROM accepted'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw 'MissingROM VRAM write'}}
$synthetic=[Func[int,byte[]]]{param($ch) $g=New-Object byte[] 8;if($ch-ne32){for($j=0;$j-lt8;$j++){$g[$j]=($ch+31*$j)-band255}};return $g}
$reader=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$reader.ReadBytes(8);$a=$reader.ReadUInt16();$b=$reader.ReadUInt16();$title=$reader.ReadBytes($a);$name=$reader.ReadBytes($b);$n=$reader.ReadUInt16();$font=@{};for($i=0;$i-lt$n;$i++){$id=$reader.ReadUInt16();$font[[int]$id]=$reader.ReadBytes(28)};$reader.Close()
$frame.Open($expected)
function RawTable($raw,$xx,$yy){$i=0;while($i-lt$raw.Length){$a=$raw[$i];$i++;if($a-lt128){$w=8;$h=16;$g=$synthetic.Invoke($a)}else{$w=16;$h=14;$g=$font[256*$a+$raw[$i]];$i++};for($y=0;$y-lt$h;$y++){for($x=0;$x-lt$w;$x++){$at=[int][Math]::Floor($y/2);if($w-eq16){$at=2*$y+[int][Math]::Floor($x/8)};$col=7;if(($g[$at]-band(128-shr($x%8)))-ne0){$col=0};$expected[($yy+$y)*640+$xx+$x]=$col}};$xx+=$w}}
RawTable $title 448 156
$row=[Collections.Generic.List[byte]]::new();$row.AddRange([Text.Encoding]::ASCII.GetBytes('   '));$row.AddRange([byte[]]$name);$row.AddRange([Text.Encoding]::ASCII.GetBytes('    80   '));if($row.Count-ne24){throw 'Source%15s %5d then3space bytecount'}
RawTable $row.ToArray() 424 184
for($y=184;$y-lt200;$y++){for($x=424;$x-lt616;$x++){$expected[$y*640+$x]=$expected[$y*640+$x]-bxor7}}
$screen.Open($c,$s,$synthetic);for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "TABLE text pixel$i"}}
$out=-1;foreach($key in @(28,29,30,31,32)){if($screen.Choose($c,$key,[ref]$out)){throw 'Navigation/Space completed onecandidate TABLE'}}
if(!$screen.Choose($c,27,[ref]$out)-or$out-ne-1){throw 'Esc must untransacted exit'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw "Esc restore$i"}}
foreach($key in @(13,48)){$screen.Open($c,$s,$synthetic);$out=-1;if(!$screen.Choose($c,$key,[ref]$out)){throw 'Confirm/0 handling'};$want=-1;if($key-eq13){$want=0};if($out-ne$want){throw 'Candidate538 mapping'};for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw "Choose restore$i"}}}
for($i=0;$i-lt65536;$i++){if($s[$i]-ne$dsBefore[$i]){throw "TABLE DSwrite$i"}}
Write-Output 'PASS source type4 titleMENU2F/item4/MES84shipname/free80/%15s%5d3space/192x16XOR7/Enter538/Esc0restore/5navigationstay/1536000palette+65536DS comparisons; SYNTHETIC ASCII ONLY/no normalUI or transaction'
