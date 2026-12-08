$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs,Assets/Scripts/JohnInitialFacilityVisit.cs
$folder='Assets/StreamingAssets/OriginalCity/'
$first=[IO.File]::ReadAllBytes($folder+'john-first-trade-event.bytes')
$bank=[IO.File]::ReadAllBytes($folder+'john-facility-entrances.bytes')
$ten=[IO.File]::ReadAllBytes($folder+'john-facility10-entrance.bytes')
$nine=[IO.File]::ReadAllBytes($folder+'john-facility9-entrance.bytes')
$seed=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList (,$first)
$base=$seed.State();$base[0x12b5]=0;$base[0xcae]=0
$cases=0
foreach($flag in @(0,0x10,0x80,0x90)){
 $s=[byte[]]$base.Clone();$s[0xcd6]=[byte]$flag;$s[0xde6]=255;$s[0xde7]=255
 $before=[byte[]]$s.Clone()
 $v=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$s,([byte]33),10,$bank,$null,$ten
 $pages=if(($flag-band0x80)-eq0){@(0x5a,0x5b,0x5c,0x5d,0x5e)}else{@(0x59)}
 if([BitConverter]::ToUInt16($v.State(),0xde6)-ne1){throw 'slot10 V63 word1 must clear poisoned highbyte'}
 for($i=0;$i-lt$pages.Count;$i++){
  $msg=$pages[$i];$slot=if($msg-eq0x5b-or$msg-eq0x5e){2}else{0}
  if($v.Message-ne$msg-or$v.Slot-ne$slot-or$v.Portrait-ne0-or$v.Finished-or$v.State()[0xcd6]-ne$flag){throw 'slot10 source page/window/flag-before-wait'}
  if($v.RawMessage($msg).Length-le0){throw 'actual bounded message'}
  $v.CompleteWait()
 }
 if(!$v.Finished-or$v.ScriptReturn-ne0-or$v.State()[0xcd6]-ne($flag-bor0x80)-or$v.State()[0xb87a]-ne0xf2){throw 'slot10 final flag7/F8thenF2'}
 for($i=0;$i-lt65536;$i++){if($s[$i]-ne$before[$i]){throw 'constructor mutated retained input'}}
 try{$v.CompleteWait();throw 'duplicate wait accepted'}catch{if($_.Exception.Message-like'*duplicate wait accepted*'){throw}}
 $cases++
}
# Exact source evidence admits80 only in otherwise supported initial state;
# all known initial facilities must retain it, never reset it to keep story green.
foreach($facility in @(1,2,3,5,9)){
 foreach($flag in @(0x80,0x90)){
  $s=[byte[]]$base.Clone();$s[0xcd6]=[byte]$flag
  $v=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$s,([byte]33),$facility,$bank,$nine
  for($i=0;!$v.Finished-and$i-lt8;$i++){$v.CompleteWait()}
  $expected=if($facility-eq1){$flag-bor0x10}else{$flag}
  if(!$v.Finished-or$v.State()[0xcd6]-ne$expected){throw 'existing initial owner lost flag7'}
  $cases++
 }
}
foreach($badFlag in @(1,2,4,8,0x20,0x40,0xa0,0xff)){
 $s=[byte[]]$base.Clone();$s[0xcd6]=[byte]$badFlag
 try{$v=New-Object Sea2.Prototype.JohnInitialFacilityVisit -ArgumentList $first,$s,([byte]33),10,$bank,$null,$ten;throw 'unsupported story accepted'}catch{if($_.Exception.Message-like'*unsupported story accepted*'){throw}}
}
Write-Output "PASS slot10 $cases source-page routes/first5A..5E/repeat59/window0+2/flag7-after-finalwait/poisonedV63word/retained80+90-through-initial1-2-3-5-9/duplicate+unsupported-story refusal; component NOT actualPlayer"
