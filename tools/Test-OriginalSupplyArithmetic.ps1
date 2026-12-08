$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalSupplyArithmetic.cs')
$oracle=@'
using System;
using Sea2.Prototype;
public static class SupplyOracle {
 static int n;
 static void Check(bool b){n++;if(!b)throw new Exception("Supply assertion "+n);}
 public static int Run(){
  for(int mode=0;mode<256;mode++){
   int cx=(mode<<8)&0x1800;cx=cx<1?65535:0;cx=(cx&0xff00)|((cx&255)&0x9c);cx=(cx+200)&65535;
   Check(OriginalSupplyArithmetic.Divisor((byte)mode)==cx);
  }
  foreach(int mode in new int[]{0,8})for(int r=0;r<256;r++)for(int c=0;c<65536;c+=127){
   int low=(int)((long)r*c%65536),q=low/(mode==0?100:200)+1;
   Check(OriginalSupplyArithmetic.Demand((byte)r,(ushort)c,(byte)mode)==q);
   foreach(ushort stock in new ushort[]{0,1,10,65535})Check(OriginalSupplyArithmetic.RemainingResource(stock,(byte)r,(ushort)c,(byte)mode)==stock-Math.Min(stock,q));
  }
  for(int old=0;old<256;old++)for(int person=0;person<256;person++)foreach(int ration in new int[]{0,1,99,100,101,255}){
   int a=100-person/5-ration;
   int q=(a<0?-1:1)*(Math.Abs(a)/(a>0?5:10));
   Check(OriginalSupplyArithmetic.SourceState((byte)old,(byte)person,(byte)ration)==Math.Min(100,Math.Max(0,old-q)));
  }
  for(int state=0;state<20;state++)for(int crew=0;crew<65536;crew++){
   int low=(20-state)*crew%65536;int signed=low>=32768?low-65536:low;
   int q=(signed<0?-1:1)*(Math.Abs(signed)/100);int loss=(q+1+65536)%65536;
   Check(OriginalSupplyArithmetic.CrewAfterLowState((ushort)crew,(byte)state)==crew-Math.Min(crew,loss));
  }
  for(int s=0;s<256;s++)Check(OriginalSupplyArithmetic.NoSourceState((byte)s)==Math.Max(0,s-16));
  Check(OriginalSupplyArithmetic.CrewAfterLowState(100,20)==100);
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source.Replace('using System;',''))
$count=[SupplyOracle]::Run()
Write-Output "PASS SupplyArithmetic $count assertions/256rawdivisors/LOW16demand+zeroCrew1/sourceStateSignedTruncation/1310720lowStateCrewCases/noSourceMinus16; helpers ONLY no fleetpass/daily195B6/events integration"
