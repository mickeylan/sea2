$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnTradeLog.cs
$ds=New-Object byte[] 65536;$ds[0x532]=0;$ds[0x533]=1;$ds[0x534]=1
$heap=New-Object byte[] 768
for($i=0;$i-lt768;$i++){$heap[$i]=($i*37+19)-band255};$heap[0]=$heap[1]=255
$log=[Sea2.Prototype.JohnTradeLog]::new($heap);$expected=[byte[]]$heap.Clone();$heap[0]=0
$raw=[byte[]]@(32,0,11,0,0,0,12,0,36,0,1,0);[Array]::Copy($raw,0,$expected,0,12)
$log.AppendPostedPurchase($ds,11,36,1);$actual=$log.State()
for($i=0;$i-lt768;$i++){if($actual[$i]-ne$expected[$i]){throw "Exact empty entry/tail$i"}}
# FirstFFFF slot may follow valid entries; only selected six words change.
$heap=[byte[]]$expected.Clone();$heap[3*16]=255;$heap[3*16+1]=255
$log=[Sea2.Prototype.JohnTradeLog]::new($heap);$expected=[byte[]]$heap.Clone();[Array]::Copy($raw,0,$expected,48,12);$log.AppendPostedPurchase($ds,11,36,1)
$actual=$log.State();for($i=0;$i-lt768;$i++){if($actual[$i]-ne$expected[$i]){throw "First FFFF at slot3 $i"}}
# Full48 records shift all47x16 bytes. Last record suffix is not overwritten.
$heap=New-Object byte[] 768;for($i=0;$i-lt768;$i++){$heap[$i]=($i*11+3)-band255};for($i=0;$i-lt48;$i++){$heap[16*$i]=1;$heap[16*$i+1]=0}
$expected=[byte[]]$heap.Clone();[Array]::Copy($heap,16,$expected,0,752);[Array]::Copy($raw,0,$expected,752,12)
$log=[Sea2.Prototype.JohnTradeLog]::new($heap);$log.AppendPostedPurchase($ds,11,36,1);$actual=$log.State()
for($i=0;$i-lt768;$i++){if($actual[$i]-ne$expected[$i]){throw "Full log shift/tail$i"}}
$actual[0]=255;if($log.State()[0]-ne1){throw 'State alias'}
# Source date word wraps, not Gregorian/modern timestamp.
$ds[0x532]=255;$ds[0x533]=255;$ds[0x534]=255;$heap[0]=$heap[1]=255
$log=[Sea2.Prototype.JohnTradeLog]::new($heap);$log.AppendPostedPurchase($ds,11,36,1);$actual=$log.State();$date=((255*12+255)*31+255)-band65535
if(($actual[0]+256*$actual[1])-ne$date){throw 'Source date LOW16'}
$fresh=[Sea2.Prototype.JohnTradeLog]::BeginNewGame();$actual=$fresh.State()
for($i=0;$i-lt768;$i++){if($actual[$i]-ne255){throw "169A5 full FF byte$i"}}
$ds[0x532]=0;$ds[0x533]=1;$ds[0x534]=1
$fresh.AppendPostedPurchase($ds,11,36,1);$fresh.AppendPostedPurchase($ds,11,36,1);$actual=$fresh.State()
for($i=0;$i-lt768;$i++){$want=255;if($i-lt32-and($i%16)-lt12){$want=$raw[$i%16]};if($actual[$i]-ne$want){throw "Two source-initialized entries byte$i"}}
Write-Output 'PASS independent48x16 log: 3840 exact heap bytes/full768FF initialization/two appends/firstFFFF/full47record shift/sixword golden20000b0000000c0024000100/retained+C..F/datewrap/clone; static-source model, not DOS execution'
