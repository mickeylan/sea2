$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-first-trade-event.bytes')
$e=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList (,$b)
$before=New-Object byte[] 65536
for($i=0;$i -lt 65536;$i++){$before[$i]=$e.ByteAt($i)}
$e.ExecutePublic()
if($e.InstructionCount -ne 33 -or $e.PublicReturn -ne 1 -or $e.PendingMessage -ne -1){throw 'Public first path count/return/text mismatch'}
# Independent final state literal table from fixed source path, not VM reimplementation.
$words=@{0xd7a=2;0xd7c=0;0xd7e=0x12e7;0xd80=0;0xd82=0;0xd84=500;0xd86=500;0xda2=0;0x412=0x3dd;0x418=0x3dd;0x52e=0x3dd}
foreach($at in $words.Keys){if($e.WordAt($at) -ne $words[$at]){throw "Public final word mismatch $at"}}
$allowed=New-Object 'Collections.Generic.HashSet[int]'
foreach($at in $words.Keys){[void]$allowed.Add($at);[void]$allowed.Add($at+1)}
foreach($at in @(0xd62,0xde6,0xde7,0xb87a)){[void]$allowed.Add($at)}
for($i=0;$i -lt 65536;$i++){
 if(!$allowed.Contains($i) -and $e.ByteAt($i) -ne $before[$i]){throw "Unspecified state write $i"}
}
if($e.ByteAt(0xb87a) -ne 242 -or $e.ByteAt(0xcd6) -ne 0){throw 'Administrative opcode/Johnflag mismatch'}
try{$e.ExecutePublic();throw 'Replay accepted'}catch{if($_.Exception.Message -like '*Replay accepted*'){throw}}
$e.BeginJohn()
$raw=@{
 167='a38f9da596be96ae247392fbaab997faad59a2f88134';
 168='99a79542945593ec9db692fbaab9974a969595c59dbf92a68134';
 169='a6389cc39cf793eca29581319db693daa0aaa1b897fa9736aefb9c859484948392e29bbfa8479ceca6a38134';
 170='96cea26ea5c3a58097fa9f989ea5a8c1813193aa9389948496a4948392e5a1e59cf793eca2958134'
}
foreach($id in @(167,168,169,170)){
 if($e.PendingMessage -ne $id -or $e.Finished -or $e.HandlerAllowed){throw "Wait sequence/gate mismatch id$id"}
 $body=$e.RawMessage($id)
 if([BitConverter]::ToString($body).Replace('-','').ToLowerInvariant() -ne $raw[$id]){throw 'SNR.MES BE32 raw mismatch'}
 $body[0]=0
 if($e.RawMessage($id)[0] -eq 0){throw 'Mutable message escaped'}
 $e.CompleteWait()
}
if(!$e.Finished -or $e.ScriptReturn -ne 0 -or $e.HandlerAllowed -or $e.WaitCount -ne 4 -or $e.PendingMessage -ne -1){throw 'F8 must retain0 through F2; no handler admission'}
foreach($id in @(171,172)){if($e.RawMessage($id).Length -eq 0){throw 'AB/AC must remain available but NOT emitted'}}
try{$e.CompleteWait();throw 'Fifth wait accepted'}catch{if($_.Exception.Message -like '*Fifth wait accepted*'){throw}}
# Source20 current careers: AC0/AD0/AC3, no story replay afterFA.
foreach($flag in @(1,43)){
 $seed=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList (,$b)
 $state=$seed.State();$state[0xcd6]=$flag
 $post=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList $b,$state
 $state[0xcd6]=0
 $post.ExecutePublic();$post.BeginJohn()
 if($flag -eq 43){
  if(!$post.Finished -or !$post.HandlerAllowed -or $post.WaitCount -ne 0 -or $post.ByteAt(0xcd6) -ne 43){throw 'Post11 must admit native handler without A7/AB replay'}
 }else{
  foreach($id in @(171,172)){if($post.PendingMessage -ne $id){throw 'Post07 missing bit3 must show AB/AC'};$post.CompleteWait()}
  if(!$post.Finished -or $post.HandlerAllowed -or $post.ScriptReturn -ne 0){throw 'Post07 must block ordinary business'}
 }
}
$b[100]=$b[100] -bxor 1
try{$bad=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList (,$b);throw 'Source corruption accepted'}catch{if($_.Exception.Message -like '*Source corruption accepted*'){throw}}
Write-Output 'PASS JohnFirstTradeEvent source33publicinstructions/return1/no text;11literal finalwords/65536state-write bounds;A7-AA4C7 waits/F8return0/F2stop;ABACnotemitted;Johnflag unchanged;replay/corruption rejected. No original execution or completeSNR VM claim.'
