$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnTradeLog.cs,Assets/Scripts/JohnPostedPurchaseSnapshot.cs,Assets/Scripts/JohnGoodsGrid.cs,Assets/Scripts/JohnQuantityInput.cs
$s=$d.State();$s[0xcae]=0;$heap=[Sea2.Prototype.JohnTradeLog]::BeginNewGame().State()
$old=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($s,$heap);$grid=[Sea2.Prototype.JohnGoodsGrid]::new($s)
# Model-only keyboard path to tenth(local)good: down4times thenright, not hardcoded row9 bypass.
for($i=0;$i-lt4;$i++){[void]$grid.Move(31)};[void]$grid.Move(28)
if($grid.Selection-ne9-or$grid.Good($grid.Selection)-ne16-or$grid.Price($grid.Selection)-ne45){throw 'Actual tenth local keyboard selection'}
$row=$grid.SourceRow($grid.Selection);$max=[Sea2.Prototype.JohnPostedPurchase]::Maximum($s,$row,0)
if($max-ne22){throw 'Local quantity maximum floor1000/45=22 not base36'}
$q=[Sea2.Prototype.JohnQuantityInput]::new($max);[void]$q.Key(50);[void]$q.Key(51);[void]$q.Key(13)
if($q.Confirmed-or$q.Value-ne0-or$q.RangeRestarts-ne1){throw '23 invalid must restart; no premature publish'}
[void]$q.Key(49);[void]$q.Key(13);if(!$q.Confirmed){throw '1Enter did not confirm'}
$next=$old.PreparePostedPurchase($row,0,$q.Value);$got=$next.State();$log=$next.TradeLogState()
$want=[byte[]]$s.Clone();$want[0x12ae]=187;$want[0x12af]=3;$want[0x52ea]=16;$want[0x52e0]=1
# L=45: selecteddelta floor45/(780+500)=0;allgroups floor45/1000=0.
for($i=0;$i-lt65536;$i++){if($got[$i]-ne$want[$i]-or$old.State()[$i]-ne$s[$i]){throw "Local posted atomicDS$i"}}
$date=((12*$s[0x532]+$s[0x533])*31+$s[0x534])-band65535
$raw=[byte[]]@(($date-band255),($date-shr8),16,0,0,0,12,0,45,0,1,0)
for($i=0;$i-lt768;$i++){$w=255;if($i-lt12){$w=$raw[$i]};if($log[$i]-ne$w-or$old.TradeLogState()[$i]-ne255){throw "Local posted atomicLog$i"}}
# Sequential ordinarygood chooses first empty slot1 rather than rewriting local slot0.
$again=$next.PreparePostedPurchase(0,0,1);$got=$again.State();$log2=$again.TradeLogState()
if(($got[0x12ae]+256*$got[0x12af])-ne919-or$got[0x52ea]-ne16-or$got[0x52eb]-ne11-or$got[0x52e0]-ne1-or$got[0x52e2]-ne1){throw 'Mixed goods ownership/money/cargo'}
for($i=0;$i-lt16;$i++){if($log2[$i]-ne$log[$i]){throw 'Second buy lost local log'}}
if($log2[18]-ne11-or$log2[24]-ne36-or$log2[26]-ne1){throw 'Second buy separate original6words'}
Write-Output 'PASS model-only10thgood keyboard9/local16price45/max22/23restart0/1Enter/66304atomicDS+log bytes/money955/mixed buy money919/twocargo slots+2logs; NOT normalUI or original runtime'
