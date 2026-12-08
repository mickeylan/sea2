$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs,Assets/Scripts/JohnOrdinarySlot1Entry.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-first-trade-event.bytes')
$s=New-Object byte[] 65536
[Array]::Copy($bank,8,$s,0xca4,32117)
$s[0xcae]=0;$s[0xcd6]=0x23;$s[0xc2ce]=0xb6;$s[0xc2cf]=0x12;$s[0xc2d4]=0x76;$s[0xc2d5]=0x2e;$s[0xc2dc]=0x80;$s[0xc2dd]=0x6a
$before=$s.Clone()
# Prior zero-only expectation was narrower than the source: 788F:789D returns
# immediately for actual actor flags60. Preserve both real pointers, show11 not12.
$natural=New-Object Sea2.Prototype.JohnOrdinarySlot1Entry($bank,$s,24);$n=$natural.State()
if(!$natural.PortraitGreeting-or$n[0xaeec]-ne0xde-or$n[0xaeed]-ne0x2b-or$n[0xaeee]-ne0xf1-or$n[0xaeef]-ne0x2b){throw 'Natural nonzero qualifier pair must select greeting11'}
for($i=0;$i-lt65536;$i++){if($s[$i]-ne$before[$i]){throw "Input mutation at $i"}}
# Explicit synthetic no-qualifier fixture ONLY; never used as live career or normalPlayer expectation.
for($i=0;$i-lt30;$i++){$s[0x2bde+19*$i+0x12]=$s[0x2bde+19*$i+0x12]-band0xf7}
foreach($flag in 0x23,0x2b){
 $s[0xcd6]=$flag;$e=New-Object Sea2.Prototype.JohnOrdinarySlot1Entry($bank,$s,24);$r=$e.State()
 if($r[0xcd6]-ne$flag-or$r[0xd5c]-ne0-or$r[0xd5d]-ne0-or$r[0xaeec]-ne0-or$r[0xaeee]-ne0){throw 'Wrong conditional stage result'}
 if($e.PublicCursor-ne0x3dd-or$e.JohnCursor-ne0x3cc){throw 'Semantic cursor domain'}
 $r[0xcd6]=0;if($e.State()[0xcd6]-ne$flag){throw 'State getter alias'}
}
foreach($flag in 0,1,0x21){$s[0xcd6]=$flag;$refused=$false;try{$null=New-Object Sea2.Prototype.JohnOrdinarySlot1Entry($bank,$s,24)}catch{$refused=$true};if(!$refused){throw 'Earlier stage falsely admitted'}}
$s[0xcd6]=0x23
foreach($time in 12..23){$refused=$false;try{$null=New-Object Sea2.Prototype.JohnOrdinarySlot1Entry($bank,$s,[byte]$time)}catch{$refused=$true};if(!$refused){throw 'Closed hours admitted'}}
Write-Output 'PASS ordinary entry: actual nonzero2BDE+2BF1 preserved/greeting11/65536 input unchanged; synthetic no-qualifier23+2B/earlystages+closedhours blocked/clone; NOT actualPlayer certification'
