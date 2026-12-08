$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnFacility1Resources','JohnFacility1MenuScreen','JohnPostedQuoteCursor','JohnPortChatResources','JohnPortChatPortraits','JohnPortChatConversationScreen','JohnPortChatRoster','JohnPortChatTableScreen','JohnSourceRandom','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWindowRestore','JohnPortChatSelection','JohnPortChatInformation','JohnPortChatHiringScreen','JohnPortChatHiringVisit','JohnPriceChoice','JohnWaitIndicator','JohnPortChatVisit')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Tests {public static class ChatVisitOracle {
 static long assertions;static void Check(bool b,string m){assertions++;if(!b)throw new Exception(m);}
 static void Same(byte[] a,byte[] b,string m){for(int i=0;i<a.Length;i++)Check(a[i]==b[i],m+"/"+i);}
 static void Drain(Sea2.Prototype.JohnPortChatVisit v,byte[] c,Sea2.Prototype.JohnSourceRandom rng,ref long now,Sea2.Prototype.JohnPortChatVisit.Phase target){uint state=rng.State;for(int n=0;n<150&&v.Stage!=target;n++){now+=20000;v.Poll(c,13,now);Check(rng.State==state,"no poll RNG/input during796D");}Check(v.Stage==target,"bounded phase terminates");}
 public static void Run(){
  var ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var text=new Sea2.Prototype.JohnPortChatResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-chat.bytes"));var faces=new Sea2.Prototype.JohnPortChatPortraits(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-chat-portraits.bytes"));
  for(int anim=0;anim<2;anim++)foreach(int actor in new[]{85,96}){
   byte[] ds=new byte[65536];ds[0x12b5]=0;ds[0xcae]=3;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0x12b6+44]=4;ds[0x8a1e]=24;ds[0xca4]=(byte)anim;
   foreach(int a in new[]{85,96}){int p=0x12b6+50*a;ds[p+49]=32;ds[p+44]=255;ds[p+45]=3;}
   byte[] originalDS=(byte[])ds.Clone(),c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)((i*3+i/640)%16);byte[] before=(byte[])c.Clone();
   var rng=new Sea2.Prototype.JohnSourceRandom(0x12345678);var expectedRng=new Sea2.Prototype.JohnSourceRandom(0x12345678);var clock=new Sea2.Prototype.JohnDriverIrqClock();long now=0;
   var v=new Sea2.Prototype.JohnPortChatVisit(ds,c,ui,text,faces,rng,clock);Check(rng.State==expectedRng.State,"entry no RNG");
   foreach(int key in new[]{0,actor==96?31:30,13}){v.Poll(c,key,now);expectedRng.Next(100);Check(rng.State==expectedRng.State,"source5A24 one draw per poll inclzero");}
   Drain(v,c,rng,ref now,Sea2.Prototype.JohnPortChatVisit.Phase.GreetingWait);Check(v.SelectedActor==actor,"row-to-actor after13waits");Check(v.TableRestoreWaits==(anim==1?13:0),"TABLE13pair waits");
   byte[] s=v.State();int pActor=0x12b6+50*actor;Check(s[0xb0a2]==actor&&(s[0xbd8c]|s[0xbd8d]<<8)==pActor,"8CEB B0A2-BD8C source writes");Same(ds,originalDS,"callerDS immutable");
   byte[] greeting=(byte[])c.Clone();uint savedRng=rng.State;v.Poll(c,65,now);Check(v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.GreetingWait&&rng.State==savedRng,"letter notack");Same(c,greeting,"letter noinstantpaint");
   now+=500000;v.Poll(c,0,now);Check(v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.GreetingWait,"IRQ only blinks, no auto advance");
   v.Poll(c,13,now);Check(v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.Menu&&!clock.Busy,"one wait ACK then7F6E MSG4B MENU3");
   byte[] menu=(byte[])c.Clone();v.Poll(c,13,now);Check(v.UnsupportedBusinessRow==0&&v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.Menu,"unimplemented row0 explicit boundary not fakecallback");Same(c,menu,"unimplemented no repaint");
   v.Poll(c,31,now);Check(v.Selection==1,"MENU3 secondrow");v.Poll(c,13,now);Check(v.UnsupportedBusinessRow==1&&v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.Menu,"unimplemented row1 no guessedcallback");
   v.Poll(c,27,now);Check(v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.MenuRestore,"not instantmenu return");
   Drain(v,c,rng,ref now,Sea2.Prototype.JohnPortChatVisit.Phase.Selection);Check(v.MenuRestoreWaits==(anim==1?5:0)&&v.PanelRestoreWaits==(anim==1?10:0),"separate76height5 and144height10waits");Check(!clock.Busy,"owner release");
   v.Poll(c,27,now);expectedRng.Next(100);Check(rng.State==expectedRng.State,"rebuiltTABLE freshpoll sharedRNG");Drain(v,c,rng,ref now,Sea2.Prototype.JohnPortChatVisit.Phase.Finished);Same(c,before,"outer Esc returns originalfullcanvas");
   Check(v.TableRestoreWaits==(anim==1?26:0),"twoTABLErestore totals");Check(!v.Poll(c,13,now+1)&&rng.State==expectedRng.State,"terminal noinput/noRNG");Same(ds,originalDS,"all callerDS unchanged");
  }
  Console.WriteLine("PASS8E73-FF8CEB fouractor-animationroutes/"+assertions+" assertions/TABLE13waits/MSG48-490B-7F6E-MSG4B-MENU3BL2/menu5panel10waits/rebuildTABLE/cancel/noinjectedfleet/no-guessed-business; owner component NOT normalPlayer acceptance");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Tests.ChatVisitOracle]::Run()
