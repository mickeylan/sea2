$ErrorActionPreference='Stop'
Add-Type -Path 'Assets/Scripts/JohnFacility10Resources.cs'
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-facility10-entrance.bytes')
$r=New-Object Sea2.Prototype.JohnFacility10Resources -ArgumentList (,$bank)
$lengths=@(22,53,36,42,44,30)
for($i=0;$i-lt6;$i++){
 $raw=$r.Message(0x59+$i);if($raw.Length-ne$lengths[$i]){throw 'Source message length'}
 $expected=[byte[]]$raw.Clone();$raw[0]=$raw[0]-bxor255
 if([Convert]::ToBase64String($r.Message(0x59+$i))-ne[Convert]::ToBase64String($expected)){throw 'Message getter is not cloned'}
}
$g=$r.Glyphs();if($g.Count-ne62){throw 'Glyph count'}
$keys=@($g.Keys);$original=[byte[]]$g[$keys[0]].Clone();$g[$keys[0]][0]=$g[$keys[0]][0]-bxor255
if([Convert]::ToBase64String($r.Glyphs()[$keys[0]])-ne[Convert]::ToBase64String($original)){throw 'Glyph getter is not cloned'}
$bank[0]=$bank[0]-bxor255
if($r.Message(0x59).Length-ne22){throw 'Input owner mutated'}
try{$x=New-Object Sea2.Prototype.JohnFacility10Resources -ArgumentList (,$bank);throw 'Corrupt bank accepted'}catch{if($_.Exception.ToString().Contains('Corrupt bank accepted')){throw}}
try{$r.Message(0x5f);throw 'Later message accepted'}catch{if($_.Exception.ToString().Contains('Later message accepted')){throw}}
Write-Output 'PASS facility10 six exact bounded59..5E/62PAT/input+message+glyphclones/corrupt+latermessage refusal; resource ONLY not entrance/story acceptance'
