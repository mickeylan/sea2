$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs,Assets/Scripts/JohnTradeEntry.cs,Assets/Scripts/JohnSlot7Event.cs,Assets/Scripts/JohnSlot1Event09.cs,Assets/Scripts/JohnEvent10.cs,Assets/Scripts/JohnEvent11.cs,Assets/Scripts/JohnTradeScreen.cs
$r='Assets/StreamingAssets/OriginalCity/'
$a=[Sea2.Prototype.JohnSlot7Event]::new([IO.File]::ReadAllBytes($r+'john-slot7-event.bytes'));$a.Begin();while(!$a.Finished){$a.CompleteWait()}
$b=[Sea2.Prototype.JohnSlot1Event09]::new([IO.File]::ReadAllBytes($r+'john-slot1-event09.bytes'),$a.State());$b.Begin();while(!$b.Finished){$b.CompleteWait()}
$c=[Sea2.Prototype.JohnEvent10]::new([IO.File]::ReadAllBytes($r+'john-event10.bytes'),$b.State(),24);$c.Begin();while(!$c.Finished){$c.CompleteWait()}
$d=[Sea2.Prototype.JohnEvent11]::new([IO.File]::ReadAllBytes($r+'john-event11.bytes'),$c.State(),24,$false);while(!$d.Finished){$d.CompleteWait()}
$bank=[IO.File]::ReadAllBytes($r+'john-first-trade-event.bytes')
foreach($draw in 0..2){
 $input=$d.State();$t=[Sea2.Prototype.JohnTradeEntry]::new($bank,$input,24,$draw)
 if($t.EligibleShips-ne1-or$t.Duration-ne(2+$draw)){throw 'Real flag10 eligibility/duration'}
 $before=$t.State();$input[0xcd6]=0
 if($t.Cancel(13)-or!$t.Cancel(27)-or$t.Cancel(48)){throw 'Only Esc/0, once'}
 $after=$t.State();for($i=0;$i-lt65536;$i++){if($i-ne0x535-and$after[$i]-ne$before[$i]){throw "Cancel changed DS$i"}}
 if($after[0x535]-ne(26+$draw)-or$after[0xcd6]-ne43-or$after[0x2ea9]-ne16){throw 'Time/business lost'}
}
foreach($case in 0..3){
 $s=$d.State();switch($case){0{$s[0x2ea9]=32}1{$nation=$s[0x5f69]-band7;$s[0x1260+$nation]=49}2{$s[0x125a]=232;$s[0x125b]=3}3{$s[0xcd6]=1}}
 $refused=$false;try{[void][Sea2.Prototype.JohnTradeEntry]::new($bank,$s,24,0)}catch{$refused=$true};if(!$refused){throw "Unsupported case$case admitted"}
}
# Welcome must occupy ordinary8F03 y8, not story y48; no standalone wait.
$screen=[Sea2.Prototype.JohnTradeScreen]::new([IO.File]::ReadAllBytes($r+'john-trade-screen.bytes'),[IO.File]::ReadAllBytes($r+'john-dialogue-ui.bytes'))
$canvas=New-Object byte[] 307200;for($i=0;$i-lt$canvas.Length;$i++){$canvas[$i]=3}
$screen.DrawWelcome0($canvas,[IO.File]::ReadAllBytes($r+'john-trade-welcome.bytes'))
$font=[IO.File]::ReadAllBytes($r+'john-trade-welcome.bytes');$glyphs=@{};for($p=22;$p-lt172;$p+=30){$glyphs[[int]($font[$p]-bor($font[$p+1]-shl8))]=[byte[]]$font[($p+2)..($p+29)]}
for($i=0;$i-lt5;$i++){$code=($font[10+2*$i]-shl8)-bor$font[11+2*$i];$g=$glyphs[[int]$code];for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){$bit=($g[2*$y+[int][Math]::Floor($x/8)]-shr(7-$x%8))-band1;$expected=7;if($bit){$expected=0};if($canvas[(16+$y)*640+256+16*$i+$x]-ne$expected){throw 'Welcome glyph pixels'}}}}
for($y=0;$y-lt480;$y++){for($x=0;$x-lt640;$x++){if(($x-lt240-or$x-ge480-or$y-lt8-or$y-ge136)-and$canvas[$y*640+$x]-ne3){throw 'Welcome touched outside source frame'}}}
Write-Output 'PASS source20 trade: real07/09/10/11 retained; 3durations26..28; 196605 cancel-invariant bytes;4unsupported branches refused;1120 welcome glyph pixels/original frame bounds; no transaction/cursor certification'
