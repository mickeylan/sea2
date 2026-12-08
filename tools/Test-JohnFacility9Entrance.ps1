$ErrorActionPreference='Stop'
$raw=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/SNR1-slot9-7ae-7f9.bin')
$hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($raw)).Replace('-','').ToLowerInvariant()
if($hash-ne'2bf320b0f0ae469d8e90c20dbfbab209800c8fb018ef26ff7a408f406d7452b6'-or$raw.Length-ne75){throw 'slot9 static source identity'}
$prefix=[BitConverter]::ToString($raw[0..14]).Replace('-','').ToLowerInvariant()
if($prefix-ne'0c3f0001ac00078bc000c800adc7f8'){throw 'slot9 literal initial path not word63=1/AC0/C000/MSGAD/C7/F8'}
$source=(Get-Content Assets/Scripts/JohnFirstTradeEvent.cs -Raw)+"`n"+(Get-Content Assets/Scripts/JohnInitialFacilityVisit.cs -Raw)+"`n"+(Get-Content Assets/Scripts/JohnFacility9Resources.cs -Raw)
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"+([regex]::Replace($source,'(?m)^using [^;]+;\r?\n',''))
$oracle=@'
namespace Sea2.Prototype { public static class Facility9Oracle {
 public static void Run(byte[] first,byte[] ui,byte[] bank) {
  var resources=new JohnFacility9Resources(bank);if(resources.Message().Length!=34||resources.Glyphs().Count!=14)throw new Exception("bound");
  foreach(int flags in new[]{0,16}) {
   byte[] s=new byte[65536];s[0xcd6]=(byte)flags;s[0x532]=21;s[0x533]=4;s[0x534]=16;s[0x12da]=1;s[0x12dc]=21;s[0xde7]=255;
   var v=new JohnInitialFacilityVisit(first,s,28,9,ui,bank);
   if(v.Facility!=9||v.Message!=0xad||v.Slot!=0||v.Finished)throw new Exception("initial page");
   byte[] active=v.State();if(active[0xde6]!=1||active[0xde7]!=0||active[0xb876]!=9||active[0xcd6]!=flags||s[0xde7]!=255)throw new Exception("source word/preserved flags/input clone");
   v.CompleteWait();byte[] done=v.State();if(!v.Finished||v.ScriptReturn!=0||done[0xcd6]!=flags||done[0xd5c]!=0)throw new Exception("one wait F8 return0");
   bool refused=false;try{v.CompleteWait();}catch(InvalidOperationException){refused=true;}if(!refused)throw new Exception("duplicate wait");
  }
 }
}}
'@
Add-Type -TypeDefinition ($source+"`n"+$oracle)
[Sea2.Prototype.Facility9Oracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-first-trade-event.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-facility-entrances.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-facility9-entrance.bytes'))
Write-Output 'PASS slot9 initial flags0/10/word63 high-byte clear/sourceMSGAD one wait/return0/34boundedbytes/14PATglyphs/clones/duplicate-wait refused; not later slot9 service certification'
