$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFacility1Resources.cs,Assets/Scripts/JohnPostedQuote.cs,Assets/Scripts/JohnPostedQuoteCursor.cs,Assets/Scripts/JohnPostedQuoteScreen.cs
$folder='Assets/StreamingAssets/Facility1Resources/'
$bank=[IO.File]::ReadAllBytes($folder+'facility1-resources.bytes')
$r=[Sea2.Prototype.JohnFacility1Resources]::new($bank)
$manifest=Get-Content ($folder+'manifest.json') -Raw | ConvertFrom-Json
function HexBytes([string]$hex){$b=New-Object byte[] ($hex.Length/2);for($i=0;$i-lt$b.Length;$i++){$b[$i]=[Convert]::ToByte($hex.Substring(2*$i,2),16)};return ,$b}
function EqualBytes($a,$b){if([Convert]::ToBase64String($a)-ne[Convert]::ToBase64String($b)){throw 'Source bytes differ'}}
foreach($entry in $manifest.records){
 $id=[Convert]::ToInt32($entry.id,16);$raw=HexBytes $entry.rawHex
 if($entry.source-eq'MENU.DAT'){
  EqualBytes $raw $r.MenuRecord($id)
  $rows=$r.MenuRows($id);$rebuilt=[Collections.Generic.List[byte]]::new();$rebuilt.Add($raw[0]);$rebuilt.Add($raw[1])
  foreach($row in $rows){$rebuilt.AddRange([byte[]]$row);$rebuilt.Add(0)};EqualBytes $raw $rebuilt.ToArray()
 }else{EqualBytes ([byte[]]$raw[0..($raw.Length-2)]) $r.Message($id)}
}
foreach($g in $manifest.glyphs){EqualBytes (HexBytes $g.rawHex) $r.Glyph([Convert]::ToInt32($g.code,16))}
$bank[0]=0;$clone=$r.MenuRecord(15);$clone[0]=0;if($r.MenuRecord(15)[0]-ne12){throw 'Mutable menu owner'}
$code=[Convert]::ToInt32($manifest.glyphs[0].code,16);$original=$r.Glyph($code);$clone=$r.Glyph($code);$clone[0]=$clone[0]-bxor255;EqualBytes $original $r.Glyph($code)
$refused=$false;try{[void][Sea2.Prototype.JohnFacility1Resources]::new($bank)}catch{$refused=$true};if(!$refused){throw 'Corrupt package accepted'}
foreach($id in @(0,65535)){$refused=$false;try{[void]$r.Message($id)}catch{$refused=$true};if(!$refused){throw 'Invented missing resource'}}
# Original PAT pixels in the existing ordinary-message frame. Explicit 24-step
# component fixture, NOT proof of facility-specific inherited cursor or Player UI.
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$catalog=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-posted-quote-catalog.bytes')
$view=[Sea2.Prototype.JohnPostedQuoteScreen]::new($ui,$catalog)
$glyph=[Func[int,byte[]]]{param($c)return ,$r.Glyph($c)}
$ascii=[Func[byte,byte[]]]{param($c)throw 'Gift fixture unexpectedly requests ASCII glyph'}
$frames=0;$pixels=0
foreach($id in @(0x141,0x142,0x143,0x144,0x145)){
 $base=New-Object byte[] 307200;for($i=0;$i-lt$base.Length;$i++){$base[$i]=($i*7)-band15}
 $actual=[byte[]]$base.Clone();$expected=[byte[]]$base.Clone()
 $text=$r.PlainMessage($id);$view.DrawPortText($actual,$text,$glyph,24,$ascii)
 $view.DrawPortText($expected,[byte[]]@(),$glyph,24,$ascii)
 # Independent byte-stream cursor and glyph projection from manifest, not reader.
 $rec=$manifest.records | Where-Object {$_.source-eq'MESSAGE.DAT'-and $_.id-eq$id.ToString('x4')}
 $raw=HexBytes $rec.rawHex;$x=32;$y=16;$i=0
 while($i-lt$raw.Length-1){
  $lead=$raw[$i];$i++
  if($lead-eq10){if($x-ne32){$x=32;$y+=24};continue}
  if($lead-lt129){throw 'Expected original two-byte PAT'}
  $c=256*$lead+$raw[$i];$i++;$g=$manifest.glyphs | Where-Object {$_.code-eq$c.ToString('x4')};$bits=HexBytes $g.rawHex
  for($gy=0;$gy-lt14;$gy++){for($gx=0;$gx-lt16;$gx++){$v=7;if(($bits[2*$gy+[int][Math]::Floor($gx/8)]-band(1-shl(7-$gx%8)))-ne0){$v=0};$expected[($y+40+$gy)*640+8*$x+$gx]=$v}}
  $x+=2;if($x-gt56){$x=32;$y+=24}
 }
 EqualBytes $expected $actual;$frames++;$pixels+=307200
}
if($frames-ne5-or$pixels-ne1536000){throw 'Missing glyph projection fixtures'}
Write-Output "PASS facility1 resources: 34 exact source records/186 PAT glyphs/menu rows+spaces+explicit exits/clones/corrupt+unknown refusal; five original gift messages $pixels palette pixels in ordinary-frame fixture; NOT facility layout or normalPlayer acceptance"
