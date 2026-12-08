$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnCityMessages.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-messages.bytes')
$m=New-Object Sea2.Prototype.JohnCityMessages -ArgumentList (,$bank)
$records=Get-Content -Raw Builds/OriginalPortEvidence/npc-message-records.json|ConvertFrom-Json
$count=0;$totalGlyphs=0
foreach($record in $records){
 $id=[int]$record.id;$raw=$m.Raw($id)
 if([BitConverter]::ToString($raw).Replace('-','').ToLowerInvariant() -ne $record.hex){throw "Original byte mismatch id=$id"}
 $c=New-Object byte[] 307200
 $n=$m.Draw($c,$id,0,0,30,16,7)
 $col=0;$line=0;$expectedGlyphs=0
 for($i=0;$i -lt $raw.Length;){
  if($raw[$i] -eq 10){$col=0;$line++;$i++;continue}
  if($col -eq 30){$col=0;$line++}
  $code=256*$raw[$i]+$raw[$i+1];$i+=2;$glyph=$m.Glyph($code)
  for($y=0;$y -lt 14;$y++){for($x=0;$x -lt 16;$x++){
   $on=($glyph[2*$y+[int][Math]::Floor($x/8)] -band (128 -shr ($x%8))) -ne 0
   if($c[($line*16+$y)*640+$col*16+$x] -ne (7*[int]$on)){throw "Original glyph bit mismatch id=$id code=$code"};$count++
  }}
  $glyph[0]=$glyph[0] -bxor 255
  if($m.Glyph($code)[0] -eq $glyph[0]){throw 'Mutable glyph exposed'}
  $col++;$expectedGlyphs++
 }
 if($n -ne $expectedGlyphs){throw 'Wrong glyph count'}
 $totalGlyphs+=$n
}
$selectors=0
foreach($port in 0..255){foreach($day in 0..255){
 $id=[Sea2.Prototype.JohnCityMessages]::SelectParameterFree(2,$port,$day)
 if($id-ne(0x276+$day%10)){throw 'MAIN6553 day%10 selector'}
 $null=$m.Raw($id)
 $id=[Sea2.Prototype.JohnCityMessages]::SelectParameterFree(6,$port,$day)
 if($id-ne(0x26b+$port%3)){throw 'MAIN663F port%3 selector'}
 $null=$m.Raw($id);$selectors+=2
}}
foreach($contact in @(0,3,4,5,7,8)){if([Sea2.Prototype.JohnCityMessages]::SelectParameterFree($contact,0,16)-ne-1){throw 'Unsupported parameter branch must not invent text'}}
if([Sea2.Prototype.JohnCityMessages]::SelectParameterFree(1,0,16)-ne0x282-or[Sea2.Prototype.JohnCityMessages]::SelectParameterFree(1,1,16)-ne-1){throw 'Bounded port0 contact1 only'}
Write-Output "PASS NPC source64C6 selectors: $selectors independent day/port combinations; everyselectedrecord present; parameter/unsupported-port branches refused"
$raw=$m.Raw(642);$raw[0]=0
if($m.Raw(642)[0] -ne 0x96){throw 'Mutable message exposed'}
$bank[10]=$bank[10] -bxor 1
try{$bad=New-Object Sea2.Prototype.JohnCityMessages -ArgumentList (,$bank);throw 'Accepted corrupt source bank'}
catch{if($_.Exception.Message -like '*Accepted corrupt source bank*'){throw}}
Write-Output "PASS NPC messages:14 original byte records; $totalGlyphs glyphs/$count independent source-mask pixel checks; line-break/wrap; immutable bodies/glyphs; source identity rejection. Layout/close behavior not certified."
