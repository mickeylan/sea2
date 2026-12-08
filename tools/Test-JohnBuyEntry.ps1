$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnBuyEntry.cs
$s=$d.State();$s[0xcae]=0;$count=0
foreach($key in @(13,27,48)){
 $buy=[Sea2.Prototype.JohnBuyEntry]::new($s)
 if($buy.Message-ne0x2fb-or!$buy.WaitingIntro-or$buy.GoodsPending){throw 'Real post11 buy entry'}
 if($buy.AdvanceIntro(32)-or!$buy.WaitingIntro){throw 'Space must not advance'}
 if(!$buy.AdvanceIntro($key)-or$buy.WaitingIntro-or!$buy.GoodsPending-or$buy.AdvanceIntro($key)){throw '147AB wait consumes once, Esc is advance'}
 $actual=$buy.State();for($i=0;$i-lt65536;$i++){if($actual[$i]-ne$s[$i]){throw "Buy intro wrote DS$i"};$count++}
}
# Every eligible flag is read, never forced; refusal must leave input unchanged.
$none=[byte[]]$s.Clone();for($i=0;$i-lt10;$i++){$none[0x2e76+0x2b+9*$i+8]=32}
$failed=$false;try{[void][Sea2.Prototype.JohnBuyEntry]::new($none)}catch{$failed=$_.Exception.Message.Contains('eligible')};if(!$failed){throw 'No actual eligible gate'}
$poor=[byte[]]$s.Clone();for($i=0;$i-lt4;$i++){$poor[0x12ae+$i]=0}
$failed=$false;try{[void][Sea2.Prototype.JohnBuyEntry]::new($poor)}catch{$failed=$_.Exception.Message.Contains('001C')};if(!$failed){throw 'Money0 source001C gate'}
$special=[byte[]]$s.Clone();$special[0x2e57+19]=35
if([Sea2.Prototype.JohnBuyEntry]::new($special).Message-ne0x2fa){throw 'Privilege intro source02FA'}
Write-Output "PASS normal buyentry $count unchanged DS bytes/real eligible gate/money0 gate/02FB+02FA/EnterEsc0 one wait/Space ignored; goods pending, no transaction or extra RNG"
