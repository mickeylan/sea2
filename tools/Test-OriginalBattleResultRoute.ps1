$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/OriginalBattleResultRoute.cs
# Packet table106C0, little-endian CS0FEA offsets. Validate table bytes against
# returned branch destinations; no rereading original/cache/any save file.
$raw='340871093408a70934087b0a34087b0a3408a709'
$b=New-Object byte[] ($raw.Length/2);for($i=0;$i-lt$b.Length;$i++){$b[$i]=[Convert]::ToByte($raw.Substring(2*$i,2),16)}
$target=@(0x106d4,0x10811,0x106d4,0x10847,0x106d4,0x1091b,0x106d4,0x1091b,0x106d4,0x10847)
for($i=0;$i-lt10;$i++){
 if((0xfea0+[BitConverter]::ToUInt16($b,2*$i))-ne$target[$i]){throw 'Packet table address'}
 $entry=[Sea2.Prototype.OriginalBattleResultRoute]::Entry([byte]$i).ToString()
 $wanted='Common106D4';switch($i){1{$wanted='Entry10811'}3{$wanted='Entry10847'}5{$wanted='Entry1091B'}7{$wanted='Entry1091B'}8{$wanted='ScriptGate8'}9{$wanted='Entry10847'}}
 if($entry-ne$wanted){throw "Route$i"}
}
for($i=10;$i-lt256;$i++){if([Sea2.Prototype.OriginalBattleResultRoute]::Entry([byte]$i)-ne[Sea2.Prototype.OriginalBattleResultEntry]::CommonTail){throw 'Large code'}}
for($exit=0;$exit-lt65536;$exit++){if([Sea2.Prototype.OriginalBattleResultRoute]::MayEnterSeaRebuild([uint16]$exit)-ne($exit-eq0)){throw 'Rebuild gate'}}
Write-Output 'PASS battle returned10wordtable/256distinctcode-routes/8preempted/65536exitgates; NO booleanwin/awards/cleanup/normalbattle integration claims'
