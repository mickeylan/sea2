$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs
$s=$d.State();$s[0xcae]=0
function Word($a,$n){$s[$a]=$n-band255;$s[$a+1]=($n-shr8)-band255}
if([Sea2.Prototype.JohnPostedPurchase]::Good($s,0)-ne11-or[Sea2.Prototype.JohnPostedPurchase]::Price($s,0)-ne36-or[Sea2.Prototype.JohnPostedPurchase]::Capacity($s,0)-ne80-or[Sea2.Prototype.JohnPostedPurchase]::Occupied($s,0)-ne0-or[Sea2.Prototype.JohnPostedPurchase]::Maximum($s,0,0)-ne27){throw 'Independent source20 current career quote golden'}
$zero=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,0);$one=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,1)
$expected=[byte[]]$s.Clone();$expected[0x12ae]=196;$expected[0x12af]=3;$expected[0x52ea]=11;$expected[0x52e0]=1
for($i=0;$i-lt65536;$i++){if($zero[$i]-ne$s[$i]-or$one[$i]-ne$expected[$i]){throw "Proposal exact DS$i"}}
$one[0xcd6]=0;if($s[0xcd6]-ne43){throw 'Input alias'}
# First empty slot wins even if same good is later. Quantity adds, no reset.
$s[0x52eb]=11;Word 0x52e2 5
$p=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,1);if($p[0x52ea]-ne11-or$p[0x52e0]-ne1-or$p[0x52e2]-ne5){throw 'Source first empty-or-same order'}
$s=$d.State();$s[0xcae]=0;$s[0x52ea]=11;Word 0x52e0 5
$p=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,2);if($p[0x52e0]-ne7){throw 'Same-good add'}
# Existing same good does not waive original empty-slot gate.
for($i=0;$i-lt5;$i++){$s[0x52ea+$i]=11};$refused=$false;try{[void][Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,1)}catch{$refused=$true};if(!$refused){throw 'Full slots admitted'}
# Static244AF IMUL +3722 signed long division, THEN low-word MUL /10.
# 60000 is signed-5536; (-5536*102)/100 truncates=-5646;
# LOW16(-5646*12)=63320; unsignedDIV10=6332. Old1350 was an unsigned-base oracle error.
$s=$d.State();$s[0xcae]=0;Word (0x78f4+0x5c) 60000
$price=[Sea2.Prototype.JohnPostedPurchase]::Price($s,0);if($price-ne6332){throw "Lowword posted price $price"}
# Actual20-entry privilege lookup, not event10 firstbyte shortcut.
$s=$d.State();$s[0xcae]=0;$nation=$s[0x5f69]-band7;$s[0x2e57+19]=35+$nation
if([Sea2.Prototype.JohnPostedPurchase]::Price($s,0)-ne30){throw 'Later privilege entry ignored'}
# Signed supply terms /10 truncate toward zero.
$s=$d.State();$s[0xcae]=0;Word 0x52d4 65525;Word 0x52d6 65527;Word 0x52d8 3;Word 0x52da 4
if([Sea2.Prototype.JohnPostedPurchase]::Occupied($s,0)-ne6){throw 'Signed occupied arithmetic'}
# Max transaction market deltas use LOW16 cost, selected receives both increments.
$s=$d.State();$s[0xcae]=0;Word 0x12ae 65535;Word 0x12b0 1;Word (0x5892+0x14) 30000;Word (0x78f4+0x5c) 1000
$p=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,60)
# price1224, cost73440 -> low7904; denominator1280 => d1=6,d2=3.
if([Sea2.Prototype.JohnPostedPurchase]::Price($s,0)-ne1224-or$p[0x6a90]-ne61-or$p[0x6a8e]-ne52){throw 'Low16 market selected/all groups'}
# Independent boundary and rejection table; no weakening of prior full-DS checks.
$threshold=@(6,10,17,21,26,31,33,36,40,46)
for($g=0;$g-lt256;$g++){$group=0;for($i=0;$i-lt10;$i++){if($g-lt$threshold[$i]){$group=$i;break}};if([Sea2.Prototype.JohnPostedPurchase]::Group($g)-ne$group){throw "Group boundary$g"}}
$s=$d.State();$s[0xcae]=0;$s[0x7974-9]=78
if([Sea2.Prototype.JohnPostedPurchase]::Good($s,0)-ne11){throw 'Availability equality must admit'}
$s[0x796b]=79;$refused=$false;try{[void][Sea2.Prototype.JohnPostedPurchase]::Good($s,0)}catch{$refused=$true};if(!$refused){throw 'Availability over threshold admitted'}
foreach($case in 0..5){$s=$d.State();$s[0xcae]=0
 switch($case){0{$s[0x2ea9]=32}1{$s[0x52ef]=128}2{Word (0x5892+0x14) 0}3{$s[0x7962]=255}4{Word (0x78f4+0x5c) 0}5{Word (0x5892+0x14) 65535}}
 $refused=$false;try{[void][Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,1)}catch{$refused=$true};if(!$refused){throw "Invalid case$case admitted"}
}
$s=$d.State();$s[0xcae]=0;foreach($qty in @(-1,28)){$refused=$false;try{[void][Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,$qty)}catch{$refused=$true};if(!$refused){throw 'Quantity bounds'}}
# money DWORD borrow, capacity limit, and both market clamp stages.
$s=$d.State();$s[0xcae]=0;Word 0x12ae 0;Word 0x12b0 1
if([Sea2.Prototype.JohnPostedPurchase]::Maximum($s,0,0)-ne80){throw 'Capacity-limited max'}
$p=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,1);if($p[0x12ae]-ne220-or$p[0x12af]-ne255-or$p[0x12b0]-ne0){throw 'DWORD borrow'}
$s=$d.State();$s[0xcae]=0;Word 0x12ae 65535;Word 0x12b0 1;Word (0x5892+0x14) 30000;Word (0x78f4+0x5c) 1000
for($i=0;$i-lt10;$i++){$s[0x6a8e+$i]=99}
# Price changes with selectedmarket99:1788, quantity40 cost71520 low5984, d1=4,d2=3.
$p=[Sea2.Prototype.JohnPostedPurchase]::Prepare($s,0,0,40);for($i=0;$i-lt10;$i++){if($p[0x6a8e+$i]-ne100){throw 'Market clamp'}}
# Source21 corrects intro direction; derive from same live20-entry privilege owner.
$s=$d.State();$s[0xcae]=0
if([Sea2.Prototype.JohnPostedPurchase]::HasPricePrivilege($s)-or[Sea2.Prototype.JohnPostedPurchase]::IntroMessage($s)-ne0x2fb){throw 'Real post11 intro must02FB'}
$introChecks=1
foreach($nation in 0..7){foreach($entry in 0..19){
 $s=$d.State();$s[0xcae]=0;$s[0x5f69]=($s[0x5f69]-band248)-bor$nation
 for($i=0;$i-lt20;$i++){$s[0x2e57+$i]=255};$s[0x2e57+$entry]=35+$nation
 $want=0x2fb;if($nation-lt6){$want=0x2fa}
 if([Sea2.Prototype.JohnPostedPurchase]::IntroMessage($s)-ne$want){throw "Nation/entry intro$nation/$entry"};$introChecks++
}}
$s=$d.State();$s[0xcae]=0
if(($s[0x6a98]+256*$s[0x6a99])-ne38-or[Sea2.Prototype.JohnPostedPurchase]::Good($s,9)-ne16-or[Sea2.Prototype.JohnPostedPurchase]::Price($s,9)-ne45){throw 'Source244B4 localgood16/base38/market52/price45'}
$s[0x6a90]=90;$refused=$false;try{[void][Sea2.Prototype.JohnPostedPurchase]::Good($s,9)}catch{$refused=$true};if(!$refused){throw 'Local market90 gate'}
Write-Output "PASS source21 intro $introChecks live-state/nation/20entry cases: ordinary02FB, privileged02FA; signedIMUL6332/localgood16price45/market90gate"
Write-Output 'PASS 256group boundaries/availability equality+rejection/6invalid ship-row-price cases/quantity bounds/DWORDborrow/capacitymax/marketclamps'
Write-Output 'PASS posted purchase PROPOSALS: 131072 exact DS comparisons; real07-11 price36/capacity80/max27/qty1money964;firstempty/sameadd/emptygate/privilege20/signedoccupied/MULlow16/marketlow16. NO runtime transaction/log/UI certification.'
