$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnPortActivityEntry','JohnPaletteTransition','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnPortPaletteState')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class ActivityEntryOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static long At(long irq){return (irq*4096000000L+1193181)/1193182;}
 static int Toward(byte[] s,byte[] target,bool single){int depth=0;for(int i=0;i<48;i++){int value=s[0xbcd6+i],delta=target[i]-value;depth=Math.Max(depth,Math.Abs(delta));s[0xbcd6+i]=(byte)(single?value+Math.Sign(delta):target[i]);}return single?(depth==0?0:1):depth;}
 static byte[] Target(byte[] bank,int tick){int[] indices={0,1,2,2,3,0};byte[] t=new byte[48];Array.Copy(bank,16+48*indices[tick/12],t,0,48);return t;}
 public static void Run(byte[] bank){var p=new JohnPortPaletteState(bank);long bytes=0;int routes=0;
 foreach(int flag in new[]{0,1,2,3,255})foreach(int tick in new[]{0,11,12,23,24,47,48,59,60,71})for(int inv=0;inv<2;inv++)for(int weather=0;weather<2;weather++)for(int interrupted=0;interrupted<2;interrupted++){
  byte[] s=new byte[65536];for(int i=0;i<s.Length;i++)s[i]=(byte)(i*19+tick);s[0xcae]=0;s[0x535]=(byte)tick;s[0xa4aa]=(byte)flag;s[0xc2d6]=(byte)inv;s[0xcb3]=(byte)(0xa0|weather);s[0x3ea]=(byte)interrupted;
  byte[] oldTarget=new byte[48];for(int i=0;i<48;i++){s[0x8c36+i]=oldTarget[i]=(byte)((i+3)%16);s[0xbcd6+i]=(byte)((i*3+tick)%16);}
  byte[] before=(byte[])s.Clone(),want=(byte[])s.Clone();int single=0,converge=0;
  if(flag==1){single=Toward(want,oldTarget,true);want[0xa4aa]=(byte)single;}
  else if(flag==2){want[0xa4aa]=0;if(interrupted==0)converge+=Toward(want,oldTarget,false);}
  else if(flag==0&&weather==0)want[0xa4aa]=(byte)(inv==0&&(tick==12||tick==24||tick==48||tick==60)?1:0);
  byte[] goal=inv==0?Target(bank,tick):oldTarget;Array.Copy(goal,0,want,0x8c36,48);if(interrupted==0)converge+=Toward(want,goal,false);
  var clock=new JohnDriverIrqClock();var e=new JohnPortActivityEntry(s,p,clock);long irq=99;e.Poll(At(irq));
  if(flag==1&&single!=0){byte[] first=e.State();Check(!e.Finished&&clock.Busy&&e.SinglePassWaits==0,"99C5 must wait before B34E/target-selection");for(int i=0;i<48;i++)Check(first[0x8c36+i]==oldTarget[i],"prior target retained during single5998");e.Poll(At(irq+4));byte[] held=e.State();for(int i=0;i<65536;i++)Check(first[i]==held[i],"no fifth IRQ yet/immutable");}
  int polls=0;while(!e.Finished&&polls++<40){irq+=5;e.Poll(At(irq));}
  Check(e.Finished&&!clock.Busy&&e.SinglePassWaits==single&&e.ConvergenceWaits==converge,"source single/convergence counts "+flag+"/"+tick+"/"+inv+"/"+interrupted);
  byte[] after=e.State();for(int i=0;i<65536;i++){Check(after[i]==want[i]&&s[i]==before[i],"B332 entry fullDS "+i);bytes++;}e.Poll(At(irq+100));Check(e.Finished&&!clock.Busy,"no replay after completion");routes++;
 }
 foreach(int flag in new[]{1,2})for(int inv=0;inv<2;inv++){
  byte[] s=new byte[65536];s[0xa4aa]=(byte)flag;s[0x535]=24;s[0xc2d6]=(byte)inv;for(int i=0;i<48;i++)s[0x8c36+i]=1;var clock=new JohnDriverIrqClock();var e=new JohnPortActivityEntry(s,p,clock);e.Poll(At(99));byte[] first=e.State();Check(clock.Busy&&!e.Finished&&first[0xa4aa]==(flag==2?0:1),"prefix flag publication before wait");Check(e.LastHardwareWords.Length==16,"prefix changed pass emits16 hardware words");for(int i=0;i<16;i++)Check(e.LastHardwareWords[i]==(inv==0?0x111:0xeee),"prefix hardware inversion");for(int i=0;i<48;i++)Check(first[0x8c36+i]==1&&first[0xbcd6+i]==1,"flag2 converges OLD target before city selector");e.Poll(At(103));Check(clock.Busy&&e.SinglePassWaits==0&&e.ConvergenceWaits==0,"four IRQs cannot finish prefix wait");e.Poll(At(104));Check((flag==1?e.SinglePassWaits:e.ConvergenceWaits)==1,"exact fifth IRQ finishes prefix wait");byte[] selected=e.State(),goal=inv==0?Target(bank,24):new byte[48];if(inv!=0)for(int i=0;i<48;i++)goal[i]=1;for(int i=0;i<48;i++)Check(selected[0x8c36+i]==goal[i],"city target only after fifth IRQ");int polls=0;long irq=104;while(!e.Finished&&polls++<40){irq+=5;e.Poll(At(irq));}Check(e.Finished&&!clock.Busy,"prefix lifecycle releases F1");
 }
 Console.WriteLine("PASS prefix99C5-and-flag2 fourfixtures/old-target-before-city-selector/exact-fifth-IRQ/16hardware-words-both-inversions");
 for(int inv=0;inv<2;inv++){
  byte[] s=new byte[65536];s[0xa4aa]=1;s[0x535]=24;s[0xc2d6]=(byte)inv;byte[] target=Target(bank,24);Array.Copy(target,0,s,0x8c36,48);Array.Copy(target,0,s,0xbcd6,48);byte[] original=(byte[])s.Clone();var clock=new JohnDriverIrqClock();var equal=new JohnPortActivityEntry(s,p,clock);equal.Poll(0);Check(equal.Finished&&!clock.Busy&&equal.SinglePassWaits==0&&equal.ConvergenceWaits==0,"equal99C5 returns0 without IRQ");byte[] after=equal.State();for(int i=0;i<65536;i++)Check(after[i]==(i==0xa4aa?0:original[i])&&s[i]==original[i],"equal99C5 onlyA4AA1-to0/fullDS");
 }
 Console.WriteLine("PASS equal99C5 two-inversion fixtures/131072DSbytes/A4AA1-to0/no-single-or-convergence-wait/input-clone");
 Check(routes==400&&bytes==26214400,"coverage");Console.WriteLine("PASS B332-entry 400source-branch fixtures/26214400fullDSbytes/A4AA0-1-2-other/9914boundaries/CB3gate/inversion/99C5-single-fifthIRQ-before-target/99E8-convergence/03EA-entrygate/clones/no-replay; NOT commonfacility return or sleep");
 }
}}
'@
Add-Type -TypeDefinition $source -Language CSharp
[Sea2.Prototype.ActivityEntryOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-palettes.bytes'))
