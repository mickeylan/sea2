$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPostedQuote.cs
$q=[Sea2.Prototype.JohnPostedQuote]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-posted-quote-catalog.bytes'))
for($word=0;$word-lt65536;$word++){
 $raw=$q.FormatGoodWord(11,[UInt16]$word)
 # Independent16bit magnitude/sign conversion (not signed C# cast as production).
 $negative=$word-ge32768;$magnitude=$word;if($negative){$magnitude=65536-$word}
 $decimal=$magnitude.ToString([Globalization.CultureInfo]::InvariantCulture);if($negative){$decimal='-'+$decimal}
 $text=[Text.Encoding]::ASCII.GetString($raw,14,$raw.Length-14-17)
 if($text-ne$decimal){throw "Signed printf word=$word got=$text expected=$decimal"}
}
Write-Output 'PASS all65536rawAX quote words signed%d source42D2/42D7/42DC magnitude incl0000/7FFF/8000/FFFF; no font substitution'
