$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnTradeSpeaker.cs,Assets/Scripts/JohnMarketComment.cs
$s=$d.State();$before=[byte[]]$s.Clone();$person=[Sea2.Prototype.JohnTradeSpeaker]::Select($s)
# This is the retained07..11 fixture, not forced roster/speaker admission.
if($person-ne69){throw "Current real event roster selected $person not69"}
for($i=0;$i-lt65536;$i++){if($s[$i]-ne$before[$i]){throw 'Selector wrote DS'}}
$canvas=New-Object byte[] 307200
$view=[Sea2.Prototype.JohnMarketComment]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-market-comment.bytes'))
$view.OpenFromRoster($canvas,$s,52)
if(!$view.Waiting-or!$view.CompleteWait($canvas,13)){throw 'Real DS roster to comment wait failed'}
for($i=0;$i-lt307200;$i++){if($canvas[$i]-ne0){throw "Real roster comment restore$i"}}
for($i=0;$i-lt65536;$i++){if($s[$i]-ne$before[$i]){throw 'Roster comment wrote DS'}}
function EmptyRoster { $a=New-Object byte[] 65536;for($j=0;$j-lt30;$j++){$a[0x2e1b+$j]=255};return ,$a }
$a=EmptyRoster
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne255){throw 'Empty fallback notFF'}
$a[0x2e1b]=8;$a[0x2e1c]=9
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne9){throw 'LastnonFF fallback'}
$a[0x2e1b]=9;$a[0x2e1c]=8
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne8){throw 'Fallback order'}
$a=EmptyRoster;$a[0x2e1b]=69;$a[0x2e1c]=8;$a[0x12b6+50*69+0x2e]=6;$a[0x12b6+50*8+0x2e]=4
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne8){throw 'Higher priority must beat69'}
$a[0x12b6+50*8+0x2e]=6
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne69){throw 'Same duty first roster wins'}
$a=EmptyRoster;$a[0x2e39]=69
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne255){throw '31st roster incorrectly scanned'}
# 9010 does not import7F06 index<120 portrait guard.
$a[0x2e1b]=200;$a[0x12b6+50*200+0x2e]=4
if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne200){throw 'Portrait guard wrongly used for selector'}
foreach($duty in @(4,3,5,2,6)){
 $a=EmptyRoster;$a[0x2e1b]=8;$a[0x2e1c]=9;$a[0x12b6+50*9+0x2e]=$duty
 if([Sea2.Prototype.JohnTradeSpeaker]::Select($a)-ne9){throw "Missing duty$duty"}
}
Write-Output 'PASS source9076/9010 actual07..11DS selects69 without forcedroster/65536unchangedbytes/5duties/firstsamepriority/lastnonFF/emptyFF/30only/index200notfiltered; NOT fullroster portrait/render or normalpurchase'
