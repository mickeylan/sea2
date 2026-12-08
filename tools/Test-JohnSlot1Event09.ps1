$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSlot7Event.cs,Assets/Scripts/JohnSlot1Event09.cs
$old=New-Object Sea2.Prototype.JohnSlot7Event -ArgumentList (,[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-slot7-event.bytes'));$old.Begin();while(!$old.Finished){$old.CompleteWait()}
$before=$old.State();$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-slot1-event09.bytes');$e=[Sea2.Prototype.JohnSlot1Event09]::new($bank,$before)
$slots=@(1,1,2,2,1,1,1,1,1,1,2,1,1,2,1,1,2,1,2,1,1,1,2);$faces=@(97,98,0,0,98,97,97,31,97,97,0,97,97,0,31,31,0,98,0,98,31,98,0)
$e.Begin();for($i=0;$i -lt 23;$i++){if($e.Message-ne(0x40+$i)-or $e.Slot-ne$slots[$i]-or $e.Portrait-ne$faces[$i]){throw "sequence $i"};if($i-eq14-and($e.Money-ne1000-or!$e.MoneySourceRefreshPending)){throw 'E6/source refresh timing'};if($i-eq19-and!$e.WindowsClosedPulse){throw 'C4 immediate close timing'};$e.CompleteWait()}
if(!$e.Finished-or$e.WaitCount-ne23-or$e.ScriptReturn-ne0){throw 'event09 return'};$s=$e.State();if($s[0xd5c]-ne1-or$s[0x2bed]-ne100-or$s[0x2c00]-ne100-or$s[0xcd6]-ne33){throw 'event09 final writes'}
if([BitConverter]::ToUInt16($s,0xcde)-ne0x2c00){throw 'V0 final source word'}
$allowed=@(0xcde,0xcdf,0xd5c,0xd5d,0x12ae,0x12af,0x12b0,0x12b1,0x2bed,0x2c00,0xcd6);for($i=0;$i-lt65536;$i++){if($i-notin$allowed-and$s[$i]-ne$before[$i]){throw "unexpected write $i"}}
$nearCap=$old.State();[Array]::Copy([BitConverter]::GetBytes([uint32]599999500),0,$nearCap,0x12ae,4);$cap=[Sea2.Prototype.JohnSlot1Event09]::new($bank,$nearCap);$cap.Begin();while(!$cap.Finished){$cap.CompleteWait()};if($cap.Money-ne600000000){throw 'Money cap'}
Write-Output 'PASS event09 retained post07 state;23 messages40..56 exact slots/portraits;1000 money timing;C4 before53;D5C=1;2BED/2C00=100;flag5;return0;bounded writes'
