$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPublicFacility6.cs
function C($x,$m){if(!$x){throw $m}}
function P([byte[]]$s,[int]$p,[int]$v){$s[$p]=[byte]($v-band 255);$s[$p+1]=[byte](($v-shr 8)-band 255)}
function W([byte[]]$s,[int]$p){[int]$s[$p]-bor([int]$s[$p+1]-shl 8)}
# Static source seal is independent of the interpreter: literal SNR0 file slice and opcode map.
$raw=[IO.File]::ReadAllBytes('Builds/OrdinarySlot1GateEvidence/SNR0-entrance.bin')
C ($raw.Length -eq 0x306) 'SNR0 entrance length'
$slice=New-Object byte[] 390;[Array]::Copy($raw,0x66,$slice,0,390)
$sha=[Security.Cryptography.SHA256]::Create();$hex=[BitConverter]::ToString($sha.ComputeHash($slice)).Replace('-','').ToLowerInvariant()
C ($hex -eq 'fbf6a74e5371267428396face8af2d024af8edd7b22fbff994544d15db160854') 'SNR0 slot6 source hash'
$width=@{0xdc=5;0xd0=5;0x0c=4;0x0d=3;0x05=3;0x04=3;0x00=3;0x4c=3;0x4f=3;0x42=3;0x6d=3;0x2c=3;0x82=5;0x8c=5;0x8d=5;0x8e=5;0x8f=5;0x92=5;0xad=4;0xeb=4;0xed=2;0x0f=3;0xfe=3;0xf2=1}
$seen=@{};$i=0
while($i-lt $slice.Length){$op=[int]$slice[$i];C $width.ContainsKey($op) ("raw opcode mapping missing {0:x2} at {1:x}" -f $op,($i+0x66));$seen[$op]=1;$i+=$width[$op]}
C ($i-eq 390 -and $seen.Count-eq $width.Count) 'all raw bytes/opcodes must map exactly'
# Source corrections to the unverified agent test: rank>=8 can jump over
# [195,1eb) via FE0195 (record-relative 56+195=1eb); 4F is division,
# not subtraction (MAIN 2E09:4e54/4e76..4e80). Do not demand the skipped writes.
$asm=[IO.File]::ReadAllText('Builds/OrdinarySlot1GateEvidence/arithmetic-aligned.asm')
C ($asm.Contains('div    si') -and $asm.Contains('4e76:')) '4F division source seal'
# Template/rank/money/DS-bound matrix. Money is deliberately unrelated and must survive.
foreach($rank in @(0,1,5,6,7,12,255)){foreach($money in @(0,1,500,65535)){
 $s=New-Object byte[] 65536;$s[0x12b5]=0;$s[0xcae]=0;$s[0x1267]=[byte]$rank;P $s 0x125a $money
 $s[0x532]=21;$s[0x533]=4;$s[0x534]=16;$s[0x12da]=1;P $s 0x12dc 21
 $before=[byte[]]$s.Clone();$m=New-Object Sea2.Prototype.JohnPublicFacility6 -ArgumentList $s,([byte]28);$g=$m.State()
 C $m.Finished 'source boundary did not finish';C ($m.SourcePc-eq 0x1ec) 'wrong source stop';C ($m.PublicReturn-eq 1) 'public return changed'
 if($rank-lt 8){
 C ((W $g 0xd68)-eq 2 -and (W $g 0xd6a)-eq 2 -and (W $g 0xd6c)-eq 2) 'port0 literal source overwrites'
 C ((W $g 0xd96)-eq [Math]::Floor([Math]::Max([int]$rank,6)/3)) 'rank division normalization'
 C ($m.DrawCount-eq 2) 'port0 skips three EB5 but executes both EB1'
 }else{C ((W $g 0xd96)-eq 0) 'rank>=8 must preserve skipped tail variable'}
 C ((W $g 0x125a)-eq $money -and (W $s 0x125a)-eq $money) 'money/input mutation'
 C ($g.Length-eq 65536) 'DS bounds'
}}
# Port41 takes the three EB5 draws; port0 legitimately skips them (8F0729).
$a=New-Object byte[] 65536;$a[0x12b5]=0;$a[0xcae]=41;P $a 0x125a 65535;$a[0x1267]=0;$a[0x532]=1;$a[0x533]=1;$a[0x534]=1;P $a 0x12dc 1
$alt=New-Object Sea2.Prototype.JohnPublicFacility6 -ArgumentList $a,([byte]1)
C ($alt.Finished -and $alt.SourcePc-eq 0x1ec) 'alternate path unclosed/refused';C ($alt.DrawCount-ge 5) 'alternate EB path not executed'
# Actor255 is not an out-of-bounds DS pointer: 12B6+50*255 fits. The prior
# agent assertion demanding rejection was invented; validate the actual API boundary.
$b=New-Object byte[] 65535;$failed=$false;try{[void](New-Object Sea2.Prototype.JohnPublicFacility6 -ArgumentList $b,([byte]0))}catch{$failed=$true};C $failed 'short DS accepted'
Write-Output 'PASS JohnPublicFacility6 exact390/hash; full raw opcode map; initial template rank/money matrix; alternate EB path; sourcePC/DS bounds.'
