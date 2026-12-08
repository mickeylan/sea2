$ErrorActionPreference='Stop'
# Pure contract fixture: no originals, saves/cache, UI, daily owner or sea model.
$oracle=@'
using System;
using Sea2.Prototype;
public static class PortReservationOracle {
 static int n;
 static void C(bool ok,string message){n++;if(!ok)throw new Exception("Reservation assertion "+n+": "+message);}
 static int A(ushort p,int offset){return (p+offset)%65536;}
 static byte[] Fixture(ushort p,byte packed,byte wait,byte flags){
  var ds=new byte[65536];for(int i=0;i<ds.Length;i++)ds[i]=(byte)(i*19+31);
  ds[A(p,16)]=packed;ds[A(p,17)]=wait;ds[A(p,18)]=flags;return ds;
 }
 static void Same(byte[] expected,byte[] actual){
  C(actual.Length==65536,"DS64K");for(int i=0;i<65536;i++)C(expected[i]==actual[i],"DS byte "+i);
 }
 static void Reject(Action action){bool caught=false;try{action();}catch(InvalidOperationException){caught=true;}C(caught,"stage or random rejection");}
 static void BadRow(Action action){bool caught=false;try{action();}catch(ArgumentOutOfRangeException){caught=true;}C(caught,"invalid row");}
 static byte Wait(int rel,int flags,int r){
  // Independent real-number quotient followed by explicit toward-zero truncation.
  int divisor=(flags/16%2==0)?5:85;
  int total=r+(int)Math.Truncate((110.0-rel)/divisor);
  return (byte)((total%256+256)%256);
 }
 static uint Step(uint x){return (uint)(((ulong)x*1103515245UL+12345UL)&0xffffffffUL);}
 public static int Run(){
  ushort p=0x5c18;
  // Every flag and relation byte, all three rand3 results. Covers negative
  // numerators, truncation around zero, mask16 vs bool1 and LOW8 wrapping.
  for(int flags=0;flags<256;flags++)for(int rel=0;rel<256;rel++)for(int r=0;r<3;r++)
   C(JohnPortReservationFlow.CalculateWait((byte)rel,(byte)flags,r)==Wait(rel,flags,r),"signed truncation / LOW8");
  C(JohnPortReservationFlow.CalculateWait(110,0,0)==0,"zero wait not clamped");
  C(JohnPortReservationFlow.CalculateWait(111,0,0)==0,"negative fractional quotient truncates toward zero");
  C(JohnPortReservationFlow.CalculateWait(115,0,0)==255,"negative quotient wraps to byte");
  C(JohnPortReservationFlow.CalculateWait(0,16,0)==1,"literal bit16 yields divisor85");
  foreach(int bad in new[]{-1,3,255})Reject(delegate{JohnPortReservationFlow.CalculateWait(0,0,bad);});

  // Existing bookings precede identity/relation gates, including record11=FF.
  foreach(byte packed in new byte[]{0,1,6,0x20,0xfe})for(int wait=0;wait<256;wait++){
   var ds=Fixture(p,packed,(byte)wait,0);var f=new JohnPortReservationFlow(ds,p,0,0);
   C(f.Stage==(wait==0?JohnPortReservationStage.Result26CB4:JohnPortReservationStage.Message219),"existing before admission");
   var after=f.State();C(after[A(p,16)]==packed&&after[A(p,17)]==wait,"no eager record clear");
   if(wait!=0)C(f.MessageId==0x219,"waiting message219");
   Reject(delegate{f.SelectFirst(0);});Reject(delegate{f.SelectSecond(0,null);});
   if(wait!=0)Reject(delegate{f.Complete26CB4(ds);});
  }
  for(int packed=0;packed<255;packed++)foreach(byte wait in new byte[]{0,1,255}){
   var f=new JohnPortReservationFlow(Fixture(p,(byte)packed,wait,0),p,16,255);
   C(f.Stage==(wait==0?JohnPortReservationStage.Result26CB4:JohnPortReservationStage.Message219),"all nonFF booking bytes");
  }
  // Identity bypass and both strict admission boundaries; stale record11 must
  // not prevent admission when record10 is FF.
  for(int flags=0;flags<256;flags++)foreach(byte parity in new byte[]{0,1})foreach(byte rel in new byte[]{0,39,40,41,79,80,81,110,255}){
   var ds=Fixture(p,255,173,parity);var f=new JohnPortReservationFlow(ds,p,(byte)flags,rel);
   bool allowed=flags/16%2!=0||rel>=(parity==0?80:40);
   C(f.Stage==(allowed?JohnPortReservationStage.FirstSelection:JohnPortReservationStage.Message215),"gate equality/bypass");
   var snapshot=f.State();C(snapshot[A(p,16)]==255&&snapshot[A(p,17)]==173,"admission no record write");
   if(allowed){C(f.SelectionCount==7,"first seven rows");f.SelectFirst(255);C(f.Stage==JohnPortReservationStage.Finished,"first cancel");}
   else{C(f.MessageId==0x215,"rejected MSG215");f.CompleteMessageWait(ds);C(f.Stage==JohnPortReservationStage.Finished,"rejection wait complete");}
  }
  for(int record12=0;record12<256;record12++)foreach(byte rel in new byte[]{39,40,79,80}){
   var f=new JohnPortReservationFlow(Fixture(p,255,9,(byte)record12),p,0,rel);
   C((f.Stage==JohnPortReservationStage.FirstSelection)==(rel>=(record12%2==0?80:40)),"only record12 bit01 used");
  }
  // Byte-for-byte write boundaries, pointer wrap, cancellation differences,
  // category6 menu2D and all 7*3*3 success paths.
  foreach(ushort pointer in new ushort[]{0,0x5c18,0xffef,0xfff0,0xffff}){
   var initial=Fixture(pointer,255,173,1);
   var cancel=new JohnPortReservationFlow(initial,pointer,16,0);cancel.SelectFirst(255);Same(initial,cancel.State());
   for(int category=0;category<7;category++){
    var cancelled=new JohnPortReservationFlow(initial,pointer,16,0);cancelled.SelectFirst(category);
    C(cancelled.SelectionCount==3&&cancelled.SecondMenuId==(category==6?0x2d:0x2c),"second menu ID/count");
    var first=(byte[])initial.Clone();first[A(pointer,16)]=(byte)category;Same(first,cancelled.State());
    cancelled.SelectSecond(255,delegate(int b){throw new Exception("cancel drew RNG");});
    C(cancelled.Stage==JohnPortReservationStage.Finished,"second cancel ends");Same(initial,cancelled.State());
    for(int selection=0;selection<3;selection++)for(int random=0;random<3;random++){
     var f=new JohnPortReservationFlow(initial,pointer,16,0);f.SelectFirst(category);int draws=0;
     byte packed=(byte)(category+selection*16);
     f.SelectSecond(selection,delegate(int bound){
      draws++;C(bound==3,"exact rand3 bound");C(f.Stage==JohnPortReservationStage.DrawingRandom,"nonreplayable draw phase");
      var atDraw=f.State();C(atDraw[A(pointer,16)]==packed&&atDraw[A(pointer,17)]==173,"packed10 before rand; old11 until draw");
      Reject(delegate{f.SelectSecond(selection,null);});return random;
     });
     C(draws==1&&f.Stage==JohnPortReservationStage.Message218&&f.MessageId==0x218,"one draw then MSG218 wait");
     var expected=(byte[])initial.Clone();expected[A(pointer,16)]=packed;expected[A(pointer,17)]=Wait(0,16,random);Same(expected,f.State());
     Reject(delegate{f.Complete26CB4(expected);});f.CompleteMessageWait(expected);
     C(f.Stage==JohnPortReservationStage.Finished&&draws==1,"wait completion no query or more RNG");Same(expected,f.State());
     Reject(delegate{f.CompleteMessageWait(expected);});Reject(delegate{f.SelectSecond(selection,null);});
    }
   }
  }
  // Real shared LCG owner: exactly one advance, continues on the same timeline.
  foreach(uint seed in new uint[]{0,1,12345,0xffffffff})foreach(byte flags in new byte[]{0,16,255})foreach(byte rel in new byte[]{80,109,110,111,115,255}){
   var timeline=JohnRandomTimeline.AtExplicitEntry(seed);uint expected=Step(seed);int r=(int)((expected>>16)&32767)%3;
   var f=new JohnPortReservationFlow(Fixture(p,255,173,1),p,flags,rel);f.SelectFirst(6);f.SelectSecond(2,timeline.Next);
   C(timeline.DrawCount==1&&timeline.State==expected,"one shared LCG advance");
   C(f.State()[A(p,16)]==0x26&&f.State()[A(p,17)]==Wait(rel,flags,r),"shared LCG wait");
   f.CompleteMessageWait(f.State());C(timeline.DrawCount==1&&timeline.State==expected,"wait did not redraw");
   expected=Step(expected);C(timeline.Next(3)==(int)((expected>>16)&32767)%3&&timeline.State==expected,"shared owner continues");
  }
  // Zero wait still displays MSG218, never calls the result owner implicitly.
  {
   var ds=Fixture(p,255,99,0);var f=new JohnPortReservationFlow(ds,p,0,110);f.SelectFirst(0);f.SelectSecond(0,delegate(int b){return 0;});
   C(f.Stage==JohnPortReservationStage.Message218&&f.State()[A(p,17)]==0,"zero newly booked still waits218");
   Reject(delegate{f.Complete26CB4(f.State());});f.CompleteMessageWait(f.State());C(f.Stage==JohnPortReservationStage.Finished,"zero wait finishes entry only");
   var revisit=new JohnPortReservationFlow(f.State(),p,0,0);C(revisit.Stage==JohnPortReservationStage.Result26CB4,"only explicit later entry queries");
  }
  // Unknown result owner explicitly supplies its actual effects before clears;
  // returned/input/output buffers are cloned. No invented result implementation.
  foreach(ushort pointer in new ushort[]{0,0x5c18,0xffef,0xffff}){
   var ds=Fixture(pointer,0x26,0,0);var f=new JohnPortReservationFlow(ds,pointer,0,0);Same(ds,f.State());
   Reject(delegate{f.CompleteMessageWait(ds);});var returned=(byte[])ds.Clone();returned[0x300]^=0x55;
   returned[A(pointer,16)]=77;returned[A(pointer,17)]=88;var expected=(byte[])returned.Clone();expected[A(pointer,16)]=255;expected[A(pointer,17)]=255;
   f.Complete26CB4(returned);C(f.Stage==JohnPortReservationStage.Finished,"result owner acknowledged");Same(expected,f.State());
   returned[0x300]^=1;ds[0x301]^=1;var getter=f.State();getter[0x302]^=1;Same(expected,f.State());
   Reject(delegate{f.Complete26CB4(returned);});
  }
  foreach(byte packed in new byte[]{255,0}){
   var ds=Fixture(p,packed,19,0);var f=new JohnPortReservationFlow(ds,p,0,0);var returned=(byte[])ds.Clone();returned[0x300]^=85;
   f.CompleteMessageWait(returned);var expected=(byte[])returned.Clone();returned[0x300]^=1;Same(expected,f.State());
  }
  // Constructor/getter cloning and input validation with no mutation/draw.
  {
   var ds=Fixture(p,255,19,0);var expected=(byte[])ds.Clone();var f=new JohnPortReservationFlow(ds,p,0,110);
   ds[A(p,16)]=77;Same(expected,f.State());var getter=f.State();getter[A(p,17)]=0;Same(expected,f.State());
   Reject(delegate{int id=f.SecondMenuId;});Reject(delegate{int id=f.MessageId;});
   foreach(int bad in new[]{-1,7,254,256})BadRow(delegate{f.SelectFirst(bad);});Same(expected,f.State());
   f.SelectFirst(3);expected[A(p,16)]=3;
   foreach(int bad in new[]{-1,3,254,256})BadRow(delegate{f.SelectSecond(bad,delegate(int b){throw new Exception("bad row drew");});});
   bool caught=false;try{f.SelectSecond(1,null);}catch(ArgumentNullException){caught=true;}C(caught,"null provider before packed write");Same(expected,f.State());
   caught=false;try{new JohnPortReservationFlow(null,p,0,0);}catch(ArgumentException){caught=true;}C(caught,"null DS rejected");
   caught=false;try{new JohnPortReservationFlow(new byte[65535],p,0,0);}catch(ArgumentException){caught=true;}C(caught,"short DS rejected");
  }
  // Bad/provider-fault draws retain source ordering, cannot be replayed and
  // never publish wait/message218 using an invalid random result.
  foreach(int bad in new[]{-1,3,99}){
   var ds=Fixture(p,255,173,0);var f=new JohnPortReservationFlow(ds,p,0,110);f.SelectFirst(2);int calls=0;
   Reject(delegate{f.SelectSecond(2,delegate(int b){calls++;return bad;});});
   C(calls==1&&f.Stage==JohnPortReservationStage.DrawingRandom,"bad draw terminal phase");
   var expected=(byte[])ds.Clone();expected[A(p,16)]=0x22;Same(expected,f.State());
   Reject(delegate{f.SelectSecond(0,delegate(int b){calls++;return 0;});});C(calls==1,"bad draw not replayed");
  }
  {
   var f=new JohnPortReservationFlow(Fixture(p,255,173,0),p,0,110);f.SelectFirst(1);int calls=0;
   bool caught=false;try{f.SelectSecond(1,delegate(int b){calls++;throw new Exception("provider fault");});}catch(Exception e){caught=e.Message=="provider fault";}
   C(caught&&calls==1&&f.Stage==JohnPortReservationStage.DrawingRandom,"provider fault terminal");
   Reject(delegate{f.SelectSecond(1,delegate(int b){calls++;return 0;});});C(calls==1,"provider fault no replay");
  }
  return n;
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnPortReservationFlow.cs').Replace('using System;','')
$random=[IO.File]::ReadAllText('Assets/Scripts/JohnSourceRandom.cs').Replace('using System;','')
$timeline=[IO.File]::ReadAllText('Assets/Scripts/JohnRandomTimeline.cs').Replace('using System;','')
Add-Type -TypeDefinition ($oracle+"`n"+$source+"`n"+$random+"`n"+$timeline)
$count=[PortReservationOracle]::Run()
Write-Output "PASS PortReservationFlow $count assertions/all256relation*256char31*rand3/signedtrunc-LOW8/no-min1/existing219-or-explicit26CB4/threshold40-80/7x3menus/FF-distinct-cancels/packed-write-before-rand3/sharedLCG/zero218-no-query/DS64K-writebounds-wrap-clones/replay-faults; contract fixture ONLY, no rendering/daily/sea/normalPlayer or host-gate certification"
