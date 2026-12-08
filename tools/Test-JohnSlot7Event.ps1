$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSlot7Event.cs
$e=New-Object Sea2.Prototype.JohnSlot7Event -ArgumentList (,[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-slot7-event.bytes'))
$initial=$e.State();$e.Begin()
$slots=@(2,1,2,1,2,1,2,1,2,1,2,1,2,1,1,2,1,2,1,2,1,1,1,1,2,1,1,1,1,2,1,2,1)
for($i=0;$i -lt 33;$i++){
 $id=22+$i
 if($e.Message -ne $id -or $e.Slot -ne $slots[$i]){throw "Sequence mismatch $i"}
 $portrait=if($slots[$i] -eq 1){18}elseif($i -ge 29){31}else{0}
 if($e.Portrait -ne $portrait){throw "Portrait mismatch $i"}
 if($e.Flag0 -or $e.CompanionJoined -or $e.Finished){throw 'Story side effect before33waits'}
 if($e.ShipCreated -ne ($i -ge 28)){throw 'Ship creation not exactly after message31wait'}
 $e.CompleteWait()
}
if(!$e.Finished -or !$e.Flag0 -or !$e.ShipCreated -or !$e.CompanionJoined -or $e.ScriptReturn -ne 0 -or $e.WaitCount -ne 33){throw 'Final gate/effects mismatch'}
$state=$e.State()
$records=@{
 0x2ea1='00001b1b5a4b000020';
 0x52d4='00000000000000001932000000000000000000000000ffffffffff806400';
 0x5892='82a10000000000000000000000000005520a1e005000'
}
foreach($at in $records.Keys){$hex=$records[$at];for($i=0;$i -lt $hex.Length/2;$i++){if($state[$at+$i] -ne [Convert]::ToByte($hex.Substring(2*$i,2),16)){throw "Exact F9 record mismatch at=$at byte=$i"}}}
if($state[0x2e1b] -ne 69 -or $state[0x205c] -ne 0 -or $state[0x205d] -ne 0 -or $state[0x205e] -ne 6 -or $state[0x6aa3] -ne 0){throw 'Companion/city-state writes'}
$allowed=New-Object 'Collections.Generic.HashSet[int]'
foreach($range in @(@(0x2ea1,9),@(0x52d4,30),@((0x5892+15),7),@(0x205c,3),@(0x2e1b,1),@(0x6aa3,1),@(0xcd6,1))){for($i=0;$i -lt $range[1];$i++){[void]$allowed.Add($range[0]+$i)}}
for($i=0;$i -lt 65536;$i++){if(!$allowed.Contains($i) -and $state[$i] -ne $initial[$i]){throw "Unexpected business write $i"}}
if(($state[0x2ea9] -band 48) -ne 32){throw 'New ship wrongly converted to trade-eligible10'}
Write-Output 'PASS slot7 33original messages/window+portrait order; F9after28waits; FB/flag0onlyafter33; exact9B/30B/22Bship writes; companion69;65536writebounds;return0;shipflags20NOT10. UI not yet integrated.'
