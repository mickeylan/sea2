$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/OriginalShipRelease.cs
$comparisons=0
for($seed=0;$seed-lt256;$seed++){
 $s=New-Object byte[] 9;$d=New-Object byte[] 30;$n=New-Object byte[] 22
 for($i=0;$i-lt9;$i++){$s[$i]=($seed+13*$i)-band255}
 for($i=0;$i-lt30;$i++){$d[$i]=($seed+7*$i)-band255}
 for($i=0;$i-lt22;$i++){$n[$i]=($seed+11*$i)-band255}
 $d[27]=$seed%120
 $r=[Sea2.Prototype.OriginalShipRelease]::Prepare($s,$d,$n,0)
 $ss=$r.Slot;$dd=$r.Detail;$nn=$r.Descriptor
 for($i=0;$i-lt9;$i++){
  $e=$s[$i];if($i-le1-or$i-eq8){$e=0}elseif($i-ge2-and$i-le6){$e=255}
  if($ss[$i]-ne$e){throw "Slot$i"};$comparisons++
 }
 for($i=0;$i-lt30;$i++){
  $e=$d[$i];if($i-le7-or($i-ge10-and$i-le21)-or$i-ge28){$e=0}elseif($i-eq8){$e=50}elseif($i-ge22-and$i-le27){$e=255}
  if($dd[$i]-ne$e){throw "Detail$i"};$comparisons++
 }
 for($i=0;$i-lt22;$i++){
  $e=$n[$i];if($i-eq15){$e=255}elseif($i-ge16){$e=0}
  if($nn[$i]-ne$e){throw "Descriptor$i"};$comparisons++
 }
 if($r.PreviousCaptain-ne($seed%120)-or$r.RequiresCaptainDuty6-ne(($seed%120)-ne0)){throw 'Captain duty handoff'}
 if($d[8]-ne(($seed+56)-band255)-or$d[27]-ne($seed%120)){throw 'Caller mutated'}
 $dd[9]=0;$ss[7]=0;$nn[0]=0
 if($r.Detail[9]-ne$d[9]-or$r.Slot[7]-ne$s[7]-or$r.Descriptor[0]-ne$n[0]){throw 'Result alias'}
}
$d[27]=255;$caught=$false;try{[void][Sea2.Prototype.OriginalShipRelease]::Prepare($s,$d,$n,0)}catch{$caught=$true};if(!$caught){throw 'Unproven releasedcaptain accepted'}
Write-Output "PASS ShipRelease $comparisons recordbytes/256patterns/preservedslot7+detail9+descriptorprefix/duplicateoffset8final32/cargoIDsFF+qty0/captaindutyhandoff/input+getterclones; fieldproposal ONLY no roster/dialogue/realDS publish"
