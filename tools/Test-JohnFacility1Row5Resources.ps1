$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFacility1Row5Resources.cs
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-row5-resources.bytes');$r=New-Object Sea2.Prototype.JohnFacility1Row5Resources(,$bank)
$canvas=New-Object byte[] 307200;for($i=0;$i -lt $canvas.Length;$i++){$canvas[$i]=17}
$r.DrawPicture($canvas);$pixels=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/Facility1Row5Picture/indices.bin')
for($i=0;$i -lt 307200;$i++){if($i -ge 25600 -and $i -lt 281600){if($canvas[$i] -ne $pixels[$i-25600]){throw 'Original GRAPH1B pixel'}}elseif($canvas[$i] -ne 17){throw 'Outside picture changed'}}
$a=$r.MenuRows();if($a.Length -ne 2 -or [BitConverter]::ToString($a[0]) -ne '92-A7-92-B1-92-A0-AB-B4' -or $a[1].Length -ne 4){throw 'AF72AF7B exact labels'};$a[0][0]=0;if($r.MenuRows()[0][0] -ne 0x92){throw 'Label clone'}
$data=$r.GameData;$expected=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/Facility1Row5Data/entry9.bin');for($i=0;$i -lt 5568;$i++){if($data[$i] -ne $expected[$i]){throw 'DATA1entry9'}};$data[0]=255;if($r.GameData[0] -ne $expected[0]){throw 'Data clone'}
$runtime=New-Object Sea2.Prototype.JohnRow5GameData(,$r);if($runtime.DiceSentinelWord-ne0){throw 'Retained initial FF stackword not0000'}
for($pass=1;$pass-le6;$pass++){$runtime.ToggleDiceSentinel();$snapshot=$runtime.Snapshot;for($i=0;$i-lt5568;$i++){$want=if($i-eq0x1a4){$pass%2}else{$expected[$i]};if($snapshot[$i]-ne$want){throw "FF0C18 runtime data mutation pass=$pass offset=$i"}};$snapshot[0x1a4]=255;if($runtime.DiceSentinelWord-ne($pass%2)-or$r.GameData[0x1a4]-ne0){throw 'Runtime data aliases immutable source or snapshot'}}
foreach($id in 0x3d3,0x3e9,0x3f2){$m=$r.Message($id);for($i=0;$i -lt $m.Length;$i+=2){if($r.Glyph(256*$m[$i]+$m[$i+1]).Length -ne 28){throw 'PAT'}}}
$bank[0]=0;$bad=$false;try{New-Object Sea2.Prototype.JohnFacility1Row5Resources(,$bank)}catch{$bad=$true};if(!$bad){throw 'Corrupt source admitted'}
Write-Output 'PASS row5 GRAPH1B256000 exactpixels/51200outside unchanged/DATA1entry9-5568byteexact/AF72AF7Blabels/three entrymessages/PAT/clones/corruption; NOT business or Player certification'
