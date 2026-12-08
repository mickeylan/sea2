$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSlot7Event.cs,Assets/Scripts/JohnSlot1Event09.cs,Assets/Scripts/JohnEvent10.cs
$r='Assets/StreamingAssets/OriginalCity/'
$a=[Sea2.Prototype.JohnSlot7Event]::new([IO.File]::ReadAllBytes($r+'john-slot7-event.bytes'));$a.Begin();while(!$a.Finished){$a.CompleteWait()}
$b=[Sea2.Prototype.JohnSlot1Event09]::new([IO.File]::ReadAllBytes($r+'john-slot1-event09.bytes'),$a.State());$b.Begin();while(!$b.Finished){$b.CompleteWait()}
$before=$b.State();$bank=[IO.File]::ReadAllBytes($r+'john-event10.bytes')
$slots=@(1,2,2,2,1,2,2,1,2,2,2,1,1,1,1,1,1);$faces=@(19,0,31,31,19,31,31,19,31,31,31,19,19,19,19,19,19)
foreach($t in @(0,24,66)){
 $e=[Sea2.Prototype.JohnEvent10]::new($bank,$before,$t);$e.Begin()
 for($i=1;$i-le17;$i++){
  if($e.Message-ne$i-or$e.Slot-ne$slots[$i-1]-or$e.Portrait-ne$faces[$i-1]){throw 'Source message/window/portrait sequence'}
  $s=$e.State();if($s[0xcd6]-ne33-or$s[0xd5c]-ne0-or$s[0xce0]-ne$t){throw 'Premature flag or missing entrance reset'}
  $e.CompleteWait()
 }
 $s=$e.State();if(!$e.Finished-or$e.WaitCount-ne17-or$s[0xcd6]-ne35-or$s[0x2e57]-ne52-or[BitConverter]::ToUInt16($s,0xcde)-ne0x2e57){throw 'Final source writes'}
 $allow=@(0xd5c,0xd5d,0xce0,0xce1,0xcde,0xcdf,0xcd6,0x2e57)
 for($i=0;$i-lt65536;$i++){if($i-notin$allow-and$s[$i]-ne$before[$i]){throw "Unexpected write $i"}}
}
$blocked=$false;try{$e=[Sea2.Prototype.JohnEvent10]::new($bank,$before,67)}catch{$blocked=$true};if(!$blocked){throw 'Unsupported late-time branch forced'}
Write-Output 'PASS event10 17sourcewindows/portraits/waits;time0,24,66/67refused;D5Cclear/V1currenttime/flag23/V0=2E57/byte34;65536writebounds/ship20+money1000 preserved'
