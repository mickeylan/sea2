$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnBuyEntry.cs,Assets/Scripts/JohnBuyFlow.cs,Assets/Scripts/JohnGoodsGrid.cs,Assets/Scripts/JohnPostedQuote.cs,Assets/Scripts/JohnTradeSpeaker.cs,Assets/Scripts/JohnPostedBuyController.cs,Assets/Scripts/JohnQuantityInput.cs,Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnPostedPurchaseSnapshot.cs,Assets/Scripts/JohnTradeLog.cs,Assets/Scripts/JohnPriceChoice.cs
$state=$d.State();$state[0xcae]=0;$heap=[Sea2.Prototype.JohnTradeLog]::BeginNewGame().State()
$old=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($state,$heap)
$quote=[Sea2.Prototype.JohnPostedQuote]::new([IO.File]::ReadAllBytes($r+'john-posted-quote-catalog.bytes'))
function Flow { return [Sea2.Prototype.JohnBuyFlow]::new($old,$quote) }
function PriceYes($f){$f.ChooseGoods();if($f.MarketWaitKey(32)){throw 'Space skipped wait'};[void]$f.MarketWaitKey(27);$f.CompletePriceChoice([Sea2.Prototype.JohnPriceChoice+Result]::PostedPriceYes)}
$f=Flow
for($i=0;$i-lt4;$i++){[void]$f.MoveGoods(31)};[void]$f.MoveGoods(28)
PriceYes $f
if($f.SourceRow-ne9-or$f.Speaker-ne69-or$f.Market-ne52-or$f.CommentMessage-ne25-or$f.QuotedPrice-ne45){throw 'Real local good/roster/market source'}
$f.CompleteShipTable(0);if($f.QuantityMaximum-ne22){throw 'Local max22'}
[void]$f.QuantityKey(27);if($f.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Quantity){throw 'NumericEsc cancelled'}
[void]$f.QuantityKey(50);[void]$f.QuantityKey(51);[void]$f.QuantityKey(13)
if($f.QuantityValue-ne0-or![object]::ReferenceEquals($old,$f.Snapshot)){throw 'Invalid23 published or clamped'}
[void]$f.QuantityKey(49);[void]$f.QuantityKey(13)
if($f.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or$f.Selection-ne0){throw 'Positive purchase must rebuild goods'}
$one=$f.Snapshot;$a=$one.State();$l=$one.TradeLogState()
if(($a[0x12ae]+256*$a[0x12af])-ne955-or$a[0x52ea]-ne16-or$l[2]-ne16-or$l[8]-ne45){throw 'First transaction'}
PriceYes $f;$f.CompleteShipTable(0);[void]$f.QuantityKey(49);[void]$f.QuantityKey(13)
$a=$f.Snapshot.State();$l=$f.Snapshot.TradeLogState()
if(($a[0x12ae]+256*$a[0x12af])-ne919-or$a[0x52ea]-ne16-or$a[0x52eb]-ne11-or$l[2]-ne16-or$l[18]-ne11-or$l[24]-ne36){throw 'Repeat goods lost old cargo/log or used stale price'}
# Restored TABLE FFFF / numeric0 return to same economic owner; price No is not cancel.
$c=Flow;PriceYes $c;$c.CompleteShipTable(65535)
if($c.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or![object]::ReferenceEquals($old,$c.Snapshot)){throw 'Ship cancel owner'}
PriceYes $c;$c.CompleteShipTable(0);[void]$c.QuantityKey(48);[void]$c.QuantityKey(13)
if(![object]::ReferenceEquals($old,$c.Snapshot)){throw 'Quantity0 owner'}
$c.CancelGoods();if($c.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Closed){throw 'Goods Esc not closed'}
$c=Flow;$c.ChooseGoods();[void]$c.MarketWaitKey(48);$c.CompletePriceChoice([Sea2.Prototype.JohnPriceChoice+Result]::HagglingPending)
if($c.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingPending-or![object]::ReferenceEquals($old,$c.Snapshot)){throw 'No must enter haggling without economics'}
$refused=$false;try{$c.CompleteShipTable(0)}catch{$refused=$true};if(!$refused){throw 'Haggling bypass to ship'}
# Staged failure remains in Quantity and retries exactly once; old immutable owner intact.
$c=Flow;PriceYes $c;$c.CompleteShipTable(0);[void]$c.QuantityKey(49)
$m=[Sea2.Prototype.JohnBuyFlow].GetMethod('QuantityKey',[Reflection.BindingFlags]'Instance,NonPublic');$fail=[Action]{throw 'AFTER_BOTH_STAGED'};$caught=$false
try{[void]$m.Invoke($c,[object[]]@(13,$fail))}catch{$caught=$_.Exception.ToString().Contains('AFTER_BOTH_STAGED')}
if(!$caught-or$c.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Quantity-or![object]::ReferenceEquals($old,$c.Snapshot)){throw 'Fault half published'}
if($c.QuantityKey(50)){throw 'Digit accepted after stagedfailure'};[void]$c.QuantityKey(13)
$l=$c.Snapshot.TradeLogState();if($l[2]-ne11-or$l[16]-ne255){throw 'Retry duplicate log'}
$a=$old.State();$l=$old.TradeLogState();for($i=0;$i-lt65536;$i++){if($a[$i]-ne$state[$i]){throw "OldDS$i"}};for($i=0;$i-lt768;$i++){if($l[$i]-ne255){throw "Oldlog$i"}}
# Quote bytes cannot mutate the owner; comment thresholds are raw source market boundaries.
$c=Flow;$c.ChooseGoods();$raw=$c.QuoteBytes;$raw[0]=0;if($c.QuoteBytes[0]-ne0x96){throw 'Quote bytes leaked owner'}
foreach($market in @(0,40,41,60,61,100)){
 $ds=[byte[]]$state.Clone();$ds[0x6a90]=$market
 $owner=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($ds,$heap);$b=[Sea2.Prototype.JohnBuyFlow]::new($owner,$quote);$b.ChooseGoods()
 $message=24;if($market-le40){$message=23}elseif($market-le60){$message=25}
 if($b.Market-ne$market-or$b.CommentMessage-ne$message){throw "Source comment threshold$market"}
}
# Source25 24BC9 rechecks24399 BEFORE24917: spending last money cannot reopen goods.
$ds=[byte[]]$state.Clone();$ds[0x12ae]=36;$ds[0x12af]=0
$owner=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($ds,$heap);$b=[Sea2.Prototype.JohnBuyFlow]::new($owner,$quote)
PriceYes $b;$b.CompleteShipTable(0);[void]$b.QuantityKey(49);[void]$b.QuantityKey(13)
if($b.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::BlockMessagePending-or$b.BlockMessage-ne28-or$b.Snapshot.State()[0x12ae]-ne0-or$b.Snapshot.TradeLogState()[2]-ne11){throw 'Last-money trade must publish thenMESSAGE1C not reopen'}
# Source24917 retains original list: local market crossing90 must NOT silently remove row9.
$ds=[byte[]]$state.Clone();$ds[0x12ae]=16;$ds[0x12af]=39;$ds[0x6a90]=89
$owner=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($ds,$heap);$b=[Sea2.Prototype.JohnBuyFlow]::new($owner,$quote)
for($i=0;$i-lt4;$i++){[void]$b.MoveGoods(31)};[void]$b.MoveGoods(28)
PriceYes $b;$b.CompleteShipTable(0);[void]$b.QuantityKey(50);[void]$b.QuantityKey(49);[void]$b.QuantityKey(13)
if($b.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::ReentryPending-or$b.Snapshot.State()[0x52ea]-ne16-or$b.Snapshot.State()[0x52e0]-ne21){throw 'Changed local list silently refiltered or lost committed trade'}
# AFTER economic publication a redraw/reentry fault must expose committed DS+log,
# never stale money/Quantity or accept another Enter; redraw retry cannot append.
$c=Flow;PriceYes $c;$c.CompleteShipTable(0);[void]$c.QuantityKey(49)
$hook=[Sea2.Prototype.JohnBuyFlow].GetProperty('BeforeReentry',[Reflection.BindingFlags]'Instance,NonPublic')
$hook.SetValue($c,[Action]{throw 'AFTER_PUBLICATION_BEFORE_REENTRY'},$null);$caught=$false
try{[void]$c.QuantityKey(13)}catch{$caught=$_.Exception.ToString().Contains('AFTER_PUBLICATION_BEFORE_REENTRY')}
if(!$caught-or$c.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::ReentryPending-or[object]::ReferenceEquals($old,$c.Snapshot)){throw 'Postpublication failure hid committed snapshot'}
$committed=$c.Snapshot;$bytes=$committed.State();$journal=$committed.TradeLogState()
if(($bytes[0x12ae]+256*$bytes[0x12af])-ne964-or$journal[2]-ne11-or$journal[16]-ne255){throw 'Postpublication economic owner'}
$refused=$false;try{[void]$c.QuantityKey(13)}catch{$refused=$true};if(!$refused){throw 'Postpublication accepted duplicate Enter'}
$hook.SetValue($c,$null,$null);$c.ResumeReentry()
if($c.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or![object]::ReferenceEquals($committed,$c.Snapshot)){throw 'Redraw retry republished economics'}
# A public post-intro caller cannot bypass actual source admission with arbitraryDS.
foreach($mode in @(0,1)){
 $ds=[byte[]]$state.Clone()
 if($mode-eq0){for($i=0;$i-lt4;$i++){$ds[0x12ae+$i]=0}}else{for($i=0;$i-lt10;$i++){$ds[0x2e76+0x2b+9*$i+8]=32}}
 $owner=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($ds,$heap);$refused=$false
 try{[void][Sea2.Prototype.JohnBuyFlow]::new($owner,$quote)}catch{$refused=$true};if(!$refused){throw "Initial admission bypass$mode"}
}
Write-Output 'PASS postpublication-reentry fault/committedmoney964+singlelog/no duplicate Enter/resume sameowner/2initialadmissionguards'
Write-Output 'PASS bounded whole BuyFlow goods10/local16price45/DSspeaker69/market52/147ABEsc0/NoHaggling/TABLEcancel/quantity23restart+Escignored+0sameowner/2sequential buys money919+cargo+2logs/faultretryonce/66304oldbytes; control-model ONLY not normal rendered purchase'
