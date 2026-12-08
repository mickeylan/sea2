$ErrorActionPreference='Stop'
$source="using System;`n"
foreach($name in @('JohnDriverIrqClock','OriginalSeaWaitCounter')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class DriverClockOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static long Boundary(long irq){return (irq*4096000000L+1193181)/1193182;}
 public static void Run(){int cases=0;
 foreach(int offset in new[]{0,1,100,10000,1000000})foreach(int sub in new[]{0,1,100,1000,3000}){
  long start=Boundary(offset)+sub;var clock=new JohnDriverIrqClock();object owner=new object();clock.Synchronize(start);long begin=clock.Irqs;
  Check(begin==start*1193182/4096000000L,"nominalclockfloor");clock.BeginWait(owner,1,start);Check(clock.Irqs==begin&&clock.Remaining==1,"nochargepreviousIRQs");
  long fourth=Boundary(begin+4),fifth=Boundary(begin+5);Check(!clock.CompleteWait(owner,fourth)&&clock.Busy,"fourthIRQ notcompleted");Check(!clock.CompleteWait(owner,fifth-1),"fractionalintervalpreserved");Check(clock.CompleteWait(owner,fifth)&&!clock.Busy,"fifthsubsequentIRQdone");
  object next=new object();clock.BeginWait(next,1,fifth);bool collision=false;try{clock.BeginWait(new object(),1,fifth);}catch(InvalidOperationException){collision=true;}Check(collision,"oneglobalF1owner");bool wrong=false;try{clock.CompleteWait(owner,fifth);}catch(InvalidOperationException){wrong=true;}Check(wrong,"oldownercannotreadrelease");Check(clock.CompleteWait(next,Boundary(begin+10)),"no scoreinstance reset needed");
  bool backward=false;try{clock.Synchronize(start);}catch(ArgumentOutOfRangeException){backward=true;}Check(backward,"monotonic");cases++;
 }
 for(int count=0;count<=8;count++)for(int chunk=1;chunk<11;chunk++){
  var clock=new JohnDriverIrqClock();var expected=new OriginalSeaWaitCounter(0,0);object owner=new object();clock.BeginWait(owner,(ushort)count,0);expected.Request(1,(ushort)count);long k=0;
  while(expected.Remaining!=0&&k<100){for(int j=0;j<chunk;j++){k++;expected.Irq();}clock.Synchronize(Boundary(k));Check(clock.Remaining==expected.Remaining,"chunkedsourcecounter");}
  Check(clock.CompleteWait(owner,Boundary(k)),"sourcecountcomplete");cases++;
 }
 var idle=new JohnDriverIrqClock();idle.Synchronize(1000000000L);Check(!idle.Busy&&idle.Remaining==0&&idle.Irqs==1000000000L*1193182/4096000000L,"idleBGMindependentclock");
 Console.WriteLine("PASS DriverIRQ "+cases+" request/chunk routes/exactnominalPITboundaries/fractionalphase/noelapsedIRQreplay/fifthsubsequentIRQ/globalexclusiveF1/staleownerrefusal/monotonic/idleclock; compatibilityepoch NOT DOSphase or audio playback clock");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.DriverClockOracle]::Run()
