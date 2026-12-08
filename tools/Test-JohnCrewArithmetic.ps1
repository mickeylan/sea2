$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnCrewArithmetic.cs').Replace('using System;','')
$oracle=@'
using System;
using Sea2.Prototype;
public static class CrewArithmeticOracle {
 static int n;static void Check(bool b){n++;if(!b)throw new Exception("Crew arithmetic assertion "+n);}
 public static int Run(){
  for(int scale=0;scale<65536;scale++){
   int unit=scale/20+5;Check(JohnCrewArithmetic.UnitCost((ushort)scale)==unit);
   foreach(int e in new int[]{0,1,29,30,85,255})foreach(int rank in new int[]{0,1,19,255}){
    long a=(long)e*scale/500,b=(rank+1)*e;
    int supply=(int)Math.Min(a%65536,b%65536);
    Check(JohnCrewArithmetic.Supply((byte)e,(ushort)scale,(byte)rank)==supply);
    uint money=0xffffffff;
    Check(JohnCrewArithmetic.Maximum((byte)e,(ushort)scale,(byte)rank,money,1000)==Math.Min(1000,Math.Min(supply,(int)((money/(uint)unit)%65536))));
   }
   foreach(int qty in new int[]{0,1,10,100,32767,65535}){
    int raw=(int)(((long)unit*qty)%65536);int expected=raw<32768?raw:raw-65536;
    Check(JohnCrewArithmetic.CostWord((ushort)scale,(ushort)qty)==expected);
   }
  }
  for(int state=0;state<256;state++)for(int old=0;old<=100;old++)for(int next=0;next<=100;next++){
   int wanted=state;if(next>old)wanted=(state*old+60*(next-old))/next;
   Check(JohnCrewArithmetic.StateAfterHiring((byte)state,(ushort)old,(ushort)next)==wanted);
  }
  for(int word=0;word<65536;word++){
   Check(JohnCrewArithmetic.StateAfterHiring(80,(ushort)word,(ushort)word)==80);
   // -32768 is the signed minimum: never a signed increase from any old word.
   Check(JohnCrewArithmetic.StateAfterHiring(80,(ushort)word,32768)==80);
  }
  Check(JohnCrewArithmetic.StateAfterHiring(80,90,100)==78);
  Check(JohnCrewArithmetic.StateAfterHiring(200,0,100)==60);
  Check(JohnCrewArithmetic.Refund(1000,10,30,1000)==1550);
  Check(JohnCrewArithmetic.Refund(1000,10,3,1000)==1165);
  Check(JohnCrewArithmetic.Refund(1000,0,30,1000)==1000);
  Check(JohnCrewArithmetic.Refund(599999999,10,30,1000)==600000000);
  bool caught=false;try{JohnCrewArithmetic.StateAfterHiring(80,32768,32769);}catch(NotSupportedException){caught=true;}Check(caught);
  caught=false;try{JohnCrewArithmetic.Refund(1000,10,10,65535);}catch(NotSupportedException){caught=true;}Check(caught);
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[CrewArithmeticOracle]::Run()
Write-Output "PASS CrewArithmetic $count assertions/all65536scale/24factor-rankcombinations/LOW16affordable+cost/2611456weightedstates/mininitialrefund+600Mcap/signedabnormalrefusal; arithmetic ONLY not facility1 hire/distribution/DS publication/Player"
