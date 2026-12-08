$ErrorActionPreference='Stop'
Add-Type -Path 'Assets/Scripts/JohnPortChatPortraits.cs'
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-chat-portraits.bytes')
$p=New-Object Sea2.Prototype.JohnPortChatPortraits -ArgumentList (,$b)
$n=0
foreach($id in @(85,96)) {
 $a=$p.Portrait($id)
 if($a.Length -ne 5120){throw 'size'}
 $file=if($id -eq 85){'ChatFace44/portrait44.indices'}else{'ChatFace96Corrected/actor96.indices'}
 $raw=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/'+$file)
 for($i=0;$i -lt 5120;$i++){if($a[$i] -ne $raw[$i]){throw "pixel mismatch actor=$id index=$i"};$n++}
 $a[0]=255
 if($p.Portrait($id)[0] -gt 7){throw 'getter clone'}
}
$b[10]=255
if($p.Portrait(85)[0] -gt 7){throw 'input clone'}
$bad=$false
try {$p.Portrait(84)} catch [NotSupportedException] {$bad=$true}
if(!$bad){throw 'unknown actor accepted'}
foreach($at in @(0,8,10,5130,10251)) {
 $corrupt=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-chat-portraits.bytes')
 $corrupt[$at]=$corrupt[$at] -bxor 1
 $bad=$false
 try {New-Object Sea2.Prototype.JohnPortChatPortraits -ArgumentList (,$corrupt)|Out-Null} catch {$bad=$true}
 if(!$bad){throw "corrupt bank accepted at $at"}
}
Write-Output "PASS port chat portraits: $n original local pixels/input-getter clones/5 corruptbanks/unknownactor refusal; resource prerequisite NOT TABLE86 or conversation Player acceptance"
