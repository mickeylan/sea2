$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnTradeLog.cs,Assets/Scripts/JohnPostedPurchaseSnapshot.cs
$s=$d.State();$s[0xcae]=0
$heap=[Sea2.Prototype.JohnTradeLog]::BeginNewGame().State()
$old=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($s,$heap)
$expected=[byte[]]$s.Clone();$expected[0x12ae]=196;$expected[0x12af]=3;$expected[0x52ea]=11;$expected[0x52e0]=1
$expectedLog=[byte[]]$heap.Clone();$date=((12*$s[0x532]+$s[0x533])*31+$s[0x534])-band65535
$raw=[byte[]]@(($date-band255),($date-shr8),11,0,0,0,12,0,36,0,1,0)
[Array]::Copy($raw,0,$expectedLog,0,12)
# Inputs and returned arrays cannot mutate either private snapshot.
$s[0xcd6]=0;$heap[0]=0
if($old.State()[0xcd6]-ne43-or$old.TradeLogState()[0]-ne255){throw 'Constructor aliases input'}
$before=$old.State();$beforeLog=$old.TradeLogState()
$next=$old.PreparePostedPurchase(0,0,1);$got=$next.State();$gotLog=$next.TradeLogState()
for($i=0;$i-lt65536;$i++){if($got[$i]-ne$expected[$i]-or$old.State()[$i]-ne$before[$i]){throw "DS atomic success byte$i"}}
for($i=0;$i-lt768;$i++){if($gotLog[$i]-ne$expectedLog[$i]-or$old.TradeLogState()[$i]-ne$beforeLog[$i]){throw "Log atomic success byte$i"}}
if(![object]::ReferenceEquals($old,$old.PreparePostedPurchase(0,0,0))){throw 'Quantity0 should retain exact snapshot'}
$got[0xcd6]=0;$gotLog[0]=123;if($next.State()[0xcd6]-ne43-or$next.TradeLogState()[0]-eq123){throw 'Getter aliases state'}
# Reflect the internal seam to throw AFTER DS and log have both been staged.
$method=[Sea2.Prototype.JohnPostedPurchaseSnapshot].GetMethod('PreparePostedPurchase',[Reflection.BindingFlags]'Instance,NonPublic')
$fail=[Action]{throw 'INJECTED_AFTER_DS_AND_LOG'};$published=$old;$caught=$false
try{$published=$method.Invoke($old,[object[]]@(0,0,1,$fail))}catch{$caught=$_.Exception.ToString().Contains('INJECTED_AFTER_DS_AND_LOG')}
if(!$caught-or![object]::ReferenceEquals($published,$old)){throw 'Failure partially published'}
$after=$old.State();$afterLog=$old.TradeLogState()
for($i=0;$i-lt65536;$i++){if($after[$i]-ne$before[$i]){throw "Failure changed DS$i"}}
for($i=0;$i-lt768;$i++){if($afterLog[$i]-ne$beforeLog[$i]){throw "Failure changed log$i"}}
foreach($qty in @(-1,28)){$caught=$false;try{$published=$old.PreparePostedPurchase(0,0,$qty)}catch{$caught=$true};if(!$caught-or![object]::ReferenceEquals($old,$published)){throw 'Invalid quantity published'}}
# Sequential transaction retains first log entry and appends next, never reinitializes.
$two=$next.PreparePostedPurchase(0,0,1);$twoDs=$two.State();$twoLog=$two.TradeLogState()
if(($twoDs[0x12ae]+256*$twoDs[0x12af])-ne928-or$twoDs[0x52e0]-ne2){throw 'Sequential money/cargo'}
for($i=0;$i-lt768;$i++){$want=255;if($i-lt32-and$i%16-lt12){$want=$raw[$i%16]};if($twoLog[$i]-ne$want){throw "Sequential retained log$i"}}
Write-Output 'PASS immutable DS+log snapshot: 199680 exact bytes/success+injected post-staging failure/quantity0+invalid no publish/constructor+getter isolation/two sequential buys; pure model NOT normal UI transaction'
