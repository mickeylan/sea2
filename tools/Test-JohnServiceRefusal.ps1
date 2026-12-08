$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Text;using System.Globalization;using System.Security.Cryptography;using Sea2.Prototype;'
foreach($n in @('JohnServiceRefusalVisit','JohnTradeSpeaker','JohnCrewHireDialogue','JohnCrewResources','JohnGeneratedPortraits','JohnPortChatHiringScreen','JohnFacility1Resources','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWaitIndicator','JohnWindowRestore','JohnPostedQuoteScreen','JohnPostedQuoteCursor','JohnPostedQuote')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class ServiceRefusalOracle {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 public static void Run(){var text=new JohnFacility1Resources(File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes"));int routes=0;
 foreach(int high in new[]{0,1,32767,32768,65535})for(int low=0;low<12;low++){
 byte[] gate=new byte[65536];gate[0x12ae]=(byte)low;gate[0x12b0]=(byte)high;gate[0x12b1]=(byte)(high>>8);C(JohnServiceRefusalVisit.Insufficient(gate)==(high>=32768||(high==0&&low<10)),"signed high/unsigned low source cash gate");}
 foreach(int actor in new[]{69,120,255})foreach(bool animation in new[]{false,true})foreach(int key in new[]{13,27,48}){
 byte[] ds=new byte[65536];for(int i=0;i<30;i++)ds[0x2e1b+i]=255;if(actor!=255){ds[0x2e1b]= (byte)actor;int p=0x12b6+50*actor;ds[p+46]=4;ds[p+26]=31;}ds[0xca4]=(byte)(animation?1:0);ds[0x12ae]=9;byte[] input=(byte[])ds.Clone(),c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)(i%16);byte[] before=(byte[])c.Clone();var bounds=new List<int>();var clock=new JohnDriverIrqClock();
 var v=new JohnServiceRefusalVisit(ds,Load,b=>new byte[8],text,clock,b=>{bounds.Add(b);return 0;});C(bounds.Count==0&&v.MessageId==0&&!clock.Busy,"preflight no RNG/wait/publication");for(int i=0;i<c.Length;i++)C(c[i]==before[i],"preflight canvas untouched");v.Begin(c);C(v.Speaker==actor&&v.MessageId==0x93&&!v.Finished,"source9076 speaker and93");C(bounds.Count==(actor>=120?2:0),"only high actor source3FFF-7");if(actor>=120)C(bounds[0]==16383&&bounds[1]==7,"ordered fallback draws");C(!v.Key(c,32)&&!v.Key(c,65),"strict490B keys");C(v.Key(c,key)&&!v.Key(c,13),"one ACK then input excluded");long now=0;int guard=0;while(!v.Finished){C(guard++<200&&!v.Key(c,13),"exclusive restore");now+=20000;v.Poll(c,now);}C(v.RestoreWaits==(animation?10:0),"lower796D ten waits");for(int i=0;i<c.Length;i++)C(c[i]==before[i],"full restored canvas");for(int i=0;i<65536;i++)C(ds[i]==input[i],"business input immutable");C(!v.Poll(c,now)&&!clock.Busy,"finished no replay");routes++;}
 Console.WriteLine("PASS service refusal"+routes+" synthetic routes/source signed-high-low cash gate/9076 fixed69-high120-emptyFF/ordered3FFF-7-only-after-entryACK/strict93ACK/lower796D10/sharedIRQ/fullcanvas-inputDS/"+checks+" assertions; NOT actual Player or MSG92 parent");}
}
'@
Add-Type -TypeDefinition $source
[ServiceRefusalOracle]::Run()
