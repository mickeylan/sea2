$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class CargoSaleOracle {
 static int n; static void Check(bool v){n++;if(!v)throw new Exception("Sale assertion "+n);}
 static int Word(byte[] s,int a){return s[a]+256*s[a+1];}
 static void Word(byte[] s,int a,int v){s[a]=(byte)(v%256);s[a+1]=(byte)((v/256)%256);}
 static byte[] Fixture(){var s=new byte[65536];s[0x6a9a]=16;for(int i=0;i<10;i++)s[0x6a8e+i]=20;for(int i=0;i<5;i++)s[0x52ea+i]=255;return s;}
 public static int Run(){
  var s=Fixture();int sector=0x78f4,e=0x6a80,d=0x52d4;
  foreach(int market in new int[]{0,1,40,52,100,255})for(int raw=0;raw<65536;raw++){
   s[e+16]=(byte)market;Word(s,sector+22,raw);
   int signed=raw<32768?raw:raw-65536;
   int q=signed*(market+50)/100;int expected=(q%65536+65536)%65536;
   Check(JohnCargoSale.Price(s,11)==expected);
   Word(s,e+24,raw);q=signed*(market+50)/200;expected=(q%65536+65536)%65536;
   Check(JohnCargoSale.Price(s,16)==expected);
  }
  // The third price crosses the /1000 boundary after first group decrease.
  s=Fixture();s[e+16]=100;Word(s,sector+22,670);s[d+22]=11;Word(s,d+12,3);Word(s,0x12ae,1000);
  var before=(byte[])s.Clone();var r=JohnCargoSale.Prepare(s,0,0,1);
  Check(Word(r,0x12ae)==2005&&Word(r,d+12)==2&&r[d+22]==11&&r[e+16]==98);
  for(int i=0;i<10;i++)Check(r[e+14+i]==(i==2?98:20));
  for(int i=0;i<65536;i++){
   Check(s[i]==before[i]);
   if(i!=0x12ae&&i!=0x12af&&i!=d+12&&i!=e+16)Check(r[i]==s[i]);
  }
  // Zero quantity is a proposal for relisting, not source cancel or journal append.
  var zero=JohnCargoSale.Prepare(s,0,0,0);Check(!Object.ReferenceEquals(s,zero));
  for(int i=0;i<65536;i++)Check(s[i]==zero[i]);
  // Both selected group and every other group decrease, with floor at zero.
  s=Fixture();s[e+16]=100;s[e+14]=1;Word(s,sector+22,1000);s[d+22]=11;Word(s,d+12,10);
  r=JohnCargoSale.Prepare(s,0,0,10);
  Check(Word(r,0x12ae)==15000&&r[d+22]==255&&Word(r,d+12)==0&&r[e+16]==87&&r[e+14]==0);
  for(int i=1;i<10;i++)if(i!=2)Check(r[e+14+i]==17);
  // The broad cargo-present test and display filter are deliberately different.
  s=Fixture();s[d+23]=254;Check(JohnCargoSale.HasCargo(s,0)&&JohnCargoSale.VisibleCargoSlots(s,0).Length==0);
  s[d+24]=11;s[d+26]=16;int[] slots=JohnCargoSale.VisibleCargoSlots(s,0);
  Check(slots.Length==2&&slots[0]==2&&slots[1]==4);slots[0]=0;Check(JohnCargoSale.VisibleCargoSlots(s,0)[0]==2);
  Word(s,d+16,32768);Check(JohnCargoSale.QuantityMaximum(s,0,2)==-32768);
  bool caught=false;try{JohnCargoSale.Prepare(s,0,2,0);}catch(ArgumentOutOfRangeException){caught=true;}Check(caught);
  // ADD/ADC money is DWORD wrapping, not the purchase/story money cap.
  s=Fixture();s[d+22]=11;Word(s,d+12,1);Word(s,sector+22,1000);Word(s,0x12ae,65535);Word(s,0x12b0,65535);
  r=JohnCargoSale.Prepare(s,0,0,1);Check(Word(r,0x12ae)==699&&Word(r,0x12b0)==0);
  // Divisor is a wrapping WORD and refuses zero without mutating source.
  Word(s,e,65036);before=(byte[])s.Clone();caught=false;
  try{JohnCargoSale.Prepare(s,0,0,1);}catch(NotSupportedException){caught=true;}Check(caught);
  for(int i=0;i<65536;i++)Check(s[i]==before[i]);
  // LOW16 quotient before min10; q65536 => delta0, not10.
  s=Fixture();s[d+22]=11;Word(s,d+12,2);s[e+16]=50;Word(s,sector+22,32768);Word(s,e,65037);
  r=JohnCargoSale.Prepare(s,0,0,2);
  Check(Word(r,0x12ae)==0&&Word(r,0x12b0)==1); // proceeds65536, denominator1.
  for(int i=0;i<10;i++)Check(r[e+14+i]==(i==2?50:20)); // delta0/spread0, not10/3.
  return n;
 }
}
'@
$purchase=[IO.File]::ReadAllText('Assets/Scripts/JohnPostedPurchase.cs').Replace('using System;','')
$sale=[IO.File]::ReadAllText('Assets/Scripts/JohnCargoSale.cs').Replace('using System;','').Replace('using System.Collections.Generic;','')
Add-Type -TypeDefinition ("using System.Collections.Generic;`n"+$oracle+"`n"+$purchase+"`n"+$sale)
$count=[CargoSaleOracle]::Run()
Write-Output "PASS CargoSale $count assertions/786432signed-pricecases/third-liveprice1005to991/no-stale-spread/doublegroupdecrease/zeroquantityrelistproposal/no-source-log/cargo-slotmapping/idFF-vs-lt46/signedmaximum/DWORDwrap/divisorwrap/65536DSwritebounds+clones; pure sale core NOT normalPlayer sell UI"
