$ErrorActionPreference='Stop'
. ./tools/Test-JohnTradeEntry.ps1
Add-Type -Path Assets/Scripts/JohnPostedPurchase.cs,Assets/Scripts/JohnGoodsGrid.cs
$s=$d.State();$s[0xcae]=0;$g=[Sea2.Prototype.JohnGoodsGrid]::new($s)
$goods=@(11,12,14,15,21,24,25,41,44,16)
if($g.Count-ne10){throw 'Real grid must include all9 ordinary + localgood16'}
for($i=0;$i-lt10;$i++){
 if($g.SourceRow($i)-ne$i-or$g.Good($i)-ne$goods[$i]-or$g.Left($i)-ne(128+176*($i-band1))-or$g.Top($i)-ne(208+24*[int][Math]::Floor($i/2))){throw "Catalog/rect$i"}
}
if($g.Price(0)-ne36-or$g.Price(9)-ne45){throw 'Ordinary/local independent pricegolden'}
# For every starting position, test all4 directions with source21 full10 grid.
$cases=0
for($start=0;$start-lt10;$start++){
 foreach($key in @(28,29,30,31,54,52,56,50)){
  $g=[Sea2.Prototype.JohnGoodsGrid]::new($s)
  for($j=0;$j-lt[int][Math]::Floor($start/2);$j++){[void]$g.Move(31)};if($start-band1){[void]$g.Move(28)}
  $want=$start
  switch($key){28{$want=$start-bxor1}29{$want=$start-bxor1}54{$want=$start-bxor1}52{$want=$start-bxor1}30{$want=($start+8)%10}56{$want=($start+8)%10}31{$want=($start+2)%10}50{$want=($start+2)%10}}
  if(!$g.Move($key)-or$g.Selection-ne$want){throw "Grid direction $start/$key expected$want got$($g.Selection)"};$cases++
 }
}
# Catalog filters source rows, not display indices; immutable input snapshot.
$g=[Sea2.Prototype.JohnGoodsGrid]::new($s);$s[0x7962]=255
if($g.Good(0)-ne11){throw 'Catalog input alias'}
$filtered=[Sea2.Prototype.JohnGoodsGrid]::new($s)
if($filtered.Count-ne9-or$filtered.SourceRow(0)-ne1-or$filtered.Good(0)-ne12-or$filtered.SourceRow(8)-ne9){throw 'Filtered display/source index mapping'}
$s=$d.State();$s[0xcae]=0;$s[0x6a90]=90
if([Sea2.Prototype.JohnGoodsGrid]::new($s).Count-ne9){throw 'Local market90 omission'}
Write-Output "PASS source21 goods catalog real10 entries/local16price45/ten hitrects/$cases keyboard boundary cases/source-vs-display indices/immutable snapshot; no renderer or transactions"
