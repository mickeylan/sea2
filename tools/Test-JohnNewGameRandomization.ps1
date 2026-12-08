$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSourceRandom.cs,Assets/Scripts/JohnRandomTimeline.cs,Assets/Scripts/JohnNewGameRandomization.cs
$main=[IO.File]::ReadAllBytes('F:/test/DHH2/MAIN.EXE')
$h=[Security.Cryptography.SHA256]::Create();$hash=[BitConverter]::ToString($h.ComputeHash($main)).Replace('-','').ToLowerInvariant();$h.Dispose()
if($hash-ne'16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'){throw 'Original MAIN hash'}
function Draw([int]$bound){$script:oracleState=($script:oracleState*1103515245+12345)%4294967296;$script:draws++;return [int]((($script:oracleState-shr16)-band32767)%$bound)}
foreach($entry in @(0,1,26,4294967295)){
 $actual=New-Object byte[] 65536;[Array]::Copy($main,0x3d350,$actual,0,0xbaf1);$expected=[byte[]]$actual.Clone()
 [uint64]$script:oracleState=$entry;$script:draws=0
 $expected[0x12d9]=Draw 101
 for($i=0;$i-lt98;$i++){$expected[0x7f92+7*$i]=$expected[0x7f92+7*$i]-bor128}
 $cleared=New-Object 'System.Collections.Generic.HashSet[int]'
 while($cleared.Count-lt50){$id=Draw 98;if($cleared.Add($id)){$expected[0x7f92+7*$id]=$expected[0x7f92+7*$id]-band127}}
 $selected=New-Object 'System.Collections.Generic.List[int]'
 while($selected.Count-lt10){$id=Draw 98;if($cleared.Contains($id)-or$expected[0x7f90+7*$id]-ge90){continue};$expected[0x7f90+7*$id]=90+$selected.Count;$expected[0x889a+20*$selected.Count]=$id;$selected.Add($id)}
 $owner=[Sea2.Prototype.JohnRandomTimeline]::AtExplicitEntry([uint32]$entry)
 $count=[Sea2.Prototype.JohnNewGameRandomization]::Apply($actual,$owner)
 if($count-ne$script:draws-or$owner.State-ne$script:oracleState){throw "Shared RNG consumption entry=$entry"}
 for($i=0;$i-lt65536;$i++){if($actual[$i]-ne$expected[$i]){throw "Full DS oracle entry=$entry offset=$i"}}
 if($entry-eq0){
  $sha=[Security.Cryptography.SHA256]::Create()
  $d=[byte[]]$actual[0x7f8c..0x8239];$t=[byte[]]$actual[0x8888..0x894f]
  $dh=[BitConverter]::ToString($sha.ComputeHash($d)).Replace('-','').ToLowerInvariant()
  $th=[BitConverter]::ToString($sha.ComputeHash($t)).Replace('-','').ToLowerInvariant();$sha.Dispose()
  if($dh-ne'67d5b7a7041d5e145fff21e76c4ff4d7d5059ec66af2cd6ae6b69d27a4ba7014'-or$th-ne'a7a018b61a88ffe3bba77fb3281d8b5de0fcfa5f27e20bec5617414db5281286'){throw 'Independent REA source-record golden hashes'}
  if(($selected.ToArray()-join ',')-ne'46,78,40,59,8,20,55,45,18,52'){throw 'Independent REA ten-target ordering'}
 }
 $retained=$owner.State;[void]$owner.Next(10);if($owner.DrawCount-ne$count+1){throw 'Owner reset across next consumer'}
 Write-Output "PASS entry=$entry source98records 50unique-cleared/10qualified-assigned;draws=$count state=$retained full65536byteoracle"
}
$r=[Sea2.Prototype.JohnRandomTimeline]::AtPostCrt()
if($r.State-ne0-or$r.Next(101)-ne0-or$r.State-ne12345){throw 'Source CRT initial boundary'}
$r.MarkUncovered('CRT-to-newgame incomplete consumer sequence');$before=$r.State;$blocked=$false
try{[void][Sea2.Prototype.JohnNewGameRandomization]::Apply($actual,$r)}catch{$blocked=$true}
if(!$blocked-or$r.State-ne$before){throw 'Unknown entry incorrectly consumed'}
$r=[Sea2.Prototype.JohnRandomTimeline]::AtPostCrt()
foreach($expected in 1..7){
 $key=$r.PollMenuInput([Func[int]]{if($r.DrawCount-ne$expected){throw 'Input read before rand100'};if($expected-eq7){return 13};return 0})
 $want=0;if($expected-eq7){$want=13};if($key-ne$want){throw 'Input altered by discarded random result'}
}
if($r.DrawCount-ne7){throw 'Outer polls must consume exactly once each'}
Write-Output 'PASS CRT0 firstdraw3039;unknown prior-consumer boundary refuses;menu7polls consume beforeinput;explicit entry tests NOT normal-city RNG synchronization'
