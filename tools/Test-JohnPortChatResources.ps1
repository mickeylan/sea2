$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnPortChatResources.cs
$dir='Assets/StreamingAssets/OriginalCity/'
$bank=[IO.File]::ReadAllBytes($dir+'john-port-chat.bytes');$r=[Sea2.Prototype.JohnPortChatResources]::new($bank)
$m=Get-Content ($dir+'john-port-chat.json') -Raw|ConvertFrom-Json
function Hex([string]$s){$a=New-Object byte[] ($s.Length/2);for($i=0;$i-lt$a.Length;$i++){$a[$i]=[Convert]::ToByte($s.Substring(2*$i,2),16)};return ,$a}
function Equal($a,$b){if([Convert]::ToBase64String($a)-ne[Convert]::ToBase64String($b)){throw 'Original chat bytes differ'}}
$checked=0
foreach($rec in $m.records){switch([int]$rec.kind){0{$a=$r.Message([int]$rec.id)}1{$a=$r.TableFormat()}2{$a=$r.MenuRecord([int]$rec.id)}3{$a=$r.GivenName([int]$rec.id)}4{$a=$r.Surname([int]$rec.id)}5{$a=$r.TableTitle()}default{throw 'Unknown source kind'}};Equal (Hex $rec.raw) $a;$a[0]=$a[0]-bxor255;$checked++}
if($checked-ne19){throw 'Chat source coverage'}
foreach($id in @(2,3)){$raw=$r.MenuRecord($id);$rows=$r.MenuRows($id);if($rows.Length-ne3){throw 'Original MENU2/3 three rows retained'};$joined=[Collections.Generic.List[byte]]::new();$joined.Add($raw[0]);$joined.Add($raw[1]);foreach($row in $rows){$joined.AddRange([byte[]]$row);$joined.Add(0)};Equal $raw $joined.ToArray()}
Equal (Hex '94cca1e3ace48135a183a580') $r.TableRow(85)
Equal (Hex '98809abd9c5a813598789bd5ac46') $r.TableRow(96)
$reader=[IO.BinaryReader]::new([IO.MemoryStream]::new($bank));[void]$reader.ReadBytes(8);$n=$reader.ReadUInt16();for($i=0;$i-lt$n;$i++){[void]$reader.ReadBytes(3);[void]$reader.ReadBytes($reader.ReadUInt16())};$glyphs=$reader.ReadUInt16();for($i=0;$i-lt$glyphs;$i++){$code=$reader.ReadUInt16();$raw=$reader.ReadBytes(28);Equal $raw $r.Glyph($code);$clone=$r.Glyph($code);$clone[0]=$clone[0]-bxor255;Equal $raw $r.Glyph($code)};$reader.Close()
if($glyphs-ne83){throw 'Chat PAT count'}
foreach($at in @(0,8,64,2886)){$bad=[byte[]]$bank.Clone();$bad[$at]=$bad[$at]-bxor1;$no=$false;try{[void][Sea2.Prototype.JohnPortChatResources]::new($bad)}catch{$no=$true};if(!$no){throw 'Corrupt chat bank accepted'}}
foreach($actor in @(0,69,120)){$no=$false;try{[void]$r.TableRow($actor)}catch{$no=$true};if(!$no){throw 'Unpacked actor name invented'}}
$bank[0]=0;Equal (Hex '257381352573') $r.TableFormat()
Write-Output 'PASS portchat19source-records/83PAT/MENU2+3 actual3rows/title6/twoinitialactor85-96 names and literal8135 separator/bytewidths/clones/4corruptions/unknownactorrefusal; prerequisite NOT TABLE86 or conversationPlayer acceptance'
