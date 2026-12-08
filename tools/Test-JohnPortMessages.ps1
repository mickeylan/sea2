$ErrorActionPreference='Stop'
. ./tools/Test-JohnBuyPresentation.ps1 -WindowsDefault
Add-Type -Path Assets/Scripts/JohnPortMessages.cs
$port=[Sea2.Prototype.JohnPortMessages]::new($load.Invoke('john-port-messages.bytes'))
if(([BitConverter]::ToString($port.Format(10))).Replace('-','').ToLowerInvariant()-ne'949081399ff299509f719ab5a6a3a9e394a894378134'){throw 'Exact MESSAGE0A bytes'}
foreach($id in @(10,11,21,26,27,28)){if($port.Format($id).Length-eq0){throw 'Missing plain message'}}
foreach($value in @(0,1,32767,32768,65535)){
 $raw=$port.Format(12,[UInt16]$value);$wanted=$value;if($value-ge32768){$wanted=$value-65536}
 if(![Text.Encoding]::ASCII.GetString($raw).Contains($wanted.ToString([Globalization.CultureInfo]::InvariantCulture))){throw 'Source signed%d'}
 foreach($id in @(0x353,0x354)){
  $raw=$port.Format($id,[UInt16]$value)
  if(![Text.Encoding]::ASCII.GetString($raw).Contains($value.ToString([Globalization.CultureInfo]::InvariantCulture))){throw 'Source unsigned%u'}
 }
}
$bad=$false;$corrupt=$load.Invoke('john-port-messages.bytes');$corrupt[20]=$corrupt[20]-bxor1
try{[void][Sea2.Prototype.JohnPortMessages]::new($corrupt)}catch{$bad=$true};if(!$bad){throw 'Corrupt source bank accepted'}
# A legitimate supported purchase exhausts money. No eligibility/crew/story forcing.
# This is a component fixture, NOT a new normalcareer/OSscreen claim.
$small=$d.State();$small[0xcae]=0;$small[0x12ae]=36;$small[0x12af]=0;$small[0x12b0]=0;$small[0x12b1]=0
$initial=[Sea2.Prototype.JohnPostedPurchaseSnapshot]::new($small,[Sea2.Prototype.JohnTradeLog]::BeginNewGame().State())
$blocked=[Sea2.Prototype.JohnBuyPresentation]::new($initial,$load,$rom,24)
$text=[Func[int,byte[]]]{param($id)return ,$port.Format($id)}
$glyph=[Func[int,byte[]]]{param($code)return ,$port.Glyph($code)}
$blocked.EnablePortMessages($text,$glyph);$blocked.Open($base)
foreach($key in @(13,13,13)){[void]$blocked.Key($key)}
$want=$blocked.Canvas
$quote.DrawQuantityPrompt($want,24)
[Sea2.Prototype.JohnMoneyDisplay]::Draw($want,0,$moneyGlyph)
$quote.DrawPortText($want,$port.Format(28),$glyph,24,$ascii)
$blocked.ContinuePostedControls();[void]$blocked.Key(13);[void]$blocked.Key(49);[void]$blocked.Key(13)
if($blocked.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::BlockMessagePending-or$blocked.Flow.BlockMessage-ne28-or$blocked.GenericPollRequired){throw 'Money0 must visibleMESSAGE1C not genericpoll'}
AssertPresentationPixels $want $blocked.Canvas
$committed=$blocked.Flow.Snapshot;$bytes=$committed.State();$journal=$committed.TradeLogState()
if($bytes[0x12ae]-ne0-or$bytes[0x52ea]-ne11-or$bytes[0x52e0]-ne1-or$journal[2]-ne11-or$journal[8]-ne36-or$journal[16]-ne255){throw 'Money0 singlepurchase/log lost'}
if($blocked.Key(32)){throw 'Space skipped sourcewait'};AssertPresentationPixels $want $blocked.Canvas
if(!$blocked.Key(27)-or$blocked.Flow.Stage-ne[Sea2.Prototype.JohnBuyFlowStage]::Closed-or![object]::ReferenceEquals($committed,$blocked.Flow.Snapshot)){throw 'BlockwaitEsc not closed/sameowner'}
$want=[byte[]]$base.Clone();[Sea2.Prototype.JohnMoneyDisplay]::Draw($want,0,$moneyGlyph);AssertPresentationPixels $want $blocked.Canvas
if($blocked.Key(13)){throw 'Closed block allowed duplicate purchase'}
Write-Output 'PASS port9messages/51sourcePATglyphs/fixedSHA/signed%d+unsigned%u/corruptrefusal; renderedactualmoney36to0purchase->MESSAGE1C/Spaceignore/Escclose+restore/921600pixels/singlelog/samecommittedowner/noGenericPoll; component ONLY not normalPlayer money0certification'
