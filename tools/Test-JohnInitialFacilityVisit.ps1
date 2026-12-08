$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs,Assets/Scripts/JohnInitialFacilityVisit.cs
$first=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-first-trade-event.bytes')
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-facility-entrances.bytes')
$seed=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList (,$first)
$base=$seed.State();$base[0x12b5]=0;$base[0xcae]=0;$base[0xcd6]=0
$base[0x532]=21;$base[0x533]=4;$base[0x534]=16;$base[0x12da]=1;$base[0x12dc]=0;$base[0x12dd]=0
$cases=@{
 1=@(@(0x38,97),@(0x39,98),@(0x3a,97),@(0x3b,0),@(0x3c,97),@(0x3d,0),@(0x3e,98));
 2=@(@(0x7d,0),@(0x7e,0),@(0x7f,0));
 3=@(@(0x85,0),@(0x86,0));
 5=,@(0x57,0)
}
foreach($facility in @(1,2,3,5)){
 $s=[byte[]]$base.Clone();$s[0xb876]=9;$beforeCba=[BitConverter]::ToUInt16($s,0xcba)
 $v=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$s,([byte]33),([int]$facility),$bank
 if($v.Facility-ne$facility-or$v.Slot-ne($(if($facility-eq1){1}else{0}))-or$v.MusicLogical-ne-1-or$v.ScriptReturn-ne1){throw "facility $facility initial API"}
 $initial=$v.State()
 if([BitConverter]::ToUInt16($initial,0xcba)-ne$beforeCba+1-or$initial[0x535]-ne33-or[BitConverter]::ToUInt16($initial,0xde6)-ne($(if($facility-eq3){1}else{0}))){throw "facility $facility public defaults"}
 if($facility-eq5-and([BitConverter]::ToUInt16($initial,0xd7a)-ne0x12b5-or[BitConverter]::ToUInt16($initial,0xd7c)-ne0-or[BitConverter]::ToUInt16($initial,0xd7e)-ne0x1267-or[BitConverter]::ToUInt16($initial,0xda2)-ne$initial[0x1267])){throw 'public slot5 prefix'}
 for($i=0;$i-lt$cases[$facility].Count;$i++){
  $pair=$cases[$facility][$i]
  $window=if($facility-eq1){if($pair[0]-eq0x3b-or$pair[0]-eq0x3d){2}else{1}}elseif($facility-eq2-and$pair[0]-eq0x7e){2}else{0}
  if($v.Slot-ne$window-or$v.Message-ne$pair[0]-or$v.Portrait-ne$pair[1]-or$v.RawMessage($v.Message).Length-le0){throw "facility $facility page $i exact window/portrait"}
  $v.CompleteWait()
  if($facility-eq1-and$i-eq3){if(!$v.WindowsClosedPulse-or$v.MusicLogical-ne4){throw 'C4/CA04 not after 3B'}}elseif($v.WindowsClosedPulse){throw "facility $facility stray C4"}
 }
 # Source correction: slot3 initial branch operand0748+32h=77A/F2,
 # unlike the other entries there is no F8. Independent raw-source proof:
 # python tools/Test-JohnInitialFlag7Evidence.py (includes sealed77A byte).
 $sourceReturn=if($facility-eq3){1}else{0}
 if(!$v.Finished-or$v.ScriptReturn-ne$sourceReturn-or$v.Message-ne-1-or$v.Portrait-ne-1){throw "facility $facility finish/source return $sourceReturn"}
 $after=$v.State();if($after[0xd5c]-ne0-or$after[0xd5d]-ne0-or$after[0xb876]-ne$facility-or$after[0xb87a]-ne0xf2){throw 'source globals'}
 if($facility-eq1-and$after[0xcd6]-ne0x10){throw 'facility1 flag4 end'}
 if($facility-ne1-and$after[0xcd6]-ne0){throw "facility $facility changed flag4"}
 if([BitConverter]::ToUInt32($after,0xb890)-ne0x8500){throw 'EB calendar seed'}
}
# A retained flag4 selects repeat 37 for facility 1, but remains valid for every covered facility.
foreach($facility in @(1,2,3,5)){
 $r=[byte[]]$base.Clone();$r[0xb876]=6;$r[0xcd6]=0x10
 $v=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$r,([byte]33),([int]$facility),$bank
 if($facility-eq1-and($v.Message-ne0x37-or$v.Portrait-ne97)){throw 'repeat MSG37 face97'}
 $v.CompleteWait()
 if($facility-eq1-and(!$v.Finished-or$v.State()[0xcd6]-ne0x10)){throw 'repeat finish'}
}
# Defensive copies, explicit facility scope, story scope, and source identity.
$x=$v.State();$x[0]=255;if($v.State()[0]-eq255){throw 'State escaped'}
$bad=[byte[]]$base.Clone();$bad[0xcd6]=1
try{$z=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$bad,([byte]33),([int]1),$bank;throw 'outside story accepted'}catch{if($_.Exception.Message-like'*outside story accepted*'){throw}}
try{$z=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$base,([byte]33),([int]4),$bank;throw 'facility4 accepted'}catch{if($_.Exception.Message-like'*facility4 accepted*'){throw}}
$tampered=[byte[]]$bank.Clone();$tampered[$tampered.Length-1]=$tampered[$tampered.Length-1]-bxor1
try{$z=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$base,([byte]33),([int]1),$tampered;throw 'wrong source accepted'}catch{if($_.Exception.Message-like'*wrong source accepted*'){throw}}
Write-Output 'PASS JohnInitialFacilityVisit exact pages/faces, separate facility/window, public defaults/common, repeat flag4 scope, C4/CA04 timing, seed and bound source.'
