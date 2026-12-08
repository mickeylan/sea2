$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Text;using System.Globalization;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($n in @('JohnFacility1Resources','JohnSourceRandom','JohnDrinkVisit','JohnDrinkEventVisit','JohnDrinkPages','JohnDrinkCoordinates','JohnDrinkDialogue','JohnGeneratedPortraits','JohnDrinkResources','JohnDrinkRumorRoute','JohnDrinkDynamicPat','JohnDrinkGoodsNames','JohnPostedQuoteCursor','JohnFacility1EventFlow','JohnDriverIrqClock','JohnWaitIndicator','JohnWindowRestore','OriginalSeaWaitCounter','JohnQuantityScreen','JohnQuantityInput','JohnPostedQuoteScreen','JohnPostedQuote','JohnFacility1Quantity')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class DrinkVisitCheck {
 static long checks;static void C(bool b,string why){checks++;if(!b)throw new Exception(why);}static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}static byte[] Font(byte k){byte[] b=new byte[8];for(int i=0;i<8;i++)b[i]=(byte)(k+i*11);return b;}
 static byte[] State(int anim){byte[] s=new byte[65536],t=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(t,0,s,0xca4,t.Length);s[0xcae]=0;s[0xc2ce]=0xb6;s[0xc2cf]=0x12;s[0xc2dc]=0x80;s[0xc2dd]=0x6a;s[0xca4]=(byte)anim;s[0xd5e]=0;s[0xd62]=0;s[0x12ae]=0xe8;s[0x12af]=3;s[0x12b0]=s[0x12b1]=0;return s;}
 static void Same(byte[] a,byte[] b,string why){for(int i=0;i<a.Length;i++)C(a[i]==b[i],why+"/"+i);}
 public static void Run(){int routes=0;for(int anim=0;anim<2;anim++)for(int qty=0;qty<2;qty++)for(int special=0;special<3;special++){
 byte[] ds=State(anim);if(special!=0){ds[0xd5e]=1;ds[0xd74]=5;ds[0xd75]=0;ds[0xd8a]=ds[0xd8b]=0;ds[0x12b6+45]=(byte)(special==1?0:255);ds[0x12b6+44]=0;}byte[] before=(byte[])ds.Clone(),c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)(i&15);var clock=new Sea2.Prototype.JohnDriverIrqClock();int calls=0;Func<int,int> random=delegate(int bound){calls++;return bound==5?4:bound==2?1:0;};var v=new Sea2.Prototype.JohnDrinkVisit(ds,c,Load,Font,clock,random,new Sea2.Prototype.JohnFacility1Resources(File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes")).Glyph);C(v.Stage==Sea2.Prototype.JohnDrinkVisit.Phase.Quantity&&v.Value==0,"initial numeric0 noACK");C(calls==0,"no preflight RNG");Same(v.State(),before,"beforequantity fullDS");C(!v.Key(c,32),"numeric space ignored");if(qty==1)C(v.Key(c,49),"quantity1");v.Key(c,13);C(v.Stage==Sea2.Prototype.JohnDrinkVisit.Phase.Restore,"numericrestore beforecharge");Same(v.State(),before,"pending numeric fullDS");long now=0;while(v.Stage==Sea2.Prototype.JohnDrinkVisit.Phase.Restore){C(!v.Key(c,13),"busy input");now+=20000;v.Poll(c,now);C(now<2000000,"numeric bounded");}
 C(v.NumericRestore.Waits==(anim==1?10:0),"numeric exact10 waits");C(v.Purchased==qty,"positive only");
 if(qty==0){C(v.Stage==Sea2.Prototype.JohnDrinkVisit.Phase.Finished&&calls==0,"zero noeventRNG");Same(v.State(),before,"zero fullDS");}
 else{C(v.Stage==Sea2.Prototype.JohnDrinkVisit.Phase.Event&&calls==2,"positive7E15aftercharge");int price=Load("john-drink-resources.bytes").Length; // retrieve authenticunit from sourceData, not hardcoded
 var r=new Sea2.Prototype.JohnDrinkResources(Load("john-drink-resources.bytes"));price=r.SourceData(0x7be)[0];ushort scale=Sea2.Prototype.JohnFacility1Quantity.Scale(1,(ushort)(ds[0x6a80]|ds[0x6a81]<<8));byte[] expected=(byte[])before.Clone();int cash=1000-price;expected[0x12ae]=(byte)cash;expected[0x12af]=(byte)(cash>>8);expected[0xaee8]=Sea2.Prototype.JohnFacility1Quantity.EntryFactor(before[0xaee8],scale,ds[0x12b6+34]);Same(v.State(),expected,"charged exactfields");
 while(v.Stage!=Sea2.Prototype.JohnDrinkVisit.Phase.Finished){if(v.EventOwner.Stage==Sea2.Prototype.JohnDrinkEventVisit.Phase.Wait)v.Key(c,13);else{now+=20000;v.Poll(c,now);}C(now<5000000,"event bound");}C(v.EventOwner.RestoreOwner.Waits==(anim==1?10:0),"panel exact10");Same(v.State(),expected,"no duplicatepayment");if(special!=0)C(calls==2,"special5E71 adds no RNG through purchase-owner lifecycle");}
 Same(ds,before,"caller immutable");routes++;
 }
 // Additional synthetic component fixtures: every positive quantity2..maximum,
 // using the source LCG with an explicit synthetic seed0, never scripted draws.
 // The template does not cover BD88. This is NOT a recovered city RNG timeline.
 int quantityRoutes=0;
 var resources=new Sea2.Prototype.JohnDrinkResources(Load("john-drink-resources.bytes"));
 int authenticPrice=resources.SourceData(0x7be)[0];C(authenticPrice>0,"authentic nonzero unit price");
 var facility=new Sea2.Prototype.JohnFacility1Resources(File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes"));
 for(int anim=0;anim<2;anim++)for(int qty=2;qty<=Math.Min(50,1000/authenticPrice);qty++){
  byte[] ds=State(anim),before=(byte[])ds.Clone(),c=new byte[307200];
  const uint seed=0;uint oracle=seed;
  var random=new Sea2.Prototype.JohnSourceRandom(seed);var bounds=new List<int>();
  Func<int,int> draw=delegate(int bound){
   bounds.Add(bound);if(bound!=0)oracle=(uint)(((ulong)oracle*1103515245UL+12345UL)&0xffffffffUL);
   int expectedDraw=bound==0?0:(int)((oracle/65536)%32768)%bound;
   int actual=random.Next(bound);C(actual==expectedDraw&&random.State==oracle,"independent shared LCG result/state");return actual;
  };
  var clock=new Sea2.Prototype.JohnDriverIrqClock();
  var v=new Sea2.Prototype.JohnDrinkVisit(ds,c,Load,Font,clock,draw,facility.Glyph);
  C(v.Maximum==Math.Min(50,1000/authenticPrice),"independent actual numeric maximum");
  C(bounds.Count==0&&random.State==seed,"preflight no random consumption");
  foreach(char digit in qty.ToString(CultureInfo.InvariantCulture))C(v.Key(c,(int)digit),"quantity keyboard digit");
  C(v.Value==qty&&v.Key(c,13),"positive quantity confirmation");
  Same(v.State(),before,"larger quantity before restore no payment");
  long now=0;int numericPolls=0;
  while(v.Stage==Sea2.Prototype.JohnDrinkVisit.Phase.Restore){
   C(++numericPolls<128,"larger quantity numeric restore bounded");
   C(!v.Key(c,13)&&bounds.Count==0&&random.State==seed,"restore input exclusive and RNG unchanged");
   Same(v.State(),before,"no early factor/payment during restore");now+=20000;v.Poll(c,now);
  }
  C(v.Purchased==qty&&v.NumericRestore.Waits==(anim==1?10:0),"larger quantity purchased after numeric restore");
  C(bounds.Count==2&&bounds[0]==0x3fff&&bounds[1]==7,"generated portrait exact ordered draws");
  byte[] expected=(byte[])before.Clone();uint cash=(uint)(1000-qty*authenticPrice);
  for(int b=0;b<4;b++)expected[0x12ae+b]=(byte)(cash>>(8*b));
  int portScale=ds[0x6a80]|ds[0x6a81]<<8;
  int scale=((qty*200)&65535)/portScale,product=(scale*ds[0x12b6+34])&65535;
  int signedProduct=product>=32768?product-65536:product;
  int delta=(signedProduct<0?-1:1)*(Math.Abs(signedProduct)/10);
  expected[0xaee8]=(byte)Math.Min(100,(before[0xaee8]+delta+65536)%65536);
  Same(v.State(),expected,"independent larger quantity cost/factor fullDS");
  int steps=0;
  while(v.Stage!=Sea2.Prototype.JohnDrinkVisit.Phase.Finished){
   C(++steps<128,"larger quantity event bounded");
   if(v.EventOwner.Stage==Sea2.Prototype.JohnDrinkEventVisit.Phase.Wait)C(v.Key(c,13),"larger quantity page ACK");
   else {int count=bounds.Count;now+=20000;v.Poll(c,now);C(bounds.Count==count,"final restore no RNG");}
  }
  C(v.EventOwner.RestoreOwner.Waits==(anim==1?10:0),"larger quantity final panel exact waits");
  Same(v.State(),expected,"larger quantity no double charge/fullDS");
  int frozen=bounds.Count;C(!v.Key(c,13)&&!v.Poll(c,now),"finished cannot replay payment/event");
  C(bounds.Count==frozen,"finished no additional RNG");Same(v.State(),expected,"finished state stable");
  Same(ds,before,"larger quantity caller DS immutable");quantityRoutes++;
 }
 C(quantityRoutes>0,"larger quantity coverage must not silently skip");
 Console.WriteLine("PASS drink6186 additional "+quantityRoutes+" synthetic quantities2..maximum/bothanimations/keyboard entry/synthetic-seed0 source LCG checked per draw/independent fullDS cost-factor/no early or duplicate payment/no finished replay; not natural-career eligibility or Player certification");
 // Faults before purchase UI/payment/RNG: missingfutureglyph via unsupporteddefaultname.
 byte[] fault=State(1);fault[0x12b6]=0xd8;fault[0x12b7]=0xfd;byte[] canvas=new byte[307200],snapshot=(byte[])canvas.Clone();int draws=0;bool refused=false;try{new Sea2.Prototype.JohnDrinkVisit(fault,canvas,Load,Font,new Sea2.Prototype.JohnDriverIrqClock(),delegate(int b){draws++;return 0;});}catch(NotSupportedException){refused=true;}C(refused&&draws==0,"futurefont refused beforeUIandRNG");Same(canvas,snapshot,"fault atomiccanvas");
 Console.WriteLine("PASS drink6186 "+routes+" synthetic quantity0/1 animated-immediate routes/"+checks+" assertions/original13+numeric0/noACK/numeric10waits-before-factor-payment/positive6009/fullDSbounds/zero-noRNG/no-doublepayment/atomicfutureglyph; not normalPlayer certification");
 }
}
'@
Add-Type -TypeDefinition $source
[DrinkVisitCheck]::Run()
