$ErrorActionPreference='Stop'
$prefix=([IO.File]::ReadAllText('tools/Test-JohnFacility1Row3Visit.ps1') -split '\$source\+=@',2)[0]
Invoke-Expression $prefix
foreach($n in @('JohnNativePortResources','JohnNativePortTrainingVisit')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class NativeTrainingOracle {
 static long checks; static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static byte[] Font(byte c){return new byte[8];}
 public static void Run(){string root="Assets/StreamingAssets/OriginalCity/";Func<string,byte[]> load=s=>File.ReadAllBytes(root+s);
 var resources=new Sea2.Prototype.JohnNativePortResources(load("john-native-port.bytes"));resources.LoadPrefix(load("john-native-port-prefix.bytes"));
 var generated=new Sea2.Prototype.JohnGeneratedPortraits(load("john-generated-portraits.bytes"));
 foreach(int animation in new[]{0,1})foreach(int route in new[]{0,1,2,3,4})foreach(int personality in new[]{0,1,2,3}){
 byte[] ds=new byte[65536],canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%8);byte[] before=(byte[])canvas.Clone();
 ds[0xca4]=(byte)animation;ds[0xcae]=0;ds[0x12b5]=0;for(int i=0;i<30;i++)ds[0x2e1b+i]=255;
 int actor=69,p=0x12b6+50*actor;ds[p+43]=29;ds[p+47]=(byte)personality;ds[p+46]=6;ds[p+44]=0;ds[p+45]=255;ds[0x2e1b]=69;ds[0x2e39]=3;
 if(route==3)ds[p+43]=30;byte[] input=(byte[])ds.Clone();var bounds=new List<int>();
 Func<int,int> random=b=>{bounds.Add(b);return route==4&&b!=100?b-1:0;};
 Func<int,byte[]> portrait=a=>new byte[5120];var clock=new Sea2.Prototype.JohnDriverIrqClock();
 Func<Sea2.Prototype.JohnCrewHireDialogue> lower=()=>new Sea2.Prototype.JohnCrewHireDialogue(load,Font,resources.Glyph);
 var popup=new Sea2.Prototype.JohnPriceChoice(load("john-price-choice.bytes"));
 var visit=new Sea2.Prototype.JohnNativePortTrainingVisit(ds,load("john-dialogue-ui.bytes"),resources,Font,portrait,random,clock,lower,popup,new[]{69},generated);
 C(bounds.Count==0,"preflight no RNG");for(int i=0;i<65536;i++)C(ds[i]==input[i],"input clone");
 visit.Begin(ds,canvas);long now=0;int choices=0;bool commit=false;int steps=0;
 while(!visit.Finished&&steps++<1000){var stage=visit.Stage;
 if(stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Wait){C(visit.Message==0x31e,"first31E");C(!visit.Poll(canvas,65,now),"reject letter wait");visit.Poll(canvas,13,now);}
 else if(stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Choice){C(visit.Message==(choices==0?0x320:0x321),"self then price messages");C(visit.State()[0x2e39]==3&&visit.State()[p+43]==29,"no early mutation");bool no=route==1&&choices==0||route==2&&choices==1;if(no)visit.Poll(canvas,29,now);byte[] selected=(byte[])canvas.Clone();int sel=no?1:0;visit.Poll(canvas,13,now);if(animation==1)for(int y=popup.LogicalY+62;y<popup.LogicalY+82;y++)for(int x=popup.X+16+64*sel;x<popup.X+64+64*sel;x++)C(canvas[y*640+x]==(byte)(selected[y*640+x]^7),"choice unhighlight before strip");choices++;}
 else {int draws=bounds.Count;now+=20000;visit.Poll(canvas,0,now);C(bounds.Count==draws,"restores no RNG");}
 if(visit.State()[0x2e39]==4)commit=true;
 }
 C(visit.Finished&&steps<1000,"bounded completion");bool eventTaken=route<3||route==4&&personality==3; // bound1 always yields0
 bool success=route==0||route==4&&personality==3;
 C(choices==(eventTaken?(route==1?1:2):0),"source two confirmations");C(commit==success,"commit only double yes");C(visit.RestoreWaits==(animation==1&&eventTaken?(route==1?24:38):0),"source popup4/lower10 totals firstNo24-secondNo-orYes38");
 byte[] actual=visit.State();for(int i=0;i<65536;i++){byte expected=input[i];if(eventTaken){if(success){if(i==0x2e39)expected=4;if(i==p+43)expected=30;}else{if(i==0x2e1b)expected=255;if(i==0x2e39)expected=0;if(i==p+46)expected=0;if(i==p+44)expected=255;if(i==p+45)expected=0;}}C(actual[i]==expected,"full DS source projection at "+i);}
 for(int i=0;i<canvas.Length;i++)C(canvas[i]==before[i],"complete lower and choice restore");
 C(bounds.Count==(route==3?0:1+(eventTaken?(route==1?2:route==2?3:2):0)),"exact draw count");if(route!=3)C(bounds[0]==4-personality,"4 minus low2 bits");
 C(clock.Busy==false,"IRQ owner released");
 }
 // Source8993 inner loop must continue after success; duplicates in the outer
 // roster must recheck loyalty. Refusal87FB removes first match, not event slot.
 foreach(int variant in new[]{0,1,2,3,4,5}){
 byte[] ds=new byte[65536],canvas=new byte[307200];for(int i=0;i<30;i++)ds[0x2e1b+i]=255;int peer=variant==4?120:variant==5?254:85;int p=0x12b6+50*69,q=0x12b6+50*peer;
 ds[p+43]=29;ds[p+46]=6;ds[0x2e1b]=69;ds[0x2e39]=3;
 if(variant==0){ds[0x2e1b+1]=69;ds[0x2e39+1]=4;}
 if(variant==1){ds[0x2e39]=19;ds[0x2e1b+1]=69;ds[0x2e39+1]=3;}
 if(variant==2||variant>=4){ds[0x2e1b+1]=(byte)peer;ds[q+46]=3;ds[q]=(byte)'A';ds[q+26]=255;ds[q+27]=255;ds[q+49]=255;}
 byte[] input=(byte[])ds.Clone();int draws=0;var peerBounds=new List<int>();Func<int,int> rng=b=>{draws++;peerBounds.Add(b);return 0;};var clock=new Sea2.Prototype.JohnDriverIrqClock();
 Func<byte,byte[]> font=variant==3?(Func<byte,byte[]>)(b=>b==52?null:new byte[8]):Font;
 Func<Sea2.Prototype.JohnCrewHireDialogue> lower=()=>new Sea2.Prototype.JohnCrewHireDialogue(load,font,resources.Glyph);
 Sea2.Prototype.JohnNativePortTrainingVisit visit=null;bool refused=false;
 try{visit=new Sea2.Prototype.JohnNativePortTrainingVisit(ds,load("john-dialogue-ui.bytes"),resources,font,a=>new byte[5120],rng,clock,lower,new Sea2.Prototype.JohnPriceChoice(load("john-price-choice.bytes")),new[]{69,69},generated);}catch(NotSupportedException){refused=true;}
 if(variant==3){C(refused&&draws==0&&!clock.Busy,"missing digit4 atomically refused BEFORE RNG");for(int i=0;i<65536;i++)C(ds[i]==input[i],"fault original DS immutable");continue;}
 C(!refused,"duplicate/peer admission");visit.Begin(ds,canvas);int choices=0,steps=0,peerPages=0;long now=0;
 while(!visit.Finished&&steps++<1000){if(visit.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Wait)visit.Poll(canvas,13,now);
 else if(visit.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Choice){if(visit.Message==0x31f)peerPages++;visit.Poll(canvas,variant==1?27:13,now);choices++;}
 else {now+=20000;visit.Poll(canvas,0,now);}}
 C(visit.Finished&&steps<1000,"duplicate loops bounded");byte[] expected=(byte[])input.Clone();
 if(variant==1){expected[0x2e1b]=255;expected[0x2e1b+1]=255;expected[0x2e39]=0;expected[0x2e39+1]=0;expected[p+46]=0;expected[p+44]=255;expected[p+45]=0;C(choices==2,"duplicate roster rechecks low loyalty after first refusal");}
 else {expected[p+43]=30;expected[0x2e39]=4;if(variant==0)expected[0x2e39+1]=5;C(choices==(variant==0?4:2),"inner duplicates continue but outer duplicate skips loyalty30");}
 C(peerPages==(variant==2||variant>=4?1:0),"909B other peer MSG31F");if(variant>=4){int[] wanted={4,0x3fff,7,100,100};C(peerBounds.Count==wanted.Length,"distinct high peer draw count");for(int i=0;i<wanted.Length;i++)C(peerBounds[i]==wanted[i],"distinct high peer exact draw order");}byte[] actual=visit.State();for(int i=0;i<65536;i++)C(actual[i]==expected[i],"duplicate/peer independent fullDS");
 }
 // 7F06 compares unsigned AL with120, not only the FF sentinel. Synthetic
 // boundaries poison stored face/style to prove >=120 never reads them.
 foreach(int a in new[]{119,120,254})foreach(bool accept in new[]{false,true}){
 byte[] ds=new byte[65536],canvas=new byte[307200];for(int i=0;i<30;i++)ds[0x2e1b+i]=255;
 int p=0x12b6+50*a;ds[p+43]=29;ds[p+46]=3;ds[p+44]=0;ds[p+45]=255;ds[p+26]=255;ds[p+27]=255;ds[p+49]=255;ds[p]=(byte)'A';ds[0x2e1b]=(byte)a;ds[0x2e39]=3;
 byte[] initial=(byte[])ds.Clone();var bounds=new List<int>();int faces=0,styles=0,portraitCalls=0;
 Func<int,int> rng=b=>{bounds.Add(b);if(b==0x3fff)return ++faces;if(b==7)return ++styles;return 0;};
 Func<int,byte[]> fixedFace=who=>{C(who==119,"high actors must bypass stored-face resolver");portraitCalls++;return new byte[5120];};
 var clock=new Sea2.Prototype.JohnDriverIrqClock();Func<Sea2.Prototype.JohnCrewHireDialogue> lower=()=>new Sea2.Prototype.JohnCrewHireDialogue(load,Font,resources.Glyph);
 var visit=new Sea2.Prototype.JohnNativePortTrainingVisit(ds,load("john-dialogue-ui.bytes"),resources,Font,fixedFace,rng,clock,lower,new Sea2.Prototype.JohnPriceChoice(load("john-price-choice.bytes")),new[]{a},generated);
 C(bounds.Count==0,"high-domain preflight no RNG");visit.Begin(ds,canvas);int steps=0,openings=0,choices=0;long now=0;
 while(!visit.Finished&&steps++<100){
 if(visit.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Wait||visit.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Choice){
 openings++;byte[] face=a<120?new byte[5120]:generated.Portrait((ushort)(0xc000|openings),openings);
 for(int y=0;y<80;y++)for(int x=0;x<64;x++)C(canvas[(248+y)*640+176+x]==face[64*y+x],"fresh fallback per lower opening");
 if(visit.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Wait)visit.Poll(canvas,13,now);else{C(visit.Message==(choices==0?0x320:0x321),"high-domain self message");visit.Poll(canvas,accept?13:27,now);choices++;}}
 else{now+=20000;visit.Poll(canvas,0,now);}}
 C(visit.Finished&&steps<100&&!clock.Busy,"high-domain bounded completion");C(openings==(accept?3:2),"one new portrait each actual opening");
 var expectedBounds=new List<int>();expectedBounds.Add(4);for(int i=0;i<openings;i++){if(a>=120){expectedBounds.Add(0x3fff);expectedBounds.Add(7);}if(i>0)expectedBounds.Add(100);}
 C(bounds.Count==expectedBounds.Count,"high-domain exact draw count");for(int i=0;i<bounds.Count;i++)C(bounds[i]==expectedBounds[i],"high-domain ordered 3FFF/7/selector draws");C(a<120?portraitCalls>0:portraitCalls==0,"stored face threshold119/120");
 byte[] expected=(byte[])initial.Clone();if(accept){expected[p+43]=30;expected[0x2e39]=4;}else{expected[0x2e1b]=255;expected[0x2e39]=0;expected[p+46]=0;expected[p+44]=255;expected[p+45]=0;}
 byte[] actual=visit.State();for(int i=0;i<65536;i++){C(actual[i]==expected[i],"high-domain fullDS source projection");C(ds[i]==initial[i],"high-domain input clone");}for(int i=0;i<canvas.Length;i++)C(canvas[i]==0,"high-domain fullcanvas restored");
 }
 // Explicit generated portraits may not bypass actor/ownership/size guards.
 foreach(int fault in new[]{0,1,2,3,4}){byte[] c=new byte[307200],ds=new byte[65536];var d=new Sea2.Prototype.JohnCrewHireDialogue(load,Font,resources.Glyph);bool rejected=false;
 try{d.Open(c,ds,fault==1,new byte[0],fault==0?-1:fault==4?256:120,fault==3?null:new byte[fault==2?5119:5120]);}catch(ArgumentException){rejected=true;}catch(NotSupportedException){rejected=true;}
 C(rejected,"explicit portrait authorization failure "+fault);for(int i=0;i<c.Length;i++)C(c[i]==0,"authorization refusal atomic canvas");}
 Console.WriteLine("PASS automatic8993 training40 synthetic routes+6duplicate-peer-fault+6actor119-120-254-boundaries+5portrait-authorization-refusals/low2-random-bound/twoYes-No/source87FB-dismissal/delayed-skill-loyalty/full65536DS/fullcanvas/choice-unhighlight/24-or38-restores/fresh3FFF-7-per-high-actor-opening/sharedIRQ-noRNG-restores/"+checks+" assertions; NOT natural eligibility or actual Player");
 }
}
'@
Add-Type -TypeDefinition $source
[NativeTrainingOracle]::Run()
