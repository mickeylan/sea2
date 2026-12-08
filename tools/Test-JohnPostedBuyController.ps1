$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnTradeLog.cs,Assets/Scripts/JohnPostedPurchaseSnapshot.cs,Assets/Scripts/JohnQuantityInput.cs,Assets/Scripts/JohnPostedBuyController.cs,Assets/Scripts/JohnPriceChoice.cs
$entry=[Sea2.Prototype.JohnTradeEntry]::new([IO.File]::ReadAllBytes($r+'john-first-trade-event.bytes'),$d.State(),24,0)
$state=$entry.State();$heap=[Sea2.Prototype.JohnTradeLog]::BeginNewGame().State()
function Snapshot($ds){return [Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($ds,$heap)}
$old=Snapshot $state
# Original GRAPH0 choice gates entry to postYes caller, never treats No/Esc0 as cancel/Yes.
$choiceBank=[IO.File]::ReadAllBytes($r+'john-price-choice.bytes');$canvas=New-Object byte[] 307200
foreach($key in @(27,48)){$popup=[Sea2.Prototype.JohnPriceChoice]::new($choiceBank);$popup.Open($canvas,0,0,32,56,32,16);[void]$popup.Key($canvas,$key);if($popup.Outcome-ne[Sea2.Prototype.JohnPriceChoice+Result]::HagglingPending){throw 'Esc0 must not enter posted caller'}}
$popup=[Sea2.Prototype.JohnPriceChoice]::new($choiceBank);$popup.Open($canvas,0,0,32,56,32,16);[void]$popup.Key($canvas,28);[void]$popup.Key($canvas,13);if($popup.Outcome-ne[Sea2.Prototype.JohnPriceChoice+Result]::HagglingPending){throw 'No must haggling'}
$popup=[Sea2.Prototype.JohnPriceChoice]::new($choiceBank);$popup.Open($canvas,0,0,32,56,32,16);[void]$popup.Key($canvas,13)
if($popup.Outcome-ne[Sea2.Prototype.JohnPriceChoice+Result]::PostedPriceYes){throw 'Yes branch required before caller'}
$flow=[Sea2.Prototype.JohnPostedBuyController]::new($old,9)
$flow.CompleteShipTable(0)
if($flow.SelectedShip-ne0-or$flow.QuantityMaximum-ne22){throw 'Source538/local max22'}
[void]$flow.QuantityKey(50);[void]$flow.QuantityKey(51);[void]$flow.QuantityKey(13)
if($flow.RangeRestarts-ne1-or$flow.QuantityValue-ne0-or![object]::ReferenceEquals($old,$flow.Snapshot)){throw 'Outofrange must restart without publication'}
[void]$flow.QuantityKey(49);[void]$flow.QuantityKey(13)
if($flow.Stage-ne[Sea2.Prototype.JohnPostedBuyStage]::GoodsPending){throw 'Positive must return goods'}
$got=$flow.Snapshot.State();$log=$flow.Snapshot.TradeLogState()
if(($got[0x12ae]+256*$got[0x12af])-ne955-or$got[0x52ea]-ne16-or$got[0x52e0]-ne1-or$log[2]-ne16-or$log[8]-ne45){throw 'DS+log positive local'}
if($flow.QuantityKey(13)){throw 'Duplicate Enter must not append'}
# FFFF cancel and zeroEnter each retain EXACT owner, not newly empty log.
$cancel=[Sea2.Prototype.JohnPostedBuyController]::new($old,0);$cancel.CompleteShipTable(65535)
if($cancel.Stage-ne[Sea2.Prototype.JohnPostedBuyStage]::GoodsPending-or![object]::ReferenceEquals($old,$cancel.Snapshot)){throw 'FFFF cancel'}
$zero=[Sea2.Prototype.JohnPostedBuyController]::new($old,0);$zero.CompleteShipTable(0);[void]$zero.QuantityKey(48);[void]$zero.QuantityKey(13)
if(![object]::ReferenceEquals($old,$zero.Snapshot)){throw 'ZeroEnter must not publish/log'}
#24340 gate comes AFTER TABLE result; no space or empty slot => re-open TABLE, no quantity/economics.
foreach($mode in @(0,1)){
 $s=[byte[]]$state.Clone()
 if($mode-eq0){$s[0x52d8]=80;$s[0x52d9]=0}else{for($j=0;$j-lt5;$j++){$s[0x52ea+$j]=11}}
 $owner=Snapshot $s;$f=[Sea2.Prototype.JohnPostedBuyController]::new($owner,0);$f.CompleteShipTable(0)
 if($f.Stage-ne[Sea2.Prototype.JohnPostedBuyStage]::ShipTable-or$f.RechooseCount-ne1-or![object]::ReferenceEquals($owner,$f.Snapshot)){throw "Rechoose gate$mode"}
 $f.CompleteShipTable(65535);if(![object]::ReferenceEquals($owner,$f.Snapshot)){throw 'Rechoose cancel changedowner'}
}
# Inject AFTER BOTH DS+log staged. Failure preserves owner/stage and retryEnter publishes once.
$f=[Sea2.Prototype.JohnPostedBuyController]::new($old,0);$f.CompleteShipTable(0);[void]$f.QuantityKey(49)
$method=[Sea2.Prototype.JohnPostedBuyController].GetMethod('QuantityKey',[Reflection.BindingFlags]'Instance,NonPublic')
$fail=[Action]{throw 'AFTER_BOTH_STAGED'};$caught=$false
try{[void]$method.Invoke($f,[object[]]@(13,$fail))}catch{$caught=$_.Exception.ToString().Contains('AFTER_BOTH_STAGED')}
if(!$caught-or![object]::ReferenceEquals($old,$f.Snapshot)-or$f.Stage-ne[Sea2.Prototype.JohnPostedBuyStage]::Quantity){throw 'Fault halfpublished'}
if($f.QuantityKey(50)){throw 'Confirmed failed publish must not accept extra digits'}
[void]$f.QuantityKey(13);$after=$f.Snapshot.State();$afterLog=$f.Snapshot.TradeLogState()
if(($after[0x12ae]+256*$after[0x12af])-ne964-or$afterLog[2]-ne11-or$afterLog[8]-ne36-or$afterLog[16]-ne255){throw 'Retry must publish1 exactly once'}
$oldDs=$old.State();$oldLog=$old.TradeLogState()
for($i=0;$i-lt65536;$i++){if($oldDs[$i]-ne$state[$i]){throw "OldDS$i"}}
for($i=0;$i-lt768;$i++){if($oldLog[$i]-ne255){throw "OldLog$i"}}
Write-Output 'PASS postYes controller: TABLE538 mapping/2gate rechoose/FFFFcancel/zeroowner/local16max22/23restart/1Enter atomicDS+log/faultAFTERbothstaged+retry once/66304oldowner bytes; model-only no normalUI/ROM certification'
