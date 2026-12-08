$ErrorActionPreference='Stop'
$oracle=@'
using System;
using System.Collections.Generic;
using Sea2.Prototype;
public static class SaleFlowOracle {
 static int n;static void C(bool b,string m){n++;if(!b)throw new Exception(m);}
 static void Same(byte[] a,byte[] b){C(a.Length==b.Length,"size");for(int i=0;i<a.Length;i++)C(a[i]==b[i],"byte"+i);}
 static void W(byte[] s,int a,int v){s[a]=(byte)v;s[a+1]=(byte)(v>>8);}
 static int Fleet=0x2ea1;
 static byte[] Fixture(){var s=new byte[65536];for(int ship=0;ship<10;ship++)for(int j=0;j<5;j++)s[0x52d4+30*ship+22+j]=255;s[Fleet+8]=16;W(s,0x12ae,100);W(s,0x6a80,1000);s[0x6a9a]=45;for(int i=0;i<10;i++)s[0x6a8e+i]=50;W(s,0x78f4+22,100);return s;}
 static JohnPostedPurchaseSnapshot Snap(byte[] s){var log=new byte[768];for(int i=0;i<log.Length;i++)log[i]=(byte)(i*13+7);return new JohnPostedPurchaseSnapshot(s,log);}
 static void Cargo(byte[] s,int ship,int slot,int good,int qty){int d=0x52d4+30*ship;s[d+22+slot]=(byte)good;W(s,d+12+2*slot,qty);}
 public static int Run(){
  // Every raw eligibility byte: bit80 must not exclude a source-valid ship.
  for(int flag=0;flag<256;flag++){
   var s=Fixture();s[Fleet+8]=(byte)flag;Cargo(s,0,3,11,7);var f=new JohnSaleFlow(Snap(s));bool valid=(flag&48)==16;
   C(f.Stage==(valid?JohnSaleStage.ShipTable82:JohnSaleStage.Closed),"eligibility");
   if(valid){C(f.Rows.Length==1&&f.Rows[0]==0,"shiprow");f.ChooseShip(0);C(f.Rows.Length==1&&f.Rows[0]==3,"cargo SLOT not good");f.ChooseCargo(0);C(f.CargoSlot==3&&f.QuantityMaximum==7&&f.QuantityValue==0,"initial/max");}
  }
  // All1024 valid ship masks, cargo subset different from ship list ordering.
  for(int mask=0;mask<1024;mask++){
   var s=Fixture();var expected=new List<int>();
   for(int i=0;i<10;i++){s[Fleet+9*i+8]=(byte)((mask&(1<<i))!=0?16:32);if(i%3!=0){Cargo(s,i,4,11,2);if((mask&(1<<i))!=0)expected.Add(i);}}
   var f=new JohnSaleFlow(Snap(s));if(mask==0){C(f.Stage==JohnSaleStage.Closed,"no ships no message");continue;}
   C(f.Rows.Length==expected.Count,"cargo ships only");for(int i=0;i<expected.Count;i++)C(f.Rows[i]==expected[i]&&f.Snapshot.State()[0x538+2*i]==expected[i],"stable map");
   if(expected.Count==0){C(f.Stage==JohnSaleStage.EmptyMessage15,"empty wait");C(!f.EmptyWaitKey(32),"spaceignored");f.EmptyWaitKey(27);f.CompleteCleanup();C(f.Stage==JohnSaleStage.Closed,"empty once");}
  }
  {var s=Fixture();Cargo(s,0,4,11,5);var f=new JohnSaleFlow(Snap(s));f.ChooseShip(0);f.ChooseCargo(0);byte[] before=f.Snapshot.State(),log=f.Snapshot.TradeLogState();var reference=f.Snapshot;
   C(!f.QuantityKey(27)&&!f.QuantityKey(32),"quantity no cancel");f.QuantityKey(57);f.QuantityKey(13);C(f.Stage==JohnSaleStage.Quantity&&f.QuantityValue==0,"range restart");
   f.QuantityKey(50);bool fault=false;try{f.QuantityKey(13,delegate{throw new Exception("fault");});}catch(Exception){fault=true;}
   C(fault&&Object.ReferenceEquals(reference,f.Snapshot),"atomic no publish on fault");Same(before,f.Snapshot.State());Same(log,f.Snapshot.TradeLogState());C(!f.QuantityKey(51),"confirmed only Enter retries");f.QuantityKey(13);
   C(f.Stage==JohnSaleStage.CargoList,"partial sale relists same ship");byte[] expected=JohnCargoSale.Prepare(before,0,4,2);W(expected,0x538,4);Same(expected,f.Snapshot.State());Same(log,f.Snapshot.TradeLogState());
   C(f.Snapshot.State()[0x12ae]==44&&f.Snapshot.State()[0x12af]==1,"money100+200=300");
   f.ChooseCargo(0);f.QuantityKey(63);f.QuantityKey(13);C(f.Stage==JohnSaleStage.EmptyMessage15,"exhaustion15");C(f.EmptyWaitKey(48),"source0 wait");f.CompleteCleanup();C(f.Stage==JohnSaleStage.Closed,"lastcargo singlewait");Same(log,f.Snapshot.TradeLogState());
  }
  {var s=Fixture();Cargo(s,0,2,11,5);var f=new JohnSaleFlow(Snap(s));f.ChooseShip(0);f.ChooseCargo(0);byte[] before=f.Snapshot.State();f.QuantityKey(13);C(f.Stage==JohnSaleStage.CargoList,"zero relists");Same(before,f.Snapshot.State());f.ChooseCargo(255);C(f.Stage==JohnSaleStage.ShipTable82,"cargo cancel rebuildships");f.ChooseShip(65535);C(f.Stage==JohnSaleStage.Closed,"ship cancel exits");}
  {var s=Fixture();Cargo(s,0,0,200,1);var f=new JohnSaleFlow(Snap(s));f.ChooseShip(0);C(f.Stage==JohnSaleStage.CargoList&&f.Rows.Length==0,"nonFF cargo differs visiblelt46");f.ChooseCargo(255);C(f.Stage==JohnSaleStage.ShipTable82,"invalidgoods not fabricate15");}
  return n;
 }
}
'@
$paths=@('JohnPostedPurchase','JohnTradeLog','JohnPostedPurchaseSnapshot','JohnCargoSale','JohnQuantityInput','JohnSaleFlow')
$source=($paths|ForEach-Object {[IO.File]::ReadAllText("Assets/Scripts/$_.cs").Replace('using System;','').Replace('using System.Collections.Generic;','')})-join "`n"
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$n=[SaleFlowOracle]::Run()
Write-Output "PASS SaleFlow $n assertions/all256shipflags/all1024fleetmasks/mappedcargoSLOT/direct592Azero+range+retry/immutableDS+unchanged768log/faultbeforepublish/exhaustionMSG15once/no-nonFF-vs-lt46conflation; NOT renderer or normalPlayer"
