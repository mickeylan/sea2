$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSourceRandom.cs
foreach($s in @(0,1,12345,2147483647,4294967295)){
 $r=[Sea2.Prototype.JohnSourceRandom]::new([uint32]$s);[uint64]$n=$s
 for($i=0;$i-lt100;$i++){
  $n=($n*1103515245+12345)%4294967296
  $bound=@(2,3,4,10,65535)[$i%5];$v=$r.Next($bound)
  if($r.State-ne$n-or$v-ne((($n-shr16)-band32767)%$bound)){throw 'LCG state/result mismatch'}
  if($r.Next(0)-ne0-or$r.State-ne$n){throw 'Zero bound advanced RNG'}
 }
}
Write-Output 'PASS 500 explicit-state originalLCG/modulo transitions +500zero-bound noadvance;NOT source startup state proof'
