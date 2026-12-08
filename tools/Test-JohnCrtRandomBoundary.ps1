$ErrorActionPreference='Stop'
$b=[IO.File]::ReadAllBytes('F:/test/DHH2/MAIN.EXE')
$h=[Security.Cryptography.SHA256]::Create();$sha=[BitConverter]::ToString($h.ComputeHash($b)).Replace('-','').ToLowerInvariant();$h.Dispose()
if($sha-ne'16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'){throw 'MAIN source identity'}
if([BitConverter]::ToUInt16($b,8)-ne0x520){throw 'MZ header paragraphs'}
if([BitConverter]::ToUInt16($b,0x14)-ne0x3374-or[BitConverter]::ToUInt16($b,0x16)-ne0){throw 'CRT entry'}
function Bytes([int]$address,[string]$hex){$want=$hex -split ' ';for($i=0;$i-lt$want.Length;$i++){if($b[0x5200+$address+$i]-ne[Convert]::ToByte($want[$i],16)){throw ('Original byte mismatch {0:x}+{1}'-f$address,$i)}}}
Bytes 0x33f4 '16 07 fc bf f2 ba b9 f0 c2 2b cf 33 c0 f3 aa 16 1f'
Bytes 0x4dba 'a3 88 bd c7 06 8a bd 00 00 cb'
$start=0xbaf2;$end=0xc2f0
if($end-$start-ne2046-or0xbd88-lt$start-or0xbd8b-ge$end){throw 'RNG not fully included in CRT clear'}
$fileEnd=$b.Length-0x5200-0x38150
if($fileEnd-ne0xbaf1-or0xbd88-lt$fileEnd){throw 'Incorrect file-backed DS limit'}
$ds=New-Object byte[] 65536;for($i=$start;$i-lt$end;$i++){$ds[$i]=165}
# Execute the recovered REP-STOSB expression on an isolated byte array, not target code.
[Array]::Clear($ds,$start,$end-$start)
if([BitConverter]::ToUInt32($ds,0xbd88)-ne0){throw 'CRT clearing expression state'}
Write-Output 'PASS fixedMAIN identity/MZentry3374/sourceREPSTOSB2046B/BD88fourbytes0/filebackedendBAF1;does NOT equate city entry with CRT0;static only'
