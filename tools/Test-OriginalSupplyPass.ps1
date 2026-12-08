$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/OriginalSupplyArithmetic.cs,Assets/Scripts/OriginalSupplyPass.cs
function Arrays {
 $script:r=New-Object uint16[] 10;$script:c=New-Object uint16[] 10;$script:s=New-Object byte[] 10;$script:f=New-Object byte[] 10;$script:p=New-Object byte[] 10
}
Arrays
# Dest0 borrows from1, its crew10 sets demand11, source1 crew100 is NOT demand.
$f[0]=16;$f[1]=16;$r[1]=12;$c[0]=10;$c[1]=100;$s[0]=80;$s[1]=80
$v=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$c,$s,$f,$p,100,0)
if($v.Sources[0]-ne1-or$v.Sources[1]-ne1-or$v.Resources[1]-ne0-or$v.States[0]-ne80){throw 'Source/destination split'}
if($r[1]-ne12-or$c[1]-ne100-or$s[0]-ne80){throw 'Mutated caller'}
# A source need not have had its own pass yet; consumption is immediately visible.
Arrays;$f[0]=16;$f[1]=16;$r[1]=1;$c[0]=100;$c[1]=100;$s[0]=50;$s[1]=50
$v=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$c,$s,$f,$p,100,0)
if($v.Sources[0]-ne1-or$v.Sources[1]-ne-1-or$v.States[0]-ne50-or$v.States[1]-ne34){throw 'Exhaustion/source penalty order'}
# Prefer OWN stock despite earlier stocked ship. Do not choose maximum inventory.
Arrays;$f[0]=16;$f[1]=16;$r[0]=1000;$r[1]=1;$s[0]=100;$s[1]=100
$v=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$c,$s,$f,$p,100,0)
if($v.Sources[1]-ne1-or$v.Resources[0]-ne999){throw 'Own source priority/crew0 demand1'}
# No cross-source top-up: dest0 uses exactly source1 even if resource1 lacks demand.
Arrays;$f[0]=16;$f[1]=16;$f[2]=16;$r[1]=1;$r[2]=1000;$c[0]=100;$s[0]=50;$s[1]=50;$s[2]=50
$v=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$c,$s,$f,$p,100,0)
if($v.Sources[0]-ne1-or$v.Sources[1]-ne2-or$v.Resources[2]-ne998-or$v.States[0]-ne50){throw 'Source topup invented'}
# Two resource passes both lack supply: sequential two penalties/two crew losses.
Arrays;$f[0]=16;$c[0]=100;$s[0]=35
$a=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$c,$s,$f,$p,100,0)
$b=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$a.Crew,$a.States,$f,$p,100,0)
if($a.States[0]-ne19-or$a.Crew[0]-ne98-or$b.States[0]-ne3-or$b.Crew[0]-ne81){throw 'Merged doublepass penalty or stalecrew'}
# All256flag bytes eligibility, inactive slots are neither source nor destination.
for($flag=0;$flag-lt256;$flag++){
 Arrays;$f[0]=[byte]$flag;$r[0]=1;$s[0]=100
 $v=[Sea2.Prototype.OriginalSupplyPass]::Run($r,$c,$s,$f,$p,100,0)
 $expected=-2;if(($flag-band48)-eq16){$expected=0}
 if($v.Sources[0]-ne$expected){throw 'Flag gate'}
}
$copy=$b.Crew;$copy[0]=0;if($b.Crew[0]-ne81){throw 'Exposed result'}
Write-Output 'PASS SupplyPass256flags/ownfirst/firstshared/oneSourceNoTopup/sequentialExhaustion/sourceStateNotDestination/crew0demand1/doublepenalty35to19to3+crew100to98to81/input+outputclones; NOT complete daily195B6'
