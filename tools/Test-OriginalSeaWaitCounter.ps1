$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalSeaWaitCounter.cs')
$oracle=@'
using System;
using Sea2.Prototype;
public static class WaitOracle {
 static int n;
 static void Check(bool b){n++;if(!b)throw new Exception("Wait assertion "+n);}
 public static int Run(){
  for(int phase=0;phase<256;phase++)foreach(ushort initial in new ushort[]{0,1,2,65535}){
   var t=new OriginalSeaWaitCounter((byte)phase,initial);
   for(int irq=1;irq<=1024;irq++){
    t.Irq();int carries=(phase+53*irq)/256;
    Check(t.Phase==(phase+53*irq)%256);
    Check(t.Remaining==Math.Max(0,initial-carries));
    Check(t.Request(0,999)==t.Remaining);
   }
  }
  for(int al=1;al<256;al++){
   var t=new OriginalSeaWaitCounter(200,99);Check(t.Request((byte)al,1)==1&&t.Phase==0);
   for(int i=1;i<5;i++){t.Irq();Check(t.Remaining==1);}
   t.Irq();Check(t.Remaining==0&&t.Phase==9);
  }
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[WaitOracle]::Run()
Write-Output "PASS SeaWaitCounter $count assertions/256phase*4count*1024IRQ/255setcommands/AL0readneverdecrements/firstcarryIRQ5/saturates0; NO PIT frequency/FPS/realtime proof"
