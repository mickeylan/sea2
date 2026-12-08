$ErrorActionPreference='Stop'
$files=@('JohnPortChatResources','JohnPortChatRoster','JohnPortChatTableScreen','JohnSourceRandom','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWindowRestore','JohnPortChatSelection')
$source=''
foreach($f in $files){$s=Get-Content -Raw ('Assets/Scripts/'+$f+'.cs');if($source.Length -gt 0){$s=$s -replace '(?m)^using [^\r\n]+',''};$source+=$s}
$test=@'
namespace Sea2.Tests {
using System;
using Sea2.Prototype;
public static class ChatSelectionTest {
 static long assertions;
 static void Check(bool b,string m){if(!b)throw new Exception(m);assertions++;}
 public static string Run(byte[] ui,byte[] bank){
  var resources=new JohnPortChatResources(bank);
  for(int animated=0;animated<2;animated++)foreach(int last in new[]{13,27,48}){
   byte[] ds=new byte[65536];ds[0x12b5]=0;ds[0xcae]=3;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0x12b6+44]=4;ds[0xca4]=(byte)animated;
   foreach(int actor in new[]{85,96}){int p=0x12b6+50*actor;ds[p+49]=32;ds[p+44]=255;ds[p+45]=3;}
   byte[] beforeDS=(byte[])ds.Clone();byte[] canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)((i+i/640)%16);byte[] before=(byte[])canvas.Clone();
   var rng=new JohnSourceRandom(0x12345678);var oracle=new JohnSourceRandom(0x12345678);var clock=new JohnDriverIrqClock();
   var owner=new JohnPortChatSelection(ds,canvas,ui,resources,rng,clock);Check(rng.State==oracle.State,"entry no RNG");
   foreach(int key in new[]{0,65,30,31,31,0,last}){owner.Poll(canvas,key,0);oracle.Next(100);Check(rng.State==oracle.State,"one draw100 everypoll includingzero");}
   Check(owner.PollDraws==7&&owner.Restoring&&!owner.Finished&&owner.SelectedActor==-1,"no callback before last796D wait");
   for(int i=0;i<65536;i++)Check(ds[i]==beforeDS[i],"inputDS unchanged");
   uint saved=rng.State;long time=0;int polls=0;
   while(!owner.Finished&&polls++<100){time+=20000;owner.Poll(canvas,13,time);Check(rng.State==saved&&owner.PollDraws==7,"restoring must not pollRNG or input");if(!owner.Finished)Check(owner.SelectedActor==-1,"no actor beforefinalwait");}
   Check(owner.Finished&&!clock.Busy,"restoration terminates and releases F1");Check(owner.RestoreWaits==(animated==1?13:0),"200height13 waits incl finalpair");Check(owner.SelectedActor==(last==13?96:-1),"source row index mappingafterrestore orcancel");
   for(int i=0;i<307200;i++)Check(canvas[i]==before[i],"fullcanvas796D target");
   Check(!owner.Poll(canvas,0,time+1)&&rng.State==saved,"terminal no extra draw");byte[] output=owner.State;output[0x538]=1;Check(owner.State[0x538]==85,"state cloned and actualrosterpublished");
  }
  return "PASS TABLE86 actual-roster selection6routes/"+assertions+" assertions/shared5A24-draw100-everypoll-includingzero/noRNGduring796D/13finalpairF1waits/callback-afterrestore/fullDS-input-and307200canvas/cancel27+0; prerequisite NOT8CEB conversation or normalPlayer";
 }
}
}
'@
Add-Type -TypeDefinition ($source+$test)
[Sea2.Tests.ChatSelectionTest]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-chat.bytes'))
