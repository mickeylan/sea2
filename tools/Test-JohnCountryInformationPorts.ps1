$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnCountryInformationResources.cs
$r=New-Object Sea2.Prototype.JohnCountryInformationResources -ArgumentList (,[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-country-information.bytes'))
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-country-information-ports.bytes')
$r.LoadInformationPorts($b)
$ports=@(17,3,61,52,27,59)
$raw=@('ac46ace493c6939c','9351a26ea1ed9c66','ace49499a444','953398b193cb9ad6','97cba580948a','a39c99fba8a6946b')
for($i=0;$i-lt6;$i++){
 $name=$r.InformationPort($ports[$i]);$hex=([BitConverter]::ToString($name)).Replace('-','').ToLowerInvariant();if($hex-cne$raw[$i]){throw 'Exact country+4 location name'}
 for($j=0;$j-lt$name.Length;$j+=2){if($r.Glyph(256*$name[$j]+$name[$j+1]).Length-ne28){throw 'Location PAT coverage'}}
 $name[0]=0;if($r.InformationPort($ports[$i])[0]-eq0){throw 'Location getter clone'}
}
if(([BitConverter]::ToString($r.ReportCountry(6))).Replace('-','')-cne'9BBFA0F8'){throw 'Source seventh report name'}
if($r.CountryRows().Count-ne6){throw 'Seventh report string must NOT add a selector row'}
$bad=$b.Clone();$bad[19]=$bad[19]-bxor1;$refused=$false;try{$r.LoadInformationPorts($bad)}catch{$refused=$true};if(!$refused){throw 'Mutated places bank accepted'}
$refused=$false;try{$r.InformationPort(0)|Out-Null}catch{$refused=$true};if(!$refused){throw 'Unexported runtime location silently invented'}
Write-Output 'PASS six exact source country+4 ports17/3/61/52/27/59/21placePATpairs/clones/seventh report name but SIX selector rows/corrupt-bank+unknown-place refusal; not country+10 capitals'
