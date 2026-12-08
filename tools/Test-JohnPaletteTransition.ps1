$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnPaletteTransition','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnPortPaletteState')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class PaletteTransitionOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static long At(long irq){return (irq*4096000000L+1193181)/1193182;}
 public static void Run(){int routes=0;long checkedBytes=0;
 for(int depth=0;depth<16;depth++)for(int invert=0;invert<2;invert++){
  byte[] s=new byte[65536],target=new byte[48];for(int i=0;i<s.Length;i++)s[i]=(byte)((i*7+3)&255);s[0x3ea]=0;s[0xc2d6]=(byte)invert;for(int i=0;i<48;i++){s[0xbcd6+i]=(byte)depth;target[i]=0;}byte[] original=(byte[])s.Clone();var clock=new JohnDriverIrqClock();var t=new JohnPaletteTransition(s,target,clock);long irq=99;int changes=0;
  bool painted=t.Poll(At(irq));Check(painted==(depth!=0),"firstsourcepass");if(painted)changes++;
  for(int pass=0;pass<depth;pass++){
   byte[] before=t.State();Check(!t.Poll(At(irq+4))&&!t.Finished,"fourIRQs cannotskipwait");byte[] unchanged=t.State();for(int i=0;i<65536;i++)Check(before[i]==unchanged[i],"waitingimmutableDS");
   irq+=5;painted=t.Poll(At(irq));if(painted)changes++;
  }
  Check(t.Finished&&changes==depth&&t.ChangedPasses==depth&&t.WaitsCompleted==depth&&!clock.Busy,"lastchangingpass MUSTcompletewait");
  byte[] after=t.State();for(int i=0;i<65536;i++){byte want=i>=0xbcd6&&i<0xbd06?(byte)0:original[i];Check(after[i]==want&&s[i]==original[i],"transitionexactDS/inputclone "+i);checkedBytes++;}
  Check(!t.Poll(At(irq+100)),"finishedduplicatepoll");routes++;
 }
 byte[] blocked=new byte[65536];blocked[0x3ea]=1;blocked[0xbcd6]=9;var c=new JohnDriverIrqClock();var skipped=new JohnPaletteTransition(blocked,new byte[48],c);Check(skipped.Finished&&!skipped.Poll(0)&&skipped.State()[0xbcd6]==9&&!c.Busy,"99CE entrygate skip nohardwarewait");
 // A delayed host render never applies old elapsed IRQs to a new F101 request.
 byte[] delayed=new byte[65536];delayed[0xbcd6]=2;var shared=new JohnDriverIrqClock();var pending=new JohnPaletteTransition(delayed,new byte[48],shared);Check(pending.Poll(0),"delayedfirst");Check(pending.Poll(1000000)&&!pending.Finished,"catchup consumesonepass notimmediateconvergence");Check(!pending.Poll(1000000)&&!pending.Finished,"sameinstantnoextraIRQ");Check(!pending.Poll(1018000)&&pending.Finished,"lastwaitcompletion");
 Console.WriteLine("PASS 99CE9918F1 "+routes+" transitions/"+checkedBytes+" fullDSbytes/eachchangedpass5subsequentIRQs/lastwaitrequired/entrygate/latepoll-noinstantconvergence/ownerrelease/inputclones; nominalPITcompatibilityepoch NOT originalOS timing");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.PaletteTransitionOracle]::Run()
