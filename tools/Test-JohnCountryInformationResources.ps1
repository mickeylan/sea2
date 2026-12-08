$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnCountryInformationResources.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-country-information.bytes')
$r=New-Object Sea2.Prototype.JohnCountryInformationResources -ArgumentList (,$b)
if($r.CountryRows().Count-ne6-or$r.Message(162).Length-ne16){throw 'Exact rows/message'}
foreach($id in @(162,86,87,163,88,853,89)){if($r.Message($id).Length-eq0){throw 'Missing referenced message'}}
$a=$r.Country(0);$a[0]=0;if($r.Country(0)[0]-ne163){throw 'Country getter clone'}
$rows=$r.CountryRows();$rows[1][0]=0;if($r.Country(1)[0]-ne148){throw 'Rows clone'}
$g=$r.Glyph(0xa3b8);$old=$g[0];$g[0]=$g[0]-bxor255;if($r.Glyph(0xa3b8)[0]-ne$old){throw 'Glyph clone'}
$cases=0
foreach($at in @(0,8,20,2585)){
 $bad=$b.Clone();$bad[$at]=$bad[$at]-bxor1;$refused=$false
 try{New-Object Sea2.Prototype.JohnCountryInformationResources -ArgumentList (,$bad)|Out-Null}catch{$refused=$true}
 if(!$refused){throw "Mutated bank accepted $at"};$cases++
}
foreach($id in @(-1,6,255)){$refused=$false;try{$r.Country($id)|Out-Null}catch{$refused=$true};if(!$refused){throw "Country index$id"}}
$refused=$false;try{$r.Message(1)|Out-Null}catch{$refused=$true};if(!$refused){throw 'Unexported message accepted'}
$formatCases=0
$latin=[Text.Encoding]::GetEncoding(28591)
foreach($left in 0..5){foreach($right in 0..5){
 $args=[byte[][]]@($r.Country($left),$r.Country($right))
 $expected=$latin.GetString($r.Message(88));$pos=$expected.IndexOf('%s');$expected=$expected.Substring(0,$pos)+$latin.GetString($args[0])+$expected.Substring($pos+2);$pos=$expected.IndexOf('%s');$expected=$expected.Substring(0,$pos)+$latin.GetString($args[1])+$expected.Substring($pos+2)
 if($latin.GetString($r.FormatMessage(88,$args))-cne$expected){throw 'MSG58 source argument order'};$formatCases++
}}
foreach($id in @(853,89)){foreach($country in 0..5){$args=[byte[][]]@(,$r.Country($country));$expected=$latin.GetString($r.Message($id)).Replace('%s',$latin.GetString($args[0]));if($latin.GetString($r.FormatMessage($id,$args))-cne$expected){throw 'Country single source argument'};$formatCases++}}
$refused=$false;try{$r.FormatMessage(88,[byte[][]]@($r.Country(0)))|Out-Null}catch{$refused=$true};if(!$refused){throw 'Missing format argument accepted'}
$refused=$false;try{$r.FormatMessage(89,[byte[][]]@(,[byte[]]@(65,0,66)))|Out-Null}catch{$refused=$true};if(!$refused){throw 'NUL argument accepted'}
Write-Output "PASS C# country source bank/sevenmessages/sixrows/three getter clones/$cases mutations/invalidindices/unknownmessage refusal/$formatCases exact source-format cases/argument refusals; resources ONLY"
