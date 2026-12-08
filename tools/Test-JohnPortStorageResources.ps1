$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnNativePortResources.cs
$dir='Assets/StreamingAssets/OriginalCity/'
$r=[Sea2.Prototype.JohnNativePortResources]::new([IO.File]::ReadAllBytes($dir+'john-native-port.bytes'))
$bank=[IO.File]::ReadAllBytes($dir+'john-port-storage.bytes');$manifest=Get-Content ($dir+'john-port-storage.json') -Raw|ConvertFrom-Json
function Hex([string]$s){$a=New-Object byte[] ($s.Length/2);for($i=0;$i-lt$a.Length;$i++){$a[$i]=[Convert]::ToByte($s.Substring(2*$i,2),16)};return ,$a}
function Equal($a,$b){if([Convert]::ToBase64String($a)-ne[Convert]::ToBase64String($b)){throw 'Storage original bytes differ'}}
$absent=$false;try{[void]$r.StorageMenuRecord()}catch{$absent=$true};if(!$absent){throw 'Unloaded MENU8 invented'}
$bad=[byte[]]$bank.Clone();$bad[0]=0;$refused=$false;try{$r.LoadStorage($bad)}catch{$refused=$true};if(!$refused){throw 'Corrupt storage accepted'}
$absent=$false;try{[void]$r.StorageMenuRecord()}catch{$absent=$true};if(!$absent){throw 'Failed parse partially published'}
$r.LoadStorage($bank);$count=0
foreach($rec in $manifest.records){switch([int]$rec.kind){0{$got=$r.Message([int]$rec.id)}1{$got=$r.Label([int]$rec.id)}2{$got=$r.StorageMenuRecord()}default{throw 'Unclosed kind'}};Equal (Hex $rec.raw) $got;$got[0]=$got[0]-bxor1;$count++}
if($count-ne25){throw 'Storage source record coverage'}
$rows=$r.StorageMenuRows();if($rows.Length-ne3){throw 'MENU8 row count'}
$joined=[Collections.Generic.List[byte]]::new();$joined.Add(6);$joined.Add(3);foreach($row in $rows){$joined.AddRange([byte[]]$row);$joined.Add(0)};Equal $joined.ToArray() $r.StorageMenuRecord()
$rows[0][0]=0;Equal (Hex '98922020a5a6') $r.StorageMenuRows()[0]
$reader=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$reader.ReadBytes(8);$n=$reader.ReadUInt16();for($i=0;$i-lt$n;$i++){[void]$reader.ReadBytes(3);[void]$reader.ReadBytes($reader.ReadUInt16())};$glyphCount=$reader.ReadUInt16()
for($i=0;$i-lt$glyphCount;$i++){$code=$reader.ReadUInt16();$raw=$reader.ReadBytes(28);Equal $raw $r.Glyph($code);$clone=$r.Glyph($code);$clone[0]=$clone[0]-bxor255;Equal $raw $r.Glyph($code)};$reader.Close()
if($glyphCount-ne88){throw 'Storage glyph coverage'}
foreach($at in @(8,32,3186)){$bad=[byte[]]$bank.Clone();$bad[$at]=$bad[$at]-bxor1;$refused=$false;try{$r.LoadStorage($bad)}catch{$refused=$true};if(!$refused){throw 'Storage corruption accepted'}}
$bank[0]=0;Equal (Hex $manifest.records[0].raw) $r.Message(0x114)
$r.LoadStorage([IO.File]::ReadAllBytes($dir+'john-port-storage.bytes'));Equal (Hex $manifest.records[0].raw) $r.Message(0x114)
Write-Output 'PASS storage25source-records/14referencedMESSAGEs/10DSstrings/3MENU8rows/88PAT/input-outputclones/4corruptions/atomicfailedload/reload; resource prerequisite ONLY no TRANSIT read or storage business acceptance'
