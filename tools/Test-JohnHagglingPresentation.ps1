$ErrorActionPreference='Stop'
. ./tools/Test-JohnBuyPresentation.ps1 -WindowsDefault
$v=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$v.Open($base)
[void]$v.Key(13);[void]$v.Key(13);[void]$v.Key(27)
if($v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingPending){throw 'PriceEsc must haggling not cancel'}
$e=$v.Canvas;$quote.LoadHagglingPrompt($load.Invoke('john-haggling-prompt.bytes'));$quote.DrawHagglingPrompt($e,24);$under=[byte[]]$e.Clone()
$q=[Sea2.Prototype.JohnQuantityScreen]::new($load.Invoke('john-quantity-screen.bytes'));$q.DrawValue($e,0,36,$rom)
$v.ContinueHagglingControls();AssertPresentationPixels $e $v.Canvas
if($v.GenericPollRequired-or$v.Flow.OfferMaximum-ne36){throw 'Offer poll/max'}
if($v.Key(27)-or$v.Key(32)){throw 'Offer Esc/Space falselycancelled'};AssertPresentationPixels $e $v.Canvas
[void]$v.Key(49);$q.DrawValue($e,1,36,$rom);AssertPresentationPixels $e $v.Canvas
$caught=$false;try{[void]$v.Key(13)}catch{$caught=$_.Exception.ToString().Contains('Positive haggling')}
if(!$caught-or$v.Flow.OfferValue-ne1-or![object]::ReferenceEquals($snapshot,$v.Flow.Snapshot)){throw 'Unsupportedpositive offer changed owner/input'};AssertPresentationPixels $e $v.Canvas
[void]$v.Key(62);[void]$v.Key(13);$goods.Draw($under,[Sea2.Prototype.JohnGoodsGrid]::new($s),$rom);AssertPresentationPixels $under $v.Canvas
if($v.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or!$v.GenericPollRequired-or![object]::ReferenceEquals($snapshot,$v.Flow.Snapshot)){throw 'Zero return goods/sameowner/poll'}
[void]$v.Key(27);AssertPresentationPixels $base $v.Canvas
Write-Output 'PASS rendered PriceEsc->MESSAGE6+originalnumeric0/max36/noC7/noGenericRNG/positiveofferrefusalunchanged/clear0Entergoods/6fullframes1843200pixels/sameDS+logowner; boundedzeroONLY not negotiated purchase'
