$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/OriginalBattleDispatch.cs
$count=0
for($tick=0;$tick-lt63;$tick++){
 for($stop=0;$stop-le40;$stop++){
  $seen=[Collections.Generic.List[int]]::new()
  $callback=[Func[int,bool]]{param($entry)$seen.Add($entry);return $seen.Count-ne$stop}
  $r=[Sea2.Prototype.OriginalBattleDispatch]::RunBlock([byte]$tick,$callback)
  $calls=40;$next=$tick+1;$interrupted=$false
  if($stop-ge1){$calls=$stop;$next=$tick;$interrupted=$true}
  if($r.DispatchCalls-ne$calls-or$seen.Count-ne$calls-or$r.Tick-ne$next-or$r.Interrupted-ne$interrupted-or$r.ReachedTimeLimit-ne($next-ge63)){throw "Battle tick$tick/stop$stop"}
  for($i=0;$i-lt$calls;$i++){if($seen[$i]-ne($i%4)){throw 'Not 4entry order'}};$count++
 }
}
for($tick=63;$tick-lt256;$tick++){
 $r=[Sea2.Prototype.OriginalBattleDispatch]::RunBlock([byte]$tick,$null)
 if($r.DispatchCalls-ne0-or$r.Tick-ne$tick-or!$r.ReachedTimeLimit-or$r.Interrupted){throw 'Already at time limit dispatched'};$count++
}
Write-Output "PASS OriginalBattleDispatch $count blocks/63startticks*41early-returnpositions/fixed4entry10rounds/193timeguards/FDB8zeroNOtickadvance; dispatchmodel ONLY no shipactions/HP/victory/normalJohnbattle"
$ds=New-Object byte[] 65536;for($i=0;$i-lt65536;$i++){$ds[$i]=($i*17+9)-band255}
$reset=[Sea2.Prototype.OriginalBattleDispatch]::ResetEntryPointers($ds)
for($i=0;$i-lt65536;$i++){
 $expected=$ds[$i];for($e=0;$e-lt4;$e++){$at=0x97e0+8*$e;if($i-eq$at+2){$expected=$ds[$at]};if($i-eq$at+3){$expected=$ds[$at+1]}}
 if($reset[$i]-ne$expected){throw "ResetDS$i"}
}
for($start=0;$start-lt63;$start++){
 $resets=[Collections.Generic.List[int]]::new();$calls=[Collections.Generic.List[int]]::new()
 $init=[Action]{$resets.Add($calls.Count)};$dispatch=[Func[int,bool]]{param($e)$calls.Add($e);return $true}
 $r=[Sea2.Prototype.OriginalBattleDispatch]::RunUntilTimeLimit([byte]$start,$init,$dispatch)
 if($r.Tick-ne63-or$r.Interrupted-or$r.DispatchCalls-ne(63-$start)*40-or$resets.Count-ne(63-$start)){throw 'Whole scheduler limit'}
 for($i=0;$i-lt$resets.Count;$i++){if($resets[$i]-ne40*$i){throw 'FE3C not reset every tick'}}
}
foreach($stop in @(1,40,41,80,81,119,120)){
 $resets=[Collections.Generic.List[int]]::new();$calls=[Collections.Generic.List[int]]::new()
 $r=[Sea2.Prototype.OriginalBattleDispatch]::RunUntilTimeLimit(60,[Action]{$resets.Add($calls.Count)},[Func[int,bool]]{param($e)$calls.Add($e);return $calls.Count-ne$stop})
 $completed=[int][Math]::Floor(($stop-1)/40)
 if(!$r.Interrupted-or$r.Tick-ne60+$completed-or$r.DispatchCalls-ne$stop-or$resets.Count-ne$completed+1){throw "Whole scheduler interrupt$stop"}
}
$r=[Sea2.Prototype.OriginalBattleDispatch]::RunUntilTimeLimit(63,$null,$null);if($r.DispatchCalls-ne0){throw 'Entry time guard'}
Write-Output 'PASS battle outerFE90->FE3C/everytick4entryreset/65536DSclone/63fullschedules/7cross-blockinterrupts/inittimeguard; NO battle victory or combat formulas claim'
