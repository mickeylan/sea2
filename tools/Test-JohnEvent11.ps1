$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSlot7Event.cs,Assets/Scripts/JohnSlot1Event09.cs,Assets/Scripts/JohnEvent10.cs,Assets/Scripts/JohnEvent11.cs
$r='Assets/StreamingAssets/OriginalCity/'
$a=[Sea2.Prototype.JohnSlot7Event]::new([IO.File]::ReadAllBytes($r+'john-slot7-event.bytes'));$a.Begin();while(!$a.Finished){$a.CompleteWait()}
$b=[Sea2.Prototype.JohnSlot1Event09]::new([IO.File]::ReadAllBytes($r+'john-slot1-event09.bytes'),$a.State());$b.Begin();while(!$b.Finished){$b.CompleteWait()}
$c=[Sea2.Prototype.JohnEvent10]::new([IO.File]::ReadAllBytes($r+'john-event10.bytes'),$b.State(),24);$c.Begin();while(!$c.Finished){$c.CompleteWait()}
$before=$c.State();$bank=[IO.File]::ReadAllBytes($r+'john-event11.bytes')
$p=[Sea2.Prototype.JohnEvent11]::new($bank,$before,24,$true)
foreach($id in 19..21){if($p.Message-ne$id){throw 'Three prompt sequence'};$p.CompleteWait()}
$ps=$p.State();for($i=0;$i-lt65536;$i++){if($ps[$i]-ne$before[$i]){throw 'Prompt changed state'}}
foreach($time in @(12,24,59)){
 $e=[Sea2.Prototype.JohnEvent11]::new($bank,$before,$time,$false)
 foreach($id in 128..131){if($e.Message-ne$id-or$e.State()[0x2ea9]-ne32){throw 'Four C7 conversion timing'};$e.CompleteWait()}
 $s=$e.State();if(!$e.Finished-or$s[0xcd6]-ne43-or$s[0x12e4]-ne1-or$s[0x52ef]-ne0-or$s[0x6aa3]-ne255-or$s[0x2e9e]-ne6){throw 'FA exact effects'}
 $hex='9bbfa9699e52993782a2938100000005520a1e005000'
 for($i=0;$i-lt22;$i++){if($s[0x5892+$i]-ne[Convert]::ToByte($hex.Substring($i*2,2),16)){throw "Ship name22B byte$i"}}
 $allowed=@(0x538,0x539,0x53a,0x53b,0x2ea9,0x52ef,0x12e4,0x6aa3,0x2e9e,0xcd6)+(0x5892..0x589e)
 for($i=0;$i-lt65536;$i++){if($i-notin$allowed-and$s[$i]-ne$before[$i]){throw "Unexpected FA write $i"}}
}
foreach($time in @(11,60)){$blocked=$false;try{$e=[Sea2.Prototype.JohnEvent11]::new($bank,$before,$time,$false)}catch{$blocked=$true};if(!$blocked){throw 'Closed hours allowed'}}
Write-Output 'PASS event11 threeprompts no writes;fourC7/FAship20to10/exact22Bname/captainJohn/fleet6/flag2B;time12,24,59allowed11,60blocked;65536writebounds;NOT actual city entry proof'
