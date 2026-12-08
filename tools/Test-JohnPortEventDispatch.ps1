$ErrorActionPreference='Stop'
# Pure mapped contract fixture. No original files, cache, saves, UI or event implementation.
$oracle=@'
using System;
using System.Collections.Generic;
using Sea2.Prototype;
public static class PortEventDispatchOracle {
 static int n;
 static void Check(bool ok,string message){n++;if(!ok)throw new Exception("25D99 assertion "+n+": "+message);}
 sealed class Fixture : IJohnPortEventState, IJohnPortEventCalls {
  public int Gate, C01Result, D62Reads, Writes, Hint=-1;
  public byte Flags, Chance;
  public ushort Scale, External;
  public byte[] Types=new byte[7];
  public int? D56Flags;
  public bool OrdinaryAllowed=true,FallbackAllowed=true;
  public List<string> Trace=new List<string>();
  public List<int> Bounds=new List<int>(),Values=new List<int>();
  int cursor;
  public int D5E {get{return Gate;}}
  public byte D62 {get{D62Reads++;return Flags;}set{Writes++;Flags=value;Trace.Add("D62="+value);}}
  public byte Char23 {get{if(!OrdinaryAllowed)throw new Exception("Unexpected ordinary branch");return Chance;}}
  public ushort S {get{if(!FallbackAllowed)throw new Exception("Unexpected fallback");return Scale;}}
  public ushort ExtWord0 {get{if(!FallbackAllowed)throw new Exception("Unexpected external word read");return External;}}
  public byte RecordByte3(int index){if(index<0||index>=7)throw new Exception("Record outside seven");Trace.Add("record"+index);return Types[index];}
  public int Call25C01(){Trace.Add("C01");return C01Result;}
  public void Call25D56(){Trace.Add("D56");if(D56Flags.HasValue)Flags=(byte)D56Flags.Value;}
  public void ShowRecordHint(int index){Trace.Add("hint"+index);Hint=index;}
  public void Call25A99(){Trace.Add("A99");}
  public void Call25BA4(){Trace.Add("BA4");}
  public void Add(int bound,int value){Bounds.Add(bound);Values.Add(value);}
  public int Next(int bound){
   Trace.Add("rand"+bound);
   if(cursor>=Bounds.Count)throw new Exception("Extra random call "+bound);
   Check(bound==Bounds[cursor],"random bound/order at "+cursor);
   return Values[cursor++];
  }
  public JohnPortEventRoute Run(){var route=JohnPortEventDispatch.Run(this,Next,this);Check(cursor==Bounds.Count,"all expected random calls consumed");return route;}
  public void Expect(string trace){Check(string.Join(",",Trace.ToArray())==trace,"trace expected "+trace+", actual "+string.Join(",",Trace.ToArray()));}
 }
 static void Throws(Action action){bool caught=false;try{action();}catch(InvalidOperationException){caught=true;}Check(caught,"invalid random rejected");}
 static uint Step(uint state){return (uint)(((ulong)state*1103515245UL+12345UL)&0xffffffffUL);}
 static int Draw(ref uint state,int bound){if(bound==0)return 0;state=Step(state);return (int)((state>>16)&32767)%bound;}
 public static int Run(){
  // Exhaust every flag byte: C01 zero bypasses the D62 branch entirely.
  for(int flags=0;flags<256;flags++){
   foreach(int result in new int[]{-1,1,65535}){
    var f=new Fixture{Gate=1,Flags=(byte)flags,C01Result=result,OrdinaryAllowed=false,FallbackAllowed=false};
    Check(f.Run()==JohnPortEventRoute.Returned25C01,"C01 any nonzero returns");
    f.Expect("C01");Check(f.Flags==flags&&f.Writes==0&&f.D62Reads==0,"C01 no local flag access/write");
   }
   var g=new Fixture{Gate=65535,Flags=(byte)flags,C01Result=0};g.Add(200,0);g.Add(1300,0);
   Check(g.Run()==JohnPortEventRoute.Delegated25BA4,"C01 zero ordinary fallback");g.Expect("C01,rand200,rand1300,BA4");
   Check(g.Flags==flags&&g.Writes==0&&g.D62Reads==0,"C01 zero never tests D62");
   g=new Fixture{Flags=(byte)flags};bool special=(flags%4!=0)&&(flags/4%2==0);
   if(special){g.OrdinaryAllowed=false;g.FallbackAllowed=false;}else{g.Add(200,0);g.Add(1300,0);}
   var route=g.Run();
   Check(route==(special?JohnPortEventRoute.Returned25D56:JohnPortEventRoute.Delegated25BA4),"all flags special predicate");
   Check(g.Flags==(special?(flags|2):flags)&&g.Writes==(special?1:0),"only OR02 on special path");
   g.Expect(special?"D56,D62="+(flags|2):"rand200,rand1300,BA4");
  }
  // OR observes the current flags AFTER the explicit call, not stale entry flags.
  for(int after=0;after<256;after++){
   var f=new Fixture{Flags=1,D56Flags=after,OrdinaryAllowed=false,FallbackAllowed=false};
   Check(f.Run()==JohnPortEventRoute.Returned25D56&&f.Flags==(after|2),"post-D56 OR preserves downstream changes");
   f.Expect("D56,D62="+(after|2));
  }
  // Exhaust char23 byte vs every rand200 result, including equality and >199.
  for(int chance=0;chance<256;chance++)for(int r=0;r<200;r++){
   var f=new Fixture{Chance=(byte)chance};f.Types[0]=3;f.Add(200,r);
   bool attempt=r<chance;
   if(attempt){f.FallbackAllowed=false;f.Add(3,2);}else f.Add(1300,0);
   Check(f.Run()==(attempt?JohnPortEventRoute.RecordHint:JohnPortEventRoute.Delegated25BA4),"strict rand200 threshold");
   f.Expect(attempt?"rand200,rand3,record0,hint0":"rand200,rand1300,BA4");
   Check(f.Writes==0,"ordinary path no local state write");
  }
  // Every first-hit position, byte3 value and rand3 result. Nonhits continue in order.
  for(int slot=0;slot<7;slot++)for(int type=0;type<256;type++)for(int r=0;r<3;r++){
   var f=new Fixture{Chance=255};for(int j=0;j<7;j++)f.Types[j]=1;f.Types[slot]=(byte)type;
   bool hit=r==0||type==3||type==7;f.Add(200,199);
   var trace=new List<string>();trace.Add("rand200");
   int visits=hit?slot+1:7;
   for(int j=0;j<visits;j++){
    int value=j==slot?r:1;f.Add(3,value);trace.Add("rand3");
    if(value!=0)trace.Add("record"+j);
   }
   if(hit){f.FallbackAllowed=false;trace.Add("hint"+slot);}else{f.Add(1300,0);trace.Add("rand1300");trace.Add("BA4");}
   Check(f.Run()==(hit?JohnPortEventRoute.RecordHint:JohnPortEventRoute.Delegated25BA4),"record OR condition");
   Check(f.Hint==(hit?slot:-1)&&f.Writes==0,"first hit or seven failures, no event writes");
   f.Expect(string.Join(",",trace.ToArray()));
  }
  // All WORD factors, including negative intermediates and four zero bounds.
  int zeros=0;
  for(int scale=0;scale<65536;scale++){
   int bound=(int)(((1300L-12L*scale)%65536+65536)%65536);
   if(bound==0)zeros++;
   var f=new Fixture{Scale=(ushort)scale};f.Add(200,0);f.Add(bound,0);
   Check(f.Run()==JohnPortEventRoute.Delegated25BA4,"WORD bound unsigned fallback");
   f.Expect("rand200,rand"+bound+",BA4");Check(f.Writes==0,"fallback no local writes");
  }
  Check(zeros==4,"all four zero-bound factors included");
  // External unsigned WORD domain: strict greater, equality routes BA4.
  for(int ext=0;ext<65536;ext++)foreach(int value in new int[]{0,1,1299}){
   var f=new Fixture{External=(ushort)ext};f.Add(200,0);f.Add(1300,value);
   bool greater=value>ext;
   Check(f.Run()==(greater?JohnPortEventRoute.Delegated25A99:JohnPortEventRoute.Delegated25BA4),"strict unsigned external comparison");
   f.Expect("rand200,rand1300,"+(greater?"A99":"BA4"));
  }
  // Existing shared LCG integration: count INTERFACE calls separately from advances.
  foreach(uint seed in new uint[]{0,1,12345,0xffffffff})foreach(ushort scale in new ushort[]{0,108,109,11031,27415,43799,60183,65535}){
   var timeline=JohnRandomTimeline.AtExplicitEntry(seed);var f=new Fixture{Scale=scale,External=500};
   int bound=(int)(((1300L-12L*scale)%65536+65536)%65536),calls=0;
   uint expected=seed;Draw(ref expected,200);int value=Draw(ref expected,bound);
   var route=JohnPortEventDispatch.Run(f,delegate(int b){calls++;f.Trace.Add("rand"+b);return timeline.Next(b);},f);
   Check(route==(value>500?JohnPortEventRoute.Delegated25A99:JohnPortEventRoute.Delegated25BA4),"LCG route");
   Check(calls==2&&timeline.DrawCount==(bound==0?1:2)&&timeline.State==expected,"zero still calls interface, does not advance");
   f.Expect("rand200,rand"+bound+","+(value>500?"A99":"BA4"));
   int next=Draw(ref expected,3);Check(timeline.Next(3)==next&&timeline.State==expected,"same shared owner continues after dispatch");
  }
  // Actual LCG through ordered records: expected state independently advanced.
  foreach(uint seed in new uint[]{0,1,12345,0xffffffff}){
   var timeline=JohnRandomTimeline.AtExplicitEntry(seed);var f=new Fixture{Chance=255,External=500};
   for(int j=0;j<7;j++)f.Types[j]=1;
   uint expected=seed;Draw(ref expected,200);int hit=-1,advances=1,value=0;
   for(int j=0;j<7;j++){value=Draw(ref expected,3);advances++;if(value==0){hit=j;break;}}
   var wanted=JohnPortEventRoute.RecordHint;
   if(hit<0){value=Draw(ref expected,1300);advances++;wanted=value>500?JohnPortEventRoute.Delegated25A99:JohnPortEventRoute.Delegated25BA4;}
   Check(JohnPortEventDispatch.Run(f,timeline.Next,f)==wanted&&f.Hint==hit,"shared LCG ordered record route");
   Check(timeline.State==expected&&timeline.DrawCount==advances,"shared LCG exact advances");
  }
  // Port argument validation before work, and malformed random values never route.
  var p=new Fixture();int rejected=0;
  try{JohnPortEventDispatch.Run(null,p.Next,p);}catch(ArgumentNullException){rejected++;}
  try{JohnPortEventDispatch.Run(p,null,p);}catch(ArgumentNullException){rejected++;}
  try{JohnPortEventDispatch.Run(p,p.Next,null);}catch(ArgumentNullException){rejected++;}
  Check(rejected==3&&p.Trace.Count==0&&p.Writes==0,"null ports rejected before calls");
  foreach(int bad in new int[]{-1,200}){
   var f=new Fixture();f.Add(200,bad);Throws(delegate{f.Run();});f.Expect("rand200");
  }
  foreach(int bad in new int[]{-1,3}){
   var f=new Fixture{Chance=255};f.Add(200,0);f.Add(3,bad);Throws(delegate{f.Run();});f.Expect("rand200,rand3");
  }
  foreach(int bad in new int[]{-1,1300}){
   var f=new Fixture();f.Add(200,0);f.Add(1300,bad);Throws(delegate{f.Run();});f.Expect("rand200,rand1300");
  }
  p=new Fixture{Scale=11031};p.Add(200,0);p.Add(0,1);Throws(delegate{p.Run();});p.Expect("rand200,rand0");
  return n;
 }
}
'@
$dispatch=[IO.File]::ReadAllText('Assets/Scripts/JohnPortEventDispatch.cs').Replace('using System;','')
$random=[IO.File]::ReadAllText('Assets/Scripts/JohnSourceRandom.cs').Replace('using System;','')
$timeline=[IO.File]::ReadAllText('Assets/Scripts/JohnRandomTimeline.cs').Replace('using System;','')
Add-Type -TypeDefinition ($oracle+"`n"+$dispatch+"`n"+$random+"`n"+$timeline)
$count=[PortEventDispatchOracle]::Run()
Write-Output "PASS PortEventDispatch $count assertions/all256flags/C01nonzero+zero-bypass/D56-before-OR02/char256*rand200/7orderedrecords*256types*rand3/all65536WORDbounds+externalwords/sharedLCG-zero-interface-noadvance; mapped25D99 ONLY, downstream delegated, no payment/37EE/UI/host-gate certification"
