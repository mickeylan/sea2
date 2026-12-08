$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnRow5BlackjackResources.cs
$path='Builds/PortEntryEvidence/Facility1Row5BlackjackResources'
$m=Get-Content "$path/manifest.json" -Raw|ConvertFrom-Json
$b=[IO.File]::ReadAllBytes("$path/blackjack.bytes")
$r=[Sea2.Prototype.JohnRow5BlackjackResources]::new($b)
foreach($record in $m.messages){$got=$r.Message([int]$record.id);$hex=([BitConverter]::ToString($got)).Replace('-','').ToLowerInvariant();if($hex-ne$record.raw){throw "Exact original MESSAGE $($record.id)"};$got[0]=0;if($r.Message([int]$record.id)[0]-eq0){throw 'Message clone'}}
if([Text.Encoding]::ASCII.GetString($r.Format(0xb4f6))-ne'A'-or[Text.Encoding]::ASCII.GetString($r.Format(0xb508))-ne'10'-or[Text.Encoding]::ASCII.GetString($r.Format(0xb50f))-ne'K'){throw 'Exact original ranks'}
if([Text.Encoding]::ASCII.GetString($r.Format(0xb51c))-ne'(10-%3ld)%3ld'){throw 'Original bet format'}
if([Text.Encoding]::ASCII.GetString($r.Format(0xb548))-ne'%d'){throw 'Original point format'}
if($r.Format(0xb534).Length-ne4-or$r.Format(0xb539).Length-ne4){throw 'Two authentic hit/stand raw labels'}
$bad=[byte[]]$b.Clone();$bad[12]=$bad[12]-bxor1;$refused=$false;try{[void][Sea2.Prototype.JohnRow5BlackjackResources]::new($bad)}catch{$refused=$true};if(!$refused){throw 'SHA corruption must refuse'}
Write-Output 'PASS blackjack25 exact retained MESSAGE/raw clones/85B formats/ranks/bet/point/two hit-stand labels/78PAT/SHA corruption admission; no original reads or business certification'
