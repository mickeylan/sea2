$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnMarketComment.cs,Assets/Scripts/JohnTradeSpeaker.cs
$u=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes');$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-market-comment.bytes')
$c=New-Object byte[] 307200;for($i=0;$i-lt307200;$i++){$c[$i]=($i*7)-band15};$old=[byte[]]$c.Clone();$expected=[byte[]]$c.Clone()
$reader=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$reader.ReadBytes(8);$raw=$reader.ReadBytes($reader.ReadUInt16());$face=$reader.ReadBytes(5120);$n=$reader.ReadUInt16();$font=@{};for($i=0;$i-lt$n;$i++){$id=$reader.ReadUInt16();$font[[int]$id]=$reader.ReadBytes(28)};$reader.Close()
# Independent frame-region planar oracle.
for($y=232;$y-lt376;$y++){for($x=160;$x-lt472;$x++){
 $tile=-1;$row=0
 if($y-lt240){$tile=0x2ca0;$row=$y-232;if($x-lt168){$tile=0x2c20}elseif($x-ge464){$tile=0x2c40}}
 elseif($y-ge368){$tile=0x2d00;$row=$y-368;if($x-lt168){$tile=0x2c60}elseif($x-ge464){$tile=0x2c80}}
 elseif($x-lt168){$tile=0x2cc0;$row=($y-240)%8}elseif($x-ge464){$tile=0x2ce0;$row=($y-240)%8}
 $col=7;if($tile-ge0){$col=0;for($p=0;$p-lt4;$p++){$col=$col-bor((($u[$tile+4*$row+$p]-shr(7-$x%8))-band1)-shl$p)}};$expected[$y*640+$x]=$col
}}
for($y=0;$y-lt80;$y++){for($x=0;$x-lt64;$x++){$expected[(248+$y)*640+176+$x]=$face[64*$y+$x]}}
for($j=0;$j-lt7;$j++){$g=$font[256*$raw[2*$j]+$raw[2*$j+1]];for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){$col=7;if(($g[2*$y+[int][Math]::Floor($x/8)]-band(128-shr($x%8)))-ne0){$col=0};$expected[(248+$y)*640+248+16*$j+$x]=$col}}}
$view=[Sea2.Prototype.JohnMarketComment]::new($u,$bank);$view.OpenCurrentComment19($c,52,69)
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$expected[$i]){throw "Market19 frame/KAO31/text pixel$i"}}
if(!$view.Waiting-or$view.CompleteWait($c,32)){throw 'Space ignored wait'}
if(!$view.CompleteWait($c,27)-or$view.Waiting-or$view.CompleteWait($c,13)){throw 'Esc advances147AB exactlyonce'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$old[$i]){throw "Comment restore$i"}}
foreach($case in @(@(40,69),@(61,69),@(52,68))){$refused=$false;try{$view.OpenCurrentComment19($c,$case[0],$case[1])}catch{$refused=$true};if(!$refused){throw 'Uncovered branch accepted'}}
foreach($key in @(13,48)){$view.OpenCurrentComment19($c,52,69);if(!$view.CompleteWait($c,$key)){throw 'Enter0 wait'}}
$state=New-Object byte[] 65536;for($j=0;$j-lt30;$j++){$state[0x2e1b+$j]=255}
$refused=$false;try{$view.OpenFromRoster($c,$state,52)}catch{$refused=$true};if(!$refused-or$view.Waiting){throw 'Empty actualroster fabricated69'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$old[$i]){throw 'Emptyroster partially painted'}}
Write-Output 'PASS source current market52 MESSAGE19/KAO31 physical160,232 frame312x144/portrait176,248/text248,248/614400fullpalette/waitEnterEsc0once/Spaceignored/3uncoveredrefuse; noASCII required/noRNG/no normalUI certification'
