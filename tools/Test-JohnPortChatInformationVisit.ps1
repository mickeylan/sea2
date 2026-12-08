$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnFacility1Resources','JohnFacility1MenuScreen','JohnPostedQuoteCursor','JohnPortChatResources','JohnPortChatPortraits','JohnPortChatConversationScreen','JohnPortChatRoster','JohnPortChatTableScreen','JohnSourceRandom','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWindowRestore','JohnPortChatSelection','JohnPortChatInformation','JohnPortChatHiringScreen','JohnPortChatHiringVisit','JohnPriceChoice','JohnWaitIndicator','JohnPortChatVisit')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Tests {public static class InformationVisitOracle {
 static long n;static void C(bool b,string m){n++;if(!b)throw new Exception(m);}
 static void Drain(Sea2.Prototype.JohnPortChatVisit v,byte[] c,ref long t,Sea2.Prototype.JohnPortChatVisit.Phase phase){for(int i=0;i<200&&v.Stage!=phase;i++){t+=20000;v.Poll(c,0,t);}C(v.Stage==phase,"phase terminates");}
 public static void Run(){string root="Assets/StreamingAssets/OriginalCity/";var ui=File.ReadAllBytes(root+"john-dialogue-ui.bytes");var text=new Sea2.Prototype.JohnPortChatResources(File.ReadAllBytes(root+"john-port-chat.bytes"));var faces=new Sea2.Prototype.JohnPortChatPortraits(File.ReadAllBytes(root+"john-port-chat-portraits.bytes"));byte[] bank=File.ReadAllBytes(root+"john-port-chat-information.bytes");
 foreach(int anim in new[]{0,1})foreach(int actor in new[]{85,96}){
  byte[] ds=new byte[65536],b=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(b,0,ds,0xca4,b.Length);ds[0x12b5]=0;ds[0xcae]=0;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0x8a1e]=24;ds[0xca4]=(byte)anim;byte[] before=(byte[])ds.Clone(),c=new byte[307200];
  var rng=new Sea2.Prototype.JohnSourceRandom(0x12345678);var oracle=new Sea2.Prototype.JohnSourceRandom(0x12345678);var clock=new Sea2.Prototype.JohnDriverIrqClock();long t=0;var v=new Sea2.Prototype.JohnPortChatVisit(ds,c,ui,text,faces,rng,clock);v.ConnectInformation(bank);
  // Natural sourceinitial roster85/96. No candidate or fleet rewriting.
  v.Poll(c,actor==85?30:31,t);oracle.Next(100);v.Poll(c,13,t);oracle.Next(100);Drain(v,c,ref t,Sea2.Prototype.JohnPortChatVisit.Phase.GreetingWait);C(v.SelectedActor==actor,"real sourceinitial actor");v.Poll(c,13,t);C(v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.Menu,"greetingack");
  uint atMenu=rng.State;C(v.Poll(c,13,t)&&v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.MenuRestore,"informationselection startsMENU796D");C(rng.State==atMenu,"rand8-4 delayeduntilMENUrestore");
  Drain(v,c,ref t,Sea2.Prototype.JohnPortChatVisit.Phase.InformationWait);int chosen=oracle.Next(8);chosen-=Math.Min(oracle.Next(4),chosen);C(v.InformationPort==chosen&&rng.State==oracle.State,"exactsharedrand8then4after5waits");
  byte[] state=v.State();int ptr=0x12b6+50*actor;C(state[0xbb38]==actor&&(state[0xaeea]|state[0xaeeb]<<8)==ptr,"original7A0D wrapperwrites");
  C(!v.Poll(c,65,t)&&v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.InformationWait,"information490Bletterreject");t+=500000;v.Poll(c,0,t);C(rng.State==oracle.State,"timeoutonlyindicator-noRNG");v.Poll(c,27,t);C(v.Stage==Sea2.Prototype.JohnPortChatVisit.Phase.PanelRestore,"informationACKreturnspanelnotMENU3");Drain(v,c,ref t,Sea2.Prototype.JohnPortChatVisit.Phase.Selection);C(v.MenuRestoreWaits==(anim==1?5:0)&&v.PanelRestoreWaits==(anim==1?10:0),"separatecorrectwaits");
  v.Poll(c,27,t);oracle.Next(100);Drain(v,c,ref t,Sea2.Prototype.JohnPortChatVisit.Phase.Finished);C(rng.State==oracle.State,"finalTABLEcancelonlyrand100");state=v.State();for(int i=0;i<65536;i++){C(ds[i]==before[i],"inputclone");if(!(i>=0x538&&i<0x628)&&i!=0xb0a2&&i!=0xbd8c&&i!=0xbd8d&&i!=0xa14c&&i!=0xa14d&&i!=0xa15e&&i!=0xa15f&&i!=0x8a28&&i!=0xbb38&&i!=0xaeea&&i!=0xaeeb)C(state[i]==before[i],"sourceDSwritesonly");}
 }
 Console.WriteLine("PASS6710 connectedowner fouractor-animationroutes/"+n+" assertions/MENU5waitBEFORErand8-rand4/originalBB38-AEEA/message490B/panel10wait/TABLErebuild/sourceDSbounds; NOTnormalPlayer hiring orstorytask");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Tests.InformationVisitOracle]::Run()
