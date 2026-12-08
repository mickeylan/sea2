$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedQuote.cs,Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnGoodsGrid.cs
$q=[Sea2.Prototype.JohnPostedQuote]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-posted-quote-catalog.bytes'))
# Independent previously verified goods bank, not quote-bank names as oracle.
$r=[IO.BinaryReader]::new([IO.MemoryStream]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-goods-grid.bytes')))
[void]$r.ReadBytes(8+368*152);$n=$r.ReadUInt16();$names=@{}
for($i=0;$i-lt$n;$i++){$id=$r.ReadUInt16();$names[[int]$id]=$r.ReadBytes($r.ReadUInt16())};$r.Close()
$s=$d.State();$s[0xcae]=0;$grid=[Sea2.Prototype.JohnGoodsGrid]::new($s);if($grid.Count-ne10){throw 'Must exercise all10realgoods'}
$suffix=[byte[]]@(0x97,0xb6,0x98,0x76,0xa4,0xdb,0x81,0x34,10,0x99,0x41,0xa6,0x9c,0xa7,0x4b,0x81,0x38)
$middle=[byte[]]@(0x97,0xfa,0xa6,0xa3,0xa9,0xe3,0x99,0x6e)
$bytes=0
for($i=0;$i-lt10;$i++){
 $good=$grid.Good($i);$price=$grid.Price($i);$digits=[Text.Encoding]::ASCII.GetBytes($price.ToString([Globalization.CultureInfo]::InvariantCulture))
 $want=[byte[]]($names[$good]+$middle+$digits+$suffix);$got=$q.FormatGood($good,$price)
 if($want.Length-ne$got.Length){throw "Quote length row$i"}
 for($j=0;$j-lt$got.Length;$j++){if($want[$j]-ne$got[$j]){throw "Quote row$i byte$j"};$bytes++}
}
$refused=$false;try{[void]$q.FormatGood(255,36)}catch{$refused=$true};if(!$refused){throw 'Unknown good silently substituted'}
Write-Output "PASS source10actualgoods ordinary+local/realprices/independentGoodsBanknames/MESSAGE96 $bytes exactbytes/unknownname refused; noROMfont/render/normaltransaction certification"
