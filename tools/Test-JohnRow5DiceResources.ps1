$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnRow5DiceResources.cs,Assets/Scripts/JohnRow5DiceHand.cs
$manifest=Get-Content Builds/PortEntryEvidence/Facility1Row5DiceResources/manifest.json -Raw|ConvertFrom-Json
$bank=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-row5-dice.bytes')
$r=New-Object Sea2.Prototype.JohnRow5DiceResources(,$bank)
$count=0
foreach($record in $manifest.messages){$raw=$r.Message($record.id);if([BitConverter]::ToString($raw).Replace('-','').ToLowerInvariant()-ne$record.raw){throw "Dice original message $($record.id)"};$raw[0]=0;if($r.Message($record.id)[0]-eq0){throw 'Message clone'};$count++}
foreach($record in $manifest.strings.PSObject.Properties){$raw=$r.Format([int]$record.Name);if([BitConverter]::ToString($raw).Replace('-','').ToLowerInvariant()-ne$record.Value){throw "Dice original DSformat $($record.Name)"};$count++}
foreach($i in @(0,1,2,3,4,6,10)){$index=if($i-eq6){5}elseif($i-eq10){6}else{$i};if([BitConverter]::ToString($r.Category($i))-ne[BitConverter]::ToString($r.Format($manifest.labels[$index]))){throw 'Source17A7 category remap'};$count++}
$at=10
for($i=0;$i-lt28;$i++){$size=[BitConverter]::ToUInt16($bank,$at+2);$at+=4+$size}
$at+=2+147
$n=[BitConverter]::ToUInt16($bank,$at);$at+=2
for($i=0;$i-lt$n;$i++){$code=[BitConverter]::ToUInt16($bank,$at);$at+=2;$raw=$r.Glyph($code);for($j=0;$j-lt28;$j++){if($raw[$j]-ne$bank[$at+$j]){throw 'PAT bytes'};$count++};$raw[0]=$raw[0]-bxor255;if($r.Glyph($code)[0]-ne$bank[$at]){throw 'PAT clone'};$at+=28}
if($at-ne$bank.Length-or$n-ne96){throw 'Exact resource tail'}
$bank[100]=$bank[100]-bxor1;$rejected=$false;try{$null=New-Object Sea2.Prototype.JohnRow5DiceResources(,$bank)}catch{$rejected=$true};if(!$rejected){throw 'SHA corruption refusal'}
Write-Output "PASS dice3577B/28 original messages/147B DSformats/seven17A7category labels/96PAT/clones/corruption/count=$count; NOT dice round or Player"
