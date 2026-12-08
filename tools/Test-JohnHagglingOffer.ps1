$ErrorActionPreference='Stop'
. ./tools/Test-JohnBuyFlow.ps1
function OfferFlow {
 $b=Flow;$b.ChooseGoods();[void]$b.MarketWaitKey(13);$b.CompletePriceChoice([Sea2.Prototype.JohnPriceChoice+Result]::HagglingPending);$b.BeginHagglingOffer();return $b
}
$b=OfferFlow
if($b.OfferValue-ne0-or$b.OfferMaximum-ne36){throw 'Offer initial/max'}
foreach($k in @(0,27,32)){if($b.OfferKey($k)){throw 'Ignored key consumed'}}
if($b.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingOffer){throw 'Esc falsely cancelled'}
[void]$b.OfferKey(49);$caught=$false;try{[void]$b.OfferKey(13)}catch{$caught=$_.Exception.ToString().Contains('Positive haggling')}
if(!$caught-or$b.OfferValue-ne1-or![object]::ReferenceEquals($old,$b.Snapshot)){throw 'Positive offer guessed/confirmed/changed owner'}
[void]$b.OfferKey(62);[void]$b.OfferKey(13)
if($b.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or![object]::ReferenceEquals($old,$b.Snapshot)){throw 'Zero offer must reenter sameowner goods'}
$b=OfferFlow;[void]$b.OfferKey(51);[void]$b.OfferKey(55);[void]$b.OfferKey(13)
if($b.OfferValue-ne0){throw 'Above max must restart0'}
[void]$b.OfferKey(13)
if($b.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods){throw 'Restart thenzero failed'}
$b=OfferFlow;[void]$b.OfferKey(49);[void]$b.OfferKey(44);[void]$b.OfferKey(13)
if($b.OfferValue-ne0){throw 'Negative offer failedrestart'}
[void]$b.OfferKey(13)
$a=$b.Snapshot.State();$l=$b.Snapshot.TradeLogState();for($i=0;$i-lt65536;$i++){if($a[$i]-ne$state[$i]){throw "OfferDS$i"}};for($i=0;$i-lt768;$i++){if($l[$i]-ne$heap[$i]){throw "OfferLog$i"}}
Write-Output 'PASS bounded offer initial0/max36/EscSpaceNULignored/positiveEnterrefusedBEFOREconfirmation/clear0Entergoods/range37+negative restart0/66304DSlogunchanged; NO negotiated purchase/response/RNG claim'
