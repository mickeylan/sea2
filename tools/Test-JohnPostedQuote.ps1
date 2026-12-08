$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPostedQuote.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-posted-quote.bytes');$q=[Sea2.Prototype.JohnPostedQuote]::new($bank)
$prefix='9687a5fa98c197faa6a3a9e3996e';$suffix='97b69876a4db81340a9941a69ca74b8138'
foreach($price in @(1,9,10,36,45,99,100,999,1000,6332,32767)){
 $b=$q.FormatCurrentGood11($price);$actual=[BitConverter]::ToString($b).Replace('-','').ToLowerInvariant()
 $digits=[BitConverter]::ToString([Text.Encoding]::ASCII.GetBytes($price.ToString([Globalization.CultureInfo]::InvariantCulture))).Replace('-','').ToLowerInvariant()
 if($actual-ne($prefix+$digits+$suffix)){throw "Source96 exact bytes price=$price"}
 $b[0]=0;if($q.FormatCurrentGood11($price)[0]-ne0x96){throw 'Output leaked immutable source'}
}
foreach($price in @(0,-1,32768,65535)){$refused=$false;try{[void]$q.FormatCurrentGood11($price)}catch{$refused=$true};if(!$refused){throw 'Uncovered printf range admitted'}}
$bank[0]=0;$refused=$false;try{[void][Sea2.Prototype.JohnPostedQuote]::new($bank)}catch{$refused=$true};if(!$refused){throw 'Bad source identity accepted'}
Write-Output 'PASS MESSAGE96 firstgood11 exactraw/11decimalboundaries/outputclone/4unsignedrangeguards/hashguard; formatting only, no font/render/normal-UI certification'
