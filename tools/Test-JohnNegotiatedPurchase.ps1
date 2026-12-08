$ErrorActionPreference='Stop'
. ./tools/Test-JohnPortMessages.ps1
$state=$snapshot.State();$person=$state[0x12b5];$nation=$state[0x5f54+22*$state[0xcae]+21]-band7
$state[0x12b6+50*$person+49]=[byte]$nation;$state[0x125a+14*$person+13]=0
$owner=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($state,$snapshot.TradeLogState())
function New-BargainView {
 $v=[Sea2.Prototype.JohnBuyPresentation]::new($owner,$load,$rom,24)
 $v.EnablePortMessages($text,$glyph);$v.EnableSimpleHaggling();$v.Open($base)
 foreach($key in @(13,27,27)){[void]$v.Key($key)}
 $v.ContinueHagglingControls();return $v
}
$v=New-BargainView
foreach($key in @(51,52,13)){[void]$v.Key($key)}
if($v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingResponse-or$v.Flow.HagglingResponseMessage-ne11-or$v.GenericPollRequired){throw 'Offer34 must MSG0B/requote'}
$want=$v.Canvas;$quote.DrawPortText($want,$port.Format(11),$glyph,24,$ascii);AssertPresentationPixels $want $v.Canvas
if($v.Key(32)){throw 'ResponseSpace'}
[void]$v.Key(27)
if($v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingOffer-or$v.Flow.OfferValue-ne0-or$v.Flow.OfferMaximum-ne36){throw 'MSG0B did not restart zero max36'}
foreach($key in @(51,53,13)){[void]$v.Key($key)}
if($v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingResponse-or$v.Flow.HagglingResponseMessage-ne10-or![object]::ReferenceEquals($owner,$v.Flow.Snapshot)){throw '35 accepted must not buy yet'}
$want=$v.Canvas;$quote.DrawPortText($want,$port.Format(10),$glyph,24,$ascii);AssertPresentationPixels $want $v.Canvas
[void]$v.Key(13)
if($v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::ShipTable-or$v.GenericPollRequired-or$v.Flow.QuotedPrice-ne35){throw 'Agreedprice not passed to unrenderedTABLE'}
$want=$v.Canvas;[void]$quote.Draw($want,11,35,24,$ascii);AssertPresentationPixels $want $v.Canvas
$v.ContinuePostedControls();[void]$v.Key(13)
if($v.Flow.QuantityMaximum-ne28){throw 'Negotiated affordability not1000/35=28'}
[void]$v.Key(49);[void]$v.Key(13)
$after=$v.Flow.Snapshot.State();$journal=$v.Flow.Snapshot.TradeLogState()
if(($after[0x12ae]+256*$after[0x12af])-ne965-or$journal[8]-ne35-or$journal[2]-ne11-or$journal[10]-ne1-or$journal[16]-ne255-or$v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods){throw 'Negotiated35 price lost in money/cargo/log/reentry'}
# Negotiated price is NOT published until quantity, and cancel remains sameowner.
foreach($zero in @($false,$true)){
 $v=New-BargainView;foreach($key in @(51,53,13,27)){[void]$v.Key($key)}
 $v.ContinuePostedControls()
 if($zero){[void]$v.Key(13);[void]$v.Key(13)}else{[void]$v.Key(27)}
 if(![object]::ReferenceEquals($owner,$v.Flow.Snapshot)-or$v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods){throw 'Negotiationcancel/qty0 changedowner'}
}
Write-Output 'PASS negotiatedactualwidgets MSG6/offer34->MSG0B/restart0/offer35->MSG0A/wait->MESSAGE96(noYesNo)->TABLE/max28/qty1money965/cargo11/singlelogprice35; 921600pixels/sameowneruntilquantity/TABLEcancel+qty0identity; component NOT normalcareer/lowcounter353-354certification'
