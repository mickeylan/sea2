$ErrorActionPreference='Stop'
$oracle=@'
using System;
using System.Collections.Generic;
using Sea2.Prototype;
public static class Facility1EventOracle {
 static int n;
 static void C(bool value,string msg){n++;if(!value)throw new Exception(msg+" #"+n);}
 static JohnFacility1EventFlow F(ushort scale,ushort port,byte d5e,byte d62,byte skill){return new JohnFacility1EventFlow(scale,port,d5e,d62,skill,new ushort[]{0,0,0});}
 static void Reject(Action a){bool caught=false;try{a();}catch(InvalidOperationException){caught=true;}C(caught,"wrong phase/replay rejected");}
 public static int Run(){
  // All U16 scores, message boundaries and first-on-tie category selection.
  for(int value=0;value<65536;value++)for(int cat=0;cat<3;cat++){
   var words=new ushort[3];words[cat]=(ushort)value;var f=new JohnFacility1EventFlow(0,0,0,0,0,words);
   C(f.IntroMessage==(value<1000?0x24:value<5000?0x84:0x85),"intro tier");
   C(f.LeadingCategory==(value==0?0:cat),"largest category");words[cat]=0;
   C(f.LeadingCategory==(value==0?0:cat),"no retained caller score array");
  }
  for(int value=0;value<65536;value++){
   var f=new JohnFacility1EventFlow(0,0,0,0,0,new ushort[]{(ushort)value,(ushort)value,(ushort)value});C(f.LeadingCategory==0,"ties first");
  }
  // Exhaust both entry flags; special paths may not request a random/record provider.
  for(int e=0;e<256;e++)for(int flags=0;flags<256;flags++){
   var f=F(0,0,(byte)e,(byte)flags,0);int calls=0;
   Func<int,int> random=delegate(int b){calls++;return 0;};
   f.CompleteIntro(random,delegate(int i){throw new Exception("unexpected record access");});
   if(e!=0){C(f.Stage==JohnFacility1EventStage.Special25C01&&calls==0,"D5E precedence");f.Complete25C01(1,null,null);C(f.Stage==JohnFacility1EventStage.Finished&&f.D62==flags,"special nonzero ends");}
   else if((flags&3)!=0&&(flags&4)==0){C(f.Stage==JohnFacility1EventStage.Special25D56&&calls==0,"D56 predicate");f.Complete25D56((byte)(flags^0x80));C(f.D62==((flags^0x80)|2),"postcallback OR02 preserve bits");}
   else C(f.Stage==JohnFacility1EventStage.Fallback25BA4&&calls==2&&f.D62==flags,"ordinary two draws");
  }
  // Special return0 does not reconsider D62's otherwise-eligible special path.
  {var f=F(0,0,1,3,0);f.CompleteIntro(null,null);var trace=new List<int>();f.Complete25C01(0,delegate(int b){trace.Add(b);return 0;},delegate(int i){return 0;});C(trace.Count==2&&trace[0]==200&&trace[1]==1300&&f.Stage==JohnFacility1EventStage.Fallback25BA4,"special zero ordinary");}
  // Exhaust rand200/char23 comparison; equality must NOT enter the hint loop.
  for(int skill=0;skill<256;skill++)for(int r=0;r<200;r++){
   int calls=0;var f=F(0,0,0,0,(byte)skill);
   f.CompleteIntro(delegate(int b){calls++;return b==200?r:0;},delegate(int i){throw new Exception("rand3 zero must skip record field");});
   C(f.Stage==JohnFacility1EventStage.Fallback25BA4,"6114 zero rand3 advances record, NEVER hint");C(calls==(r<skill?9:2),"strict rand200 gate/seven zero draws then fallback");
  }
  // Every first successful hint position. A type3/7 item STILL gets rand3 first.
  for(int hit=0;hit<7;hit++)foreach(int type in new int[]{0,3,7})foreach(int draw in new int[]{0,1,2}){
   if(type==0||draw==0)continue;
   var trace=new List<string>();var f=F(1,100,0,0,255);int attempt=0;
   f.CompleteIntro(delegate(int b){trace.Add("r"+b);if(b==200)return 0;return attempt++==hit?draw:1;},delegate(int i){trace.Add("t"+i);return (byte)(i==hit?type:1);});
   C(f.Stage==JohnFacility1EventStage.Hint25And28&&f.HintIndex==hit,"first hint index");
   var expected=new List<string>();expected.Add("r200");for(int i=0;i<=hit;i++){expected.Add("r3");expected.Add("t"+i);}
   C(String.Join(",",trace.ToArray())==String.Join(",",expected.ToArray()),"rand before type / no prefilter");
   f.CompleteDownstream();C(f.Stage==JohnFacility1EventStage.Finished,"hint completion");Reject(delegate{f.CompleteDownstream();});
  }
  // Seven failures consume seven individual rand3 before fallback, no eighth item.
  {var bounds=new List<int>();int records=0;var f=F(1,100,0,0,255);f.CompleteIntro(delegate(int b){bounds.Add(b);return b==3?1:0;},delegate(int i){C(i==records++,"ordered record access");return 2;});C(bounds.Count==9&&records==7&&bounds[0]==200&&bounds[8]==1288,"seven attempts then fallback");for(int i=1;i<8;i++)C(bounds[i]==3,"seven rand3");}
  // All65536 S word-wrapped bounds; compare actual shared LCG against independent u32 arithmetic.
  for(int scale=0;scale<65536;scale++){
   long raw=1300L-12L*scale;int bound=(int)((raw%65536+65536)%65536);
   var random=new JohnSourceRandom(0x12345678u);uint expected=unchecked(0x12345678u*1103515245u+12345u);
   if(bound!=0)expected=unchecked(expected*1103515245u+12345u);
   int result=bound==0?0:(int)((expected>>16)&32767)%bound;
   var f=F((ushort)scale,100,0,0,0);var seen=new List<int>();
   f.CompleteIntro(delegate(int b){seen.Add(b);return random.Next(b);},delegate(int i){throw new Exception("skill0 never reads hints");});
   C(f.FallbackBound==bound&&seen.Count==2&&seen[0]==200&&seen[1]==bound,"word fallback bound");
   C(random.State==expected,"LCG draw count including bound0");
   C(f.Stage==(result>100?JohnFacility1EventStage.Nearby25A99:JohnFacility1EventStage.Fallback25BA4),"strict port comparison");
  }
  // Explicit equal and greater boundary.
  foreach(int r in new int[]{99,100,101}){var f=F(0,100,0,0,0);f.CompleteIntro(delegate(int b){return b==200?0:r;},delegate(int i){return 0;});C(f.Stage==(r>100?JohnFacility1EventStage.Nearby25A99:JohnFacility1EventStage.Fallback25BA4),"port equality fallback");f.CompleteDownstream();}
  // A provider fault after a draw cannot replay the intro and consume a second timeline.
  {var f=F(0,0,0,0,255);int draws=0;bool caught=false;try{f.CompleteIntro(delegate(int b){draws++;if(draws==2)throw new Exception("provider fault");return 0;},delegate(int i){return 0;});}catch(Exception){caught=true;}
   C(caught&&draws==2&&f.Stage==JohnFacility1EventStage.Routing,"partial draw fault retained");Reject(delegate{f.CompleteIntro(delegate(int b){draws++;return 0;},delegate(int i){return 0;});});C(draws==2,"no duplicate random consumption");}
  return n;
 }
}
'@
$paths=@('Assets/Scripts/JohnSourceRandom.cs','Assets/Scripts/JohnFacility1EventFlow.cs')
$source=($paths | ForEach-Object {[IO.File]::ReadAllText($_).Replace('using System;','')}) -join "`n"
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[Facility1EventOracle]::Run()
Write-Output "PASS Facility1EventFlow $count assertions/all65536score+Sbound/all256flags+skill/strict-r200+port/firsttie/sevenorderedrand3/type3-7notprefiltered/n0LCGnoadvance/specialreturn+postcallbackOR02/providerfaultNOreplay; control-flow ONLY not 37EE/quantity/payment/downstreamwrites/originalUI/normalPlayer"
