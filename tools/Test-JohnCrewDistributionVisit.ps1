$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Text;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`n"
foreach($n in @('JohnCrewDistributionVisit','JohnCrewDistributionScreen','JohnCrewTableScreen','JohnCrewResources','JohnCrewCareerSession','JohnCrewFlow','JohnCrewArithmetic','JohnQuantityInput','JohnQuantityScreen','JohnPriceChoice','JohnPostedQuoteCursor','JohnWindowRestore','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnFirstTradeEvent','JohnSlot7Event','JohnSlot1Event09','JohnEvent10','JohnEvent11','JohnInitialEntryFields')){
 $source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"
}
$source+=@'
public static class CrewDistributionCheck {
 static int checks,waits;static long now;static int draws;
 static void C(bool b,string why){checks++;if(!b)throw new Exception(why);}
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static byte[] Font(byte a){byte[] g=new byte[8];for(int y=0;y<8;y++)g[y]=(byte)(a+17*y);return g;}
 static int Random(int n){C(n==100,"only outer rand100");return draws++%100;}
 static int W(byte[] s,int p){return s[p]|s[p+1]<<8;}
 static byte[] State(){
   var a=new Sea2.Prototype.JohnSlot7Event(Load("john-slot7-event.bytes"));a.Begin();while(!a.Finished)a.CompleteWait();
   var b=new Sea2.Prototype.JohnSlot1Event09(Load("john-slot1-event09.bytes"),a.State());b.Begin();while(!b.Finished)b.CompleteWait();
   var c=new Sea2.Prototype.JohnEvent10(Load("john-event10.bytes"),b.State(),24);c.Begin();while(!c.Finished)c.CompleteWait();
   var d=new Sea2.Prototype.JohnEvent11(Load("john-event11.bytes"),c.State(),24,false);while(!d.Finished)d.CompleteWait();
   byte[] s=d.State();Sea2.Prototype.JohnInitialEntryFields.BeforeRandom(s);return s;
 }
 static void FinishRestore(Sea2.Prototype.JohnCrewDistributionVisit v,byte[] c){
   int startDraw=draws,guard=0,crewBefore=W(v.State(),0x2ea1);var owners=new List<Sea2.Prototype.JohnWindowRestore>();var expected=new List<int>();bool animated=(v.State()[0xca4]&1)!=0;
   while(v.Restoring){var r=(Sea2.Prototype.JohnWindowRestore)typeof(Sea2.Prototype.JohnCrewDistributionVisit).GetField("restore",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(v);if(!owners.Contains(r)){owners.Add(r);expected.Add(!animated?0:v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.TableRestore?13:v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.ConfirmationRestore?4:10);}
    C(!v.Key(c,13),"input during restore");C(W(v.State(),0x2ea1)==crewBefore,"crew immutable before each pending restoration poll");now+=1000000;v.Poll(c,now);waits++;C(++guard<60,"restore stuck");if(v.Restoring)C(W(v.State(),0x2ea1)==crewBefore,"crew immutable throughout pending restoration");
   }
   for(int i=0;i<owners.Count;i++)C(owners[i].Finished&&owners[i].Waits==expected[i],"measured completed13-10-4-10 original waits");C(draws==startDraw,"restore random mutation");
 }
 public static void Run(){
   for(int bad=0;bad<2;bad++){
    byte[] s=State(),c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)(i&15);int at=bad==0?0x2ea1:0x5892+22*s[0x2ea8]+18;s[at]=255;s[at+1]=255;byte[] dsBefore=(byte[])s.Clone(),canvasBefore=(byte[])c.Clone();draws=0;int fonts=0;var clock=new Sea2.Prototype.JohnDriverIrqClock();bool refused=false;
    try{new Sea2.Prototype.JohnCrewDistributionVisit(s,c,Load,delegate(byte ch){fonts++;return Font(ch);},clock,Random);}catch(NotSupportedException x){refused=x.Message=="Crew signed numeric domain not covered";}
    C(refused&&!clock.Busy&&draws==0&&fonts==0,"signed-domain refusal BEFORE font-RNG-F1-publication");for(int i=0;i<65536;i++)C(s[i]==dsBefore[i],"signed refusal fullDS immutable");for(int i=0;i<c.Length;i++)C(c[i]==canvasBefore[i],"signed refusal fullcanvas immutable");
    var good=new Sea2.Prototype.JohnCrewDistributionVisit(State(),c,Load,Font,clock,Random);C(good.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.Table&&!clock.Busy,"valid construction after refusal no ownership leak");
   }
   for(int animated=0;animated<2;animated++)for(int route=0;route<3;route++){
     byte[] s=State();s[0xca4]=(byte)((s[0xca4]&254)|animated);
     // route0 genuine story-derived crew0; routes1/2 explicitly synthetic20crew to test No/Yes.
     if(route!=0)s[0x2ea1]=20;
     byte[] before=(byte[])s.Clone(),c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)((i*7)&15);
     var clock=new Sea2.Prototype.JohnDriverIrqClock();now=0;draws=0;
     var v=new Sea2.Prototype.JohnCrewDistributionVisit(s,c,Load,Font,clock,Random);
     C(v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.Table,"initial TABLE");
     for(int i=0;i<65536;i++)C(s[i]==before[i],"constructor input clone");
     C(v.Key(c,13),"select row0");FinishRestore(v,c);C(v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.Quantity,"numeric follows table796D");
     C(v.Maximum==(route==0?0:20),"numeric min crew-capacity");int draw=draws;
     C(!v.Key(c,32),"numeric Space ignored");if(route!=0)C(v.Key(c,53),"digit5");C(v.Key(c,13),"numeric Enter");
     FinishRestore(v,c);C(draws==draw,"quantity random-free");
     if(route!=0){
       C(v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.Confirmation,"35A confirmation");
       byte[] pending=v.State();C(W(pending,0x2ea1)==20,"no premature crew write");
       if(route==1)C(v.Key(c,29),"No selection independent of Esc outcome");var popup=(Sea2.Prototype.JohnPriceChoice)typeof(Sea2.Prototype.JohnCrewDistributionVisit).GetField("choice",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(v);byte[] plain=(byte[])c.Clone();for(int y=popup.LogicalY+62;y<popup.LogicalY+82;y++)for(int x=popup.X+16+64*popup.Selection;x<popup.X+64+64*popup.Selection;x++)plain[y*640+x]^=7;
       C(v.Key(c,route==1?27:13),"No/Yes choice");C(v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.ConfirmationRestore&&v.RestoreWaits==0,"terminal choice starts before first796Dwait");for(int i=0;i<c.Length;i++)C(c[i]==plain[i],"fullcanvas source unhighlight BEFORE first796Dpoll");
       if(animated!=0)C(W(v.State(),0x2ea1)==20,"choice submit before restoration writes");
       FinishRestore(v,c);
     }
     C(v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.Table,"panel restore returns TABLE");
     C(W(v.State(),0x2ea1)==(route==2?5:route==1?20:0),"final accepted crew");
     C(v.Key(c,27),"TABLE Esc");FinishRestore(v,c);C(v.Stage==Sea2.Prototype.JohnCrewDistributionVisit.Phase.Finished,"distribution final return");
     byte[] done=v.State();for(int i=0;i<65536;i++){
       bool allowed=i==0x538||i==0x539||i==0x2ea1||i==0x2ea2||i==0x52f0;
       C(allowed||done[i]==before[i],"full DS bounds "+i);
     }
     C(done[0xcb0]==before[0xcb0]&&W(done,0x12ae)==W(before,0x12ae),"no dailyflag or money write");
     C(!v.Key(c,13),"finished refuses repeated submission");
   }
   Console.WriteLine("PASS crew mode0 distribution6 animated/immediate routes/"+checks+" assertions/"+waits+" restore polls/genuine-storycrew0 plus explicit synthetic20-to5-No-Yes/table13-numeric10-choice4-panel10 waits/no-write-before-finalrestore/full64Kbounds; NOT normalPlayer certification");
 }
}
'@
Add-Type -TypeDefinition $source
[CrewDistributionCheck]::Run()
