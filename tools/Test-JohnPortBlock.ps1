$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs,Assets/Scripts/JohnPortBlock.cs,Assets/Scripts/JohnFirstStoryWindow.cs,Assets/Scripts/JohnSlot7Window.cs
$r='Assets/StreamingAssets/OriginalCity/'
$bank=[IO.File]::ReadAllBytes($r+'john-port-block.bytes');$pub=[IO.File]::ReadAllBytes($r+'john-first-trade-event.bytes')
$seed=[Sea2.Prototype.JohnFirstTradeEvent]::new($pub);$s=$seed.State();$s[0xcd6]=43;$s[0x2ea9]=16
foreach($flag in @(43,59)){$s[0xcd6]=$flag;$inputState=[byte[]]$s.Clone()
foreach($time in @(0,24,59,60,253)){foreach($draw in 0..2){
 $p=[Sea2.Prototype.JohnPortBlock]::new($bank,$pub,$s,$time,$draw)
 $before=$p.State();if($before[0xcd6]-ne$flag){throw 'Source ignores bit4; flag must be preserved'};if($p.Message-ne136-or$p.Slot-ne0-or$p.Duration-ne(2+$draw)){throw 'First port page/duration'}
 $raw=[BitConverter]::ToString($p.Raw()).Replace('-','').ToLowerInvariant();if($raw-ne'246e945593ec8131a1889549a07793859df393de95c59dbf96d08134'){throw 'Page88 raw'}
 $p.CompleteWait();if($p.Message-ne137-or$p.Slot-ne2-or$p.Finished){throw 'Second port page'}
 $mid=$p.State();for($i=0;$i-lt65536;$i++){if($mid[$i]-ne$before[$i]){throw 'First wait wrote DS'}}
 $p.CompleteWait();$after=$p.State();if(!$p.Finished-or$p.Message-ne-1-or$after[0x535]-ne(($time+$draw+2)-band255)){throw 'Final time/return'}
 for($i=0;$i-lt65536;$i++){if($i-ne0x535-and$after[$i]-ne$before[$i]){throw 'Port changed business'}}
 $refused=$false;try{$p.CompleteWait()}catch{$refused=$true};if(!$refused){throw 'Third wait accepted'}
}}
for($i=0;$i-lt65536;$i++){if($s[$i]-ne$inputState[$i]){throw 'Caller input mutated'}}
}
foreach($flag in @(1,35,47,171,187)){$s[0xcd6]=$flag;$refused=$false;try{[void][Sea2.Prototype.JohnPortBlock]::new($bank,$pub,$s,24,0)}catch{$refused=$true};if(!$refused){throw 'Unrecovered flag admitted'}}
$s[0xcd6]=43;$p=[Sea2.Prototype.JohnPortBlock]::new($bank,$pub,$s,24,0)
$w=[Sea2.Prototype.JohnSlot7Window]::new([IO.File]::ReadAllBytes($r+'john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes($r+'john-slot7-ui.bytes'));$w.LoadPortBlock($bank)
$given=-join([char[]]@(0x7ea6,0x7ff0));$surname=-join([char[]]@(0x6cd5,0x96f7,0x5c14))
$c=New-Object byte[] 307200;$w.DrawPicture($c);$w.Print($c,0,0,$p.Raw(),$given,$surname);$p.CompleteWait();$w.Print($c,2,0,$p.Raw(),$given,$surname)
$before=[byte[]]$c.Clone();$w.Finish($c)
# Slot0 is clear-only; slot2 saves/restores its entire312x144, not shadow.
for($y=216;$y-lt360;$y++){for($x=160;$x-lt472;$x++){if($c[640*$y+$x]-ne0){throw 'Slot2 restore failed'}}}
for($y=56;$y-lt168;$y++){for($x=256;$x-lt464;$x++){if($c[640*$y+$x]-ne7){throw 'Slot0 clear failed'}}}
Write-Output 'PASS port source2B-3B 30time/draw cases incl no hours gate+byte wrap;full65536DS-perACK/bit4preserved/callerimmutable;exact88raw/2pages/no thirdwait;5unsupported flags inclAB-BB refused;44928slot2restore+23296slot0clear pixels;not native departure or naturalPlayer'
