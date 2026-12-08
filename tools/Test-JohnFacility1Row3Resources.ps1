$ErrorActionPreference='Stop'
$source=Get-Content -Raw Assets/Scripts/JohnPortChatResources.cs
$source+=(Get-Content -Raw Assets/Scripts/JohnFacility1Row3Resources.cs) -replace '(?m)^using [^\r\n]+',''
Add-Type -TypeDefinition $source
$base='Assets/StreamingAssets/OriginalCity/'
$bank=[IO.File]::ReadAllBytes($base+'john-row3-samefleet.bytes')
$chat=New-Object Sea2.Prototype.JohnPortChatResources(,[IO.File]::ReadAllBytes($base+'john-port-chat.bytes'))
$r=New-Object Sea2.Prototype.JohnFacility1Row3Resources($bank,$chat)
$template=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/init-DS-template.bin');$ds=New-Object byte[] 65536;[Array]::Copy($template,0,$ds,0xca4,$template.Length)
$row=$r.TableRow($ds,69);if(([BitConverter]::ToString($row)) -ne '99-A7-95-42-81-35-98-80-A5-80-96-EA-95-42'){throw 'Source69 row mismatch'}
foreach($id in 0x86,0x87,0x88){$a=$r.Message($id);$b=$r.Message($id);$a[0]=0;if($b[0] -ne 0x9e){throw 'Message clone'};for($i=0;$i -lt $b.Length;$i+=2){$g=$r.Glyph(256*$b[$i]+$b[$i+1]);if($g.Length -ne 28){throw 'PAT'}}}
# Source6270 has no actor69 identity gate: the former actor85 refusal was an implementation limit, not original behavior.
$row85=$r.TableRow($ds,85);if([BitConverter]::ToString($row85)-ne'94-CC-A1-E3-AC-E4-81-35-A1-83-A5-80'){throw 'Source85 liveDS names/8135 mismatch'}
$failed=$false;try{$null=$r.TableRow($ds,120)}catch{$failed=$true};if(!$failed){throw 'Out-of-domain actor admitted'}
$bad=[byte[]]$ds.Clone();$bad[0x12b6+50*85]=0xff;$bad[0x12b6+50*85+1]=0xfe;$failed=$false;try{$null=$r.TableRow($bad,85)}catch{$failed=$true};if(!$failed){throw 'Unrecovered name glyph admitted'}
$empty=[IO.File]::ReadAllBytes($base+'john-row3-empty.bytes');$r.LoadEmpty($empty)
foreach($id in 0x26,0x27){$a=$r.Message($id);$b=$r.Message($id);$a[0]=0;if($b[0]-eq 0){throw 'Empty message clone'};for($i=0;$i-lt$b.Length;$i+=2){$code=256*$b[$i]+$b[$i+1];$g=$r.Glyph($code);$h=$r.Glyph($code);$g[0]=$g[0]-bxor 255;if($h[0]-eq$g[0]-or$h.Length-ne28){throw 'Empty PAT clone'}}}
$empty[20]=$empty[20]-bxor 1;$failed=$false;try{$r.LoadEmpty($empty)}catch{$failed=$true};if(!$failed){throw 'Corrupt empty bank admitted'}
$bank[0]=0;$failed=$false;try{New-Object Sea2.Prototype.JohnFacility1Row3Resources($bank,$chat)}catch{$failed=$true};if(!$failed){throw 'Corruption admitted'}
Write-Output 'PASS row3 samefleet3messages/all referenced29PAT/bounded liveDS69name exact8135/sourcebank950B-SHA/message clones/otheractor-corruption refusal; NOT host route'
