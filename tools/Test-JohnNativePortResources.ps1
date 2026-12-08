$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnNativePortResources.cs
$folder='Assets/StreamingAssets/OriginalCity/'
$bank=[IO.File]::ReadAllBytes($folder+'john-native-port.bytes')
$r=[Sea2.Prototype.JohnNativePortResources]::new($bank)
$m=Get-Content ($folder+'john-native-port.json') -Raw|ConvertFrom-Json
function Hex([string]$s){$a=New-Object byte[] ($s.Length/2);for($i=0;$i-lt$a.Length;$i++){$a[$i]=[Convert]::ToByte($s.Substring(2*$i,2),16)};return ,$a}
function Equal($a,$b){if([Convert]::ToBase64String($a)-ne[Convert]::ToBase64String($b)){throw 'Native source record differs'}}
$records=0
foreach($rec in $m.records){$raw=Hex $rec.raw;switch([int]$rec.kind){0{$got=$r.Message([int]$rec.id)}1{$got=$r.Label([int]$rec.id)}2{$got=$r.MenuRecord()}default{throw 'Kind'}};Equal $raw $got;$got[0]=$got[0]-bxor1;$records++}
if($records-ne13){throw 'Missing source records'}
$rows=$r.MenuRows();if($rows.Length-ne3){throw 'MENU9 rows'}
$joined=[Collections.Generic.List[byte]]::new();$joined.Add(6);$joined.Add(3)
foreach($row in $rows){$joined.AddRange([byte[]]$row);$joined.Add(0)};Equal $joined.ToArray() $r.MenuRecord()
$rows[0][0]=0;Equal (Hex '939920209c8d') $r.MenuRows()[0]
$font=0;$br=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$br.ReadBytes(8);$n=$br.ReadUInt16()
for($i=0;$i-lt$n;$i++){[void]$br.ReadBytes(3);[void]$br.ReadBytes($br.ReadUInt16())}
$n=$br.ReadUInt16();for($i=0;$i-lt$n;$i++){$code=$br.ReadUInt16();$raw=$br.ReadBytes(28);Equal $raw $r.Glyph($code);$g=$r.Glyph($code);$g[0]=$g[0]-bxor255;Equal $raw $r.Glyph($code);$font++};$br.Close()
if($font-ne40){throw 'Missing native PAT'}
$rejected=0
foreach($at in @(0,8,32,1561)){$bad=[byte[]]$bank.Clone();$bad[$at]=$bad[$at]-bxor1;$refused=$false;try{[void][Sea2.Prototype.JohnNativePortResources]::new($bad)}catch{$refused=$true};if(!$refused){throw 'Corrupt native bank accepted'};$rejected++}
foreach($id in @(-1,0,65535,65536)){$refused=$false;try{[void]$r.Message($id)}catch{$refused=$true};if(!$refused){throw 'Unknown native source message invented'}}
$bank[0]=0;Equal (Hex '9a6d93999c8da934a9f195708139') $r.Message(0x38)
$prefix=[IO.File]::ReadAllBytes($folder+'john-native-port-prefix.bytes');$manifest=Get-Content ($folder+'john-native-port-prefix.json') -Raw|ConvertFrom-Json
$unloaded=$false;try{[void]$r.Message(0x31e)}catch{$unloaded=$true};if(!$unloaded){throw 'Unloaded prefix invented'}
$bad=[byte[]]$prefix.Clone();$bad[8]=$bad[8]-bxor1;$refused=$false;try{$r.LoadPrefix($bad)}catch{$refused=$true};if(!$refused){throw 'Bad prefix accepted'}
$stillAbsent=$false;try{[void]$r.Message(0x31e)}catch{$stillAbsent=$true};if(!$stillAbsent){throw 'Failed prefix partially published'}
$r.LoadPrefix($prefix);$prefixRecords=0
foreach($record in $manifest.records){$raw=Hex $record.raw;Equal $raw $r.Message([int]$record.id);$clone=$r.Message([int]$record.id);$clone[0]=$clone[0]-bxor255;Equal $raw $r.Message([int]$record.id);$prefixRecords++}
$reader=[IO.BinaryReader]::new([IO.MemoryStream]::new($prefix));[void]$reader.ReadBytes(8);$n=$reader.ReadUInt16();for($i=0;$i-lt$n;$i++){[void]$reader.ReadUInt16();[void]$reader.ReadBytes($reader.ReadUInt16())};$prefixFont=$reader.ReadUInt16()
for($i=0;$i-lt$prefixFont;$i++){$code=$reader.ReadUInt16();$raw=$reader.ReadBytes(28);Equal $raw $r.Glyph($code);$clone=$r.Glyph($code);$clone[0]=$clone[0]-bxor255;Equal $raw $r.Glyph($code)};$reader.Close()
if($prefixRecords-ne12-or$prefixFont-ne64){throw 'Prefix coverage'}
$prefix[0]=0;Equal (Hex $manifest.records[0].raw) $r.Message(0x31e)
$r.LoadPrefix([IO.File]::ReadAllBytes($folder+'john-native-port-prefix.bytes'));Equal (Hex $manifest.records[0].raw) $r.Message(0x31e)
Write-Output "PASS native port13source-records/40PAT/3exactMENU9rows/input-outputclones/$rejected corruptbanks/unknownrefusal; prefix12messages64PAT/clones/atomic-failure/reload; resource prerequisite ONLY not connected native MENU9 or supply transaction"
