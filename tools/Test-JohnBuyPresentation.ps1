param([switch]$WindowsDefault)
$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnMoneyDisplay.cs,Assets/Scripts/JohnShipTableFrame.cs,Assets/Scripts/JohnShipTableScreen.cs,Assets/Scripts/JohnQuantityScreen.cs,Assets/Scripts/JohnBuyPresentation.cs,Assets/Scripts/JohnBuyFlow.cs,Assets/Scripts/JohnBuyEntry.cs,Assets/Scripts/JohnGoodsScreen.cs,Assets/Scripts/JohnGoodsGrid.cs,Assets/Scripts/JohnMarketComment.cs,Assets/Scripts/JohnTradeSpeaker.cs,Assets/Scripts/JohnPostedQuoteScreen.cs,Assets/Scripts/JohnPostedQuote.cs,Assets/Scripts/JohnPostedQuoteCursor.cs,Assets/Scripts/JohnPostedBuyController.cs,Assets/Scripts/JohnPostedPurchaseSnapshot.cs,Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnTradeLog.cs,Assets/Scripts/JohnQuantityInput.cs,Assets/Scripts/JohnPriceChoice.cs
$load=[Func[string,byte[]]]{param($file) return ,([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/'+$file))}
# Deliberately synthetic test-only provider. Never installed in normal Player.
$rom=[Func[int,byte[]]]{param($code) $glyph=New-Object byte[] 8;for($i=0;$i-lt8;$i++){$glyph[$i]=($code+19*$i)-band255};return ,$glyph}
$fontMode='syntheticASCII test ONLY'
if($WindowsDefault){
 Add-Type -Path Assets/Scripts/JohnWindowsAsciiFallback.cs
 $fallback=[Sea2.Prototype.JohnWindowsAsciiFallback]::new($load.Invoke('windows-ascii-fallback.bytes'))
 $rom=[Func[int,byte[]]]{param($code) return ,$fallback.Glyph($code)}
 $fontMode='user-authorized WindowsDefault compatibility ASCII NOT originalROM'
}
$s=$d.State();$s[0xcae]=0;$log=[Sea2.Prototype.JohnTradeLog]::BeginNewGame().State();$snapshot=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($s,$log)
$base=New-Object byte[] 307200;for($i=0;$i-lt307200;$i++){$base[$i]=($i*7)-band15};$expected=[byte[]]$base.Clone()
$view=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$view.Open($base)
$goods=[Sea2.Prototype.JohnGoodsScreen]::new($load.Invoke('john-goods-grid.bytes'),$load.Invoke('john-dialogue-ui.bytes'));$grid=[Sea2.Prototype.JohnGoodsGrid]::new($s)
$comparisons=[Collections.Generic.List[int]]::new()
function AssertPresentationPixels($wanted,$actual){for($j=0;$j-lt307200;$j++){if($wanted[$j]-ne$actual[$j]){throw "Presentation palette$j"}};$comparisons.Add(307200)}
$goods.Draw($expected,$grid,$rom);AssertPresentationPixels $expected $view.Canvas
foreach($key in @(31,31,31,31,28)){
 [void]$grid.Move($key);$goods.Draw($expected,$grid,$rom)
 if(!$view.GenericPollRequired-or!$view.Key($key)){throw 'Goods poll/input'};AssertPresentationPixels $expected $view.Canvas
}
if($view.Flow.Selection-ne9){throw 'No tenth good navigation'}
$comment=[Sea2.Prototype.JohnMarketComment]::new($load.Invoke('john-dialogue-ui.bytes'),$load.Invoke('john-market-comment.bytes'));$comment.LoadMarketVariants($load.Invoke('john-market-variants.bytes'))
$comment.OpenMarketFromRoster($expected,$s,52);if(!$view.Key(13)-or$view.GenericPollRequired){throw 'Market wait must not genericpoll'};AssertPresentationPixels $expected $view.Canvas
if($view.Key(32)){throw 'Space skipped market wait'};AssertPresentationPixels $expected $view.Canvas
[void]$comment.CompleteWait($expected,27)
$quote=[Sea2.Prototype.JohnPostedQuoteScreen]::new($load.Invoke('john-dialogue-ui.bytes'),$load.Invoke('john-posted-quote-catalog.bytes'))
$ascii=[Func[byte,byte[]]]{param($code)return ,$rom.Invoke($code)};$cursor=$quote.Draw($expected,16,45,24,$ascii)
$choice=[Sea2.Prototype.JohnPriceChoice]::new($load.Invoke('john-price-choice.bytes'));$choice.Open($expected,639,399,32,56,$cursor.XByte,$cursor.Y)
# Original FEA:4853 compares8A20 left with actual8A1A cursorX; nonleft adds24.
if($cursor.XByte-eq32-or$choice.LogicalY-ne$cursor.Y+24){throw 'Source quote non-left cursor must put confirmation on next line'}
if(!$view.Key(27)-or!$view.GenericPollRequired){throw 'Market Esc must advance into price choice'};AssertPresentationPixels $expected $view.Canvas
[void]$choice.Key($expected,28);if(!$view.Key(28)){throw 'Price right'};AssertPresentationPixels $expected $view.Canvas
[void]$choice.Key($expected,13);if(!$view.Key(13)-or$view.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::HagglingPending){throw 'Price No must haggling'};AssertPresentationPixels $expected $view.Canvas
if($view.Key(13)){throw 'Haggling bypass'}
# Yes is a separate real popup route, never an automatic transaction.
$yes=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$yes.Open($base);[void]$yes.Key(13);[void]$yes.Key(13);[void]$yes.Key(13)
if($yes.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::ShipTable-or![object]::ReferenceEquals($snapshot,$yes.Flow.Snapshot)){throw 'Yes skipped ship table or changed economics'}
if($yes.Key(13)){throw 'Unrendered ship table autoaccepted'}
$cancel=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$cancel.Open($base);[void]$cancel.Key(27);AssertPresentationPixels $base $cancel.Canvas
if($cancel.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Closed){throw 'Goods Esc must close'}
$bad=$false;try{[void][Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$null,24)}catch{$bad=$true};if(!$bad){throw 'Missing originalROM accepted'}
$bytes=$snapshot.State();$journal=$snapshot.TradeLogState();for($i=0;$i-lt65536;$i++){if($bytes[$i]-ne$s[$i]){throw "Presentation DS$i"}};for($i=0;$i-lt768;$i++){if($journal[$i]-ne255){throw "Presentation log$i"}}
# Explicit next-frame ship opening prevents reusing the Yes key as a ship key.
$expected=$yes.Canvas;$ship=[Sea2.Prototype.JohnShipTableScreen]::new($load.Invoke('john-dialogue-ui.bytes'),$load.Invoke('john-shiptable-text.bytes'));$ship.Open($expected,$s,$rom)
$yes.ContinuePostedControls();if(!$yes.GenericPollRequired){throw 'TABLE generic poll'};AssertPresentationPixels $expected $yes.Canvas
$mapped=0;[void]$ship.Choose($expected,13,[ref]$mapped)
$quote.LoadQuantityPrompt($load.Invoke('john-quantity-prompt.bytes'));$quote.DrawQuantityPrompt($expected,24);$underQuantity=[byte[]]$expected.Clone()
$numeric=[Sea2.Prototype.JohnQuantityScreen]::new($load.Invoke('john-quantity-screen.bytes'));$numeric.DrawValue($expected,0,27,$rom)
if(!$yes.Key(13)-or$yes.GenericPollRequired-or$yes.Flow.QuantityMaximum-ne27){throw 'Ship -> MESSAGE9 -> quantity no C7/RNG'};AssertPresentationPixels $expected $yes.Canvas
if($yes.Key(27)){throw 'Numeric Esc must not cancel'}
$numeric.DrawValue($expected,1,27,$rom);if(!$yes.Key(49)){throw 'Numeric digit1'};AssertPresentationPixels $expected $yes.Canvas
if(!$yes.Key(13)-or$yes.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods){throw 'Quantity confirmed must commit and render goods'}
$after=$yes.Flow.Snapshot.State();$journal=$yes.Flow.Snapshot.TradeLogState()
if(($after[0x12ae]+256*$after[0x12af])-ne964-or$after[0x52ea]-ne11-or$after[0x52e0]-ne1-or$journal[2]-ne11-or$journal[8]-ne36-or$journal[16]-ne255){throw 'Rendered purchase DS+log exact once'}
$moneyGlyph=[Func[byte,byte[]]]{param($code) return ,$rom.Invoke($code)}
$expected=[byte[]]$underQuantity.Clone();[Sea2.Prototype.JohnMoneyDisplay]::Draw($expected,964,$moneyGlyph);$goods.Draw($expected,[Sea2.Prototype.JohnGoodsGrid]::new($after),$rom);AssertPresentationPixels $expected $yes.Canvas
if($comparisons.Count-ne16){throw "Expected16fullframecomparisons got=$($comparisons.Count)"};$count=307200*$comparisons.Count
# Repeated rendered purchase keeps the same career journal rather than recreatingFF.
foreach($key in @(31,31,31,31,28,13,27,13)){[void]$yes.Key($key)}
$yes.ContinuePostedControls();[void]$yes.Key(13)
if($yes.Flow.QuantityMaximum-ne21){throw 'Repeat local max21 must use newmoney964'}
[void]$yes.Key(49);[void]$yes.Key(13);$after=$yes.Flow.Snapshot.State();$journal=$yes.Flow.Snapshot.TradeLogState()
if(($after[0x12ae]+256*$after[0x12af])-ne919-or$after[0x52ea]-ne11-or$after[0x52eb]-ne16-or$journal[2]-ne11-or$journal[18]-ne16-or$journal[24]-ne45-or$journal[32]-ne255){throw 'Rendered repeat purchase resetlog/cargo/money'}
# TABLEcancel and quantity0 are explicit nontransactions, not haggling.
foreach($zero in @($false,$true)){
 $z=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$z.Open($base);[void]$z.Key(13);[void]$z.Key(27);[void]$z.Key(13);$z.ContinuePostedControls()
 if($zero){[void]$z.Key(13);[void]$z.Key(48);[void]$z.Key(13)}else{[void]$z.Key(27)}
 if($z.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or![object]::ReferenceEquals($snapshot,$z.Flow.Snapshot)-or!$z.GenericPollRequired){throw 'Rendered TABLEcancel/quantity0 published or failed redraw'}
}
# Rendered numeric parser boundaries: reject out-of-range by restarting0,
# preserve owner on unsupported operators, then permit legitimate0 return.
$range=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$range.Open($base);[void]$range.Key(13);[void]$range.Key(13);[void]$range.Key(13);$range.ContinuePostedControls();[void]$range.Key(13)
[void]$range.Key(50);[void]$range.Key(56);[void]$range.Key(13)
if($range.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Quantity-or$range.Flow.QuantityValue-ne0-or![object]::ReferenceEquals($snapshot,$range.Flow.Snapshot)){throw 'Rendered out-of-range must restart0, not clamp/commit'}
$expected=[byte[]]$underQuantity.Clone();$numeric.DrawValue($expected,0,27,$rom);AssertPresentationPixels $expected $range.Canvas
$rejected=$false;try{[void]$range.Key(42)}catch{$rejected=$_.ToString().Contains('operator path not covered')};if(!$rejected){throw 'Uncovered numeric operator silently accepted'}
AssertPresentationPixels $expected $range.Canvas
if(!$range.Key(13)-or$range.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or![object]::ReferenceEquals($snapshot,$range.Flow.Snapshot)){throw 'Restarted quantity0 must return unchanged'}
Write-Output 'PASS renderedquantity28above27 restarts0/307200pixels/operatorrefusal307200unchanged/zeroEnterowneridentity'
# Fault AFTER publication must remove numeric overlay and resume redraw only.
$fault=[Sea2.Prototype.JohnBuyPresentation]::new($snapshot,$load,$rom,24);$fault.Open($base);[void]$fault.Key(13);[void]$fault.Key(13);[void]$fault.Key(13);$fault.ContinuePostedControls();[void]$fault.Key(13);[void]$fault.Key(49)
$hook=$fault.Flow.GetType().GetProperty('BeforeReentry',[Reflection.BindingFlags]'Instance,NonPublic');$hook.SetValue($fault.Flow,[Action]{throw 'AFTER_PUBLISH_RENDER_FAULT'},$null)
$thrown=$false;try{[void]$fault.Key(13)}catch{$thrown=$_.ToString().Contains('AFTER_PUBLISH_RENDER_FAULT')};if(!$thrown){throw 'Fault seam did not execute'}
$owner=$fault.Flow.Snapshot
if($fault.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::ReentryPending-or$fault.Key(13)-or$owner.State()[0x12ae]-ne196-or$owner.TradeLogState()[16]-ne255){throw 'Postpublish visible state or duplicate submission'}
$faultRestored=[byte[]]$underQuantity.Clone();[Sea2.Prototype.JohnMoneyDisplay]::Draw($faultRestored,964,$moneyGlyph);AssertPresentationPixels $faultRestored $fault.Canvas
$hook.SetValue($fault.Flow,$null,$null);$fault.ResumeReentry()
if($fault.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods-or![object]::ReferenceEquals($owner,$fault.Flow.Snapshot)){throw 'Presentation resume repurchased'}
$expected=[byte[]]$faultRestored.Clone();$goods.Draw($expected,[Sea2.Prototype.JohnGoodsGrid]::new($owner.State()),$rom);AssertPresentationPixels $expected $fault.Canvas
# A conservative Maximum refusal must not strand an invisible TABLE.
$refused=[byte[]]$s.Clone();$refused[0x52ef]=$refused[0x52ef]-bor128
# Admission's OR scan is distinct from candidate's detail-bit guard.
$refused[0x52f2]=246;$refused[0x52f3]=255;for($i=0x52f4;$i-le0x52f9;$i++){$refused[$i]=0};for($i=0x5308;$i-le0x530c;$i++){$refused[$i]=255};$refused[0x530d]=0
$refusedSnapshot=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($refused,$log)
$t=[Sea2.Prototype.JohnBuyPresentation]::new($refusedSnapshot,$load,$rom,24);$t.Open($base);[void]$t.Key(13);[void]$t.Key(13);[void]$t.Key(13);$t.ContinuePostedControls();$tablePixels=$t.Canvas
$thrown=$false;try{[void]$t.Key(13)}catch{$thrown=$_.ToString().Contains('Ship not admitted')};if(!$thrown){throw 'Expected conservative Maximum refusal'}
if(!$t.GenericPollRequired-or$t.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::ShipTable-or![object]::ReferenceEquals($refusedSnapshot,$t.Flow.Snapshot)){throw 'Admission refusal hid TABLE or published'}
AssertPresentationPixels $tablePixels $t.Canvas
[void]$t.Key(27);if($t.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Goods){throw 'Refused TABLE must still cancel'}
Write-Output 'PASS Maximumrefusal reopens307200TABLE/sameowner/pollable/Escstillcancels'
Write-Output 'PASS postpublicationfault restores307200numericunderlay/rejectsduplicateEnter/ResumeReentry redraws307200samecommittedowner'
Write-Output 'PASS rendered2sequentialpurchases money919/cargo11+16/twologs; TABLEEsc andquantity0sameownerredraw'
Write-Output "PASS explicit renderedTABLE->MESSAGE9(no extra wait)->quantity0/1Enter->snapshotmoney964/cargo11qty1/singlelog->redrawnGoods; numericEscignored/pollowners correct; $fontMode"
Write-Output "PASS rendered-goods->actualroster-marketwait->MESSAGE96->GRAPH0Yes/No: $count composedpalettepixels/5navigationkeys/Spaceignore/Escadvance/goodscancelrestore/YesstopsShipTable/NoHaggling/66304economicbytesunchanged/noROMrefuse; $fontMode; component test not standalone normalPlayer certification"
