$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class Facility1QuantityOracle {
 static int n;static void C(bool v){n++;if(!v)throw new Exception("Facility1 quantity #"+n);}
 static int Expected(int money,int unit){
  long dividend=money;long magnitude=Math.Abs(dividend);int remainder=(int)(magnitude-(magnitude/10000)*10000);
  if(money<0)remainder=-remainder;
  int word=(remainder+65536)%65536;if(money>=10000)word=(word+10000)%65536;
  int signed=word>=32768?word-65536:word;int quotient=signed/unit;
  return Math.Min(50,(quotient+65536)%65536);
 }
 public static int Run(){
  foreach(int money in new int[]{int.MinValue,-65536,-20001,-10001,-10000,-9999,-1,0,1,9,9999,10000,10001,19999,20000,29999,30000,600000000,int.MaxValue})
   for(int unit=1;unit<256;unit++)C(JohnFacility1Quantity.Maximum(money,(byte)unit)==Expected(money,unit));
  for(int money=0;money<40000;money++)for(int unit=1;unit<256;unit++)C(JohnFacility1Quantity.Maximum(money,(byte)unit)==Expected(money,unit));
  // All word quantities verify low16 IMUL before DIV, not a wide product.
  for(int q=0;q<65536;q++){
   foreach(int port in new int[]{1,20,1000,65535})C(JohnFacility1Quantity.Scale((ushort)q,(ushort)port)==((q*200L)%65536)/port);
   foreach(int unit in new int[]{1,127,255}){int raw=(q*unit)%65536;C(JohnFacility1Quantity.Cost((ushort)q,(byte)unit)==(raw<32768?raw:raw-65536));}
  }
  for(int scale=0;scale<65536;scale++)foreach(int attribute in new int[]{0,1,99,255})foreach(int old in new int[]{0,30,100,255}){
   int raw=(int)(((long)scale*attribute)%65536),signed=raw<32768?raw:raw-65536;
   int delta=signed/10;int sum=(old+delta+65536)%65536;
   C(JohnFacility1Quantity.EntryFactor((byte)old,(ushort)scale,(byte)attribute)==Math.Min(100,sum));
  }
  C(JohnFacility1Quantity.Maximum(10000,255)==39);C(JohnFacility1Quantity.Maximum(19999,255)==50);C(JohnFacility1Quantity.Maximum(20000,255)==39);
  bool caught=false;try{JohnFacility1Quantity.Maximum(1000,0);}catch(DivideByZeroException){caught=true;}C(caught);
  caught=false;try{JohnFacility1Quantity.Scale(1,0);}catch(DivideByZeroException){caught=true;}C(caught);
  return n;
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnFacility1Quantity.cs').Replace('using System;','')
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[Facility1QuantityOracle]::Run()
Write-Output "PASS Facility1Quantity $count assertions/40000money*255unit/tailwindowNOTcap/signed32remainder-extremes/all65536quantityLOW16/all65536scale-AEE8signedtruncation/zeroDIVrefusal; arithmetic ONLY no DS payment/events/Player"
