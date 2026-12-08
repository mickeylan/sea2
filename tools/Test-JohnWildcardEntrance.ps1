$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$source=Join-Path $root 'Assets/Scripts/JohnWildcardEntrance.cs'
$rawPath=Join-Path $root 'Builds/PortEntryEvidence/SNR1-wildcard-entrance192.bin'
Add-Type -Path $source

function Assert($ok,[string]$why) { if(-not $ok){ throw $why } }
function Hex([byte[]]$b) { return [BitConverter]::ToString($b).Replace('-','') }
$raw=[IO.File]::ReadAllBytes($rawPath)
$embedded=[Sea2.Prototype.JohnWildcardEntrance]::ScriptBytes()
Assert ($raw.Length -eq 192) 'source length'
Assert ((Hex $raw) -eq (Hex $embedded)) 'literal differs from authorized raw bytes'
$sha=[Security.Cryptography.SHA256]::Create()
try { Assert ((Hex ($sha.ComputeHash($raw))).ToLowerInvariant() -eq '207307b23c6f381142c17089a476990c3c3142473cd7892dfa393cccfd374b22') 'source hash' } finally {$sha.Dispose()}
# Independent opcode anchors: prefix, both EB bounds, paired messages, returns, and CC portrait operand.
Assert ((Hex $raw[0..11]) -eq '0C3F0001AC000807EB000003') 'prefix/clear/EB'
Assert ((Hex $raw[64..75]) -eq 'AD000839EB0000038C000008') 'set/EB'
Assert ($raw[21] -eq 0xb3 -and $raw[27] -eq 0xb4 -and $raw[38] -eq 0xb5 -and $raw[44] -eq 0xb6 -and $raw[55] -eq 0xb7 -and $raw[61] -eq 0xb8) 'clear message pairs'
Assert ($raw[81] -eq 0xb9 -and $raw[90] -eq 0xba -and $raw[101] -eq 0xbb -and $raw[112] -eq 0xbc) 'set messages'
Assert ($raw[63] -eq 0xf8 -and $raw[114] -eq 0xf2 -and (Hex $raw[85..87]) -eq 'CC0000') 'returns/portrait'

function ExpectedSeed([byte[]]$s,[byte]$time) {
  $signed=[BitConverter]::ToInt16($s,0x12dc)
  $factor=[int64]$signed + $s[0x12da]
  $initial=[uint32]((([int64]$s[0x532]*$s[0x533]*$factor+$s[0x534]+$time)*256) -band 0xffffffffL)
  return [uint32](([uint64]$initial*0x5d588b65L+1) -band 0xffffffffL)
}
function New-State([bool]$flag) {
  $s=New-Object byte[] 65536
  $s[0x532]=7;$s[0x533]=11;$s[0x534]=13
  $s[0x12da]=2;$s[0x12dc]=1;$s[0x12dd]=0
  $s[0xcd6]=if($flag){1}else{0}
  $s[0xd62]=0xa5 # unrelated public flag byte must not own SNR1 AC/AD
  $s[0xde7]=0xff;$s[0xd69]=0xff
  return $s
}
function Find-Time([byte[]]$s,[int]$wanted) {
  for($i=0;$i -lt 256;$i++){ $seed=ExpectedSeed $s ([byte]$i); if((([int]($seed -shr 8) -band 0x7fff)%3) -eq $wanted){return [byte]$i} }
  throw "no time for draw $wanted"
}
$clear=@(@(0,0xb3,0xb4),@(1,0xb5,0xb6),@(2,0xb7,0xb8))
$set=@(@(0,0xb9,0xba),@(1,0xbb,-1),@(2,0xbc,-1))
foreach($flag in @($false,$true)) {
  foreach($draw in 0..2) {
    $input=New-State $flag;$before=[byte[]]$input.Clone();$time=Find-Time $input $draw
    $m=[Sea2.Prototype.JohnWildcardEntrance]::new($input,$time)
    Assert ((Hex $input) -eq (Hex $before)) 'constructor mutated caller state'
    $st=$m.State();$seed=ExpectedSeed $before $time
    Assert ([BitConverter]::ToUInt16($st,0xde6) -eq 1 -and $st[0x535] -eq $time) 'DS word variable/time writes'
    Assert ([BitConverter]::ToUInt32($st,0xb890) -eq $seed) 'EB seed write'
    Assert ([BitConverter]::ToUInt16($st,0xd68) -eq $draw) 'EB destination var0 draw'
    Assert ($st[0xcd6] -eq $(if($flag){1}else{0}) -and $st[0xd62] -eq 0xa5) 'John flag owner/public flags changed'
    Assert ($st[0xb87a] -eq 0xc7) 'initial interpreter cursor'
    $expect=if($flag){$set[$draw]}else{$clear[$draw]}
    Assert ($m.Message -eq $expect[1] -and $m.Slot -eq 0 -and $m.Portrait -eq -1) 'first wait signal'
    Assert ($m.ScriptReturn -eq $(if($flag){1}else{0}) -and -not $m.Finished) 'return/initial finish'
    $m.CompleteWait()
    if($expect[2] -ge 0) {
      Assert (-not $m.Finished -and $m.Message -eq $expect[2] -and $m.State()[0xb87a] -eq 0xc7) 'second message/cursor'
      Assert ($m.Slot -eq $(if($flag -and $draw -eq 0){2}else{0})) 'second window'
      Assert ($m.Portrait -eq $(if($flag -and $draw -eq 0){0}else{-1})) 'second portrait'
      $m.CompleteWait()
    }
    Assert ($m.Finished -and $m.Message -eq -1 -and $m.Slot -eq -1 -and $m.Portrait -eq -1) 'completion signal'
    Assert ($m.State()[0xb87a] -eq $(if($flag){0xf2}else{0xf8})) 'final interpreter cursor'
    $threw=$false;try{$m.CompleteWait()}catch [InvalidOperationException]{$threw=$true};Assert $threw 'completed wait accepted'
  }
}
'PASS JohnWildcardEntrance raw192, John flag0 x all 3 EB branches, DS seed/draw/word state, waits/windows/portrait/returns/cursor'
