$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;using Sea2.Prototype;'
foreach($n in @('JohnInventoryGiftVisit','JohnInventoryGiftResources','JohnInventoryGiftTableScreen','JohnInventoryGiftDetailScreen','JohnFacility1Gift','JohnFacility1Resources','JohnServiceRecipient','JohnServicePresentationResources','JohnServiceRecordScreen','JohnPriceChoice','JohnPostedQuoteCursor','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWindowRestore','JohnWaitIndicator')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class InventoryGiftOracle {
 static int checks;static long now;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static void Poll(JohnInventoryGiftVisit v,byte[] c){for(int n=0;v.Busy;n++){C(n<200&&!v.Key(c,13),"restore excludes input");now+=20000;v.Poll(c,now);}}
 public static void Run(){int routes=0;
 foreach(bool animated in new[]{false,true})foreach(bool cancel in new[]{false,true}){
  byte[] ds=new byte[65536],template=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(template,0,ds,0xca4,template.Length);
  ds[0xaeee]=0xf1;ds[0xaeef]=0x2b;ds[0x2c00]=100;ds[0x2c03]=0x3f;ds[0xca4]=(byte)(animated?1:0);
  for(int i=0;i<20;i++)ds[0x2e57+i]=255;ds[0x2e57]=52;ds[0x2e58]=52;
  byte[] before=(byte[])ds.Clone(),canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);
  var facility=new JohnFacility1Resources(File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes"));var resource=new JohnInventoryGiftResources(Load("john-inventory-gift52.bytes"));var recipient=new JohnServiceRecipient(Load("john-facility-entrances.bytes"));int draws=0;now=0;
  Func<int,byte[]> glyph=delegate(int code){try{return facility.Glyph(code);}catch(NotSupportedException){try{return resource.Glyph(code);}catch(NotSupportedException){return recipient.Glyph(code);}}};
  var v=new JohnInventoryGiftVisit(ds,canvas,Load,facility,glyph,delegate(byte c){return new byte[8];},new JohnDriverIrqClock(),delegate(int max){C(max==100,"only TABLE/choice poll100");draws++;return 0;});
  C(draws==0&&v.Stage==JohnInventoryGiftVisit.Phase.Table,"preflight draws no RNG");C(v.State()[0x538]==52&&v.State()[0x53a]==52,"ordered duplicates scratch");
  C(v.Key(canvas,cancel?27:13),"TABLE close");C(v.Busy,"TABLE restore owner");Poll(v,canvas);C(v.RestoreOwner.Waits==(animated?13:0),"TABLE13 incl last");
  if(cancel){C(v.Stage==JohnInventoryGiftVisit.Phase.Finished&&v.State()[0x2e57]==52,"cancel no consume/no extra panel");}
  else{
   C(v.Stage==JohnInventoryGiftVisit.Phase.Choice,"95B0 directly choice no ACK");
   //442D removes selected highlight BEFORE796D. Check every popup pixel at restore start.
   byte[] visible=(byte[])canvas.Clone();var choice=v.ChoiceOwner;int x=choice.X,y=choice.LogicalY;
   C(v.Key(canvas,27),"No");if(animated)for(int i=0;i<canvas.Length;i++){bool selected=i/640>=y+62&&i/640<y+82&&i%640>=x+16&&i%640<x+64;C(canvas[i]==(selected?(byte)(visible[i]^7):visible[i]),"unhighlight before first animatedwait");}
   Poll(v,canvas);C(v.RestoreOwner.Waits==(animated?4:0)&&v.Stage==JohnInventoryGiftVisit.Phase.Table&&v.State()[0x2e57]==52,"No4wait rechoose unchanged");
   C(v.Key(canvas,13),"reselect");Poll(v,canvas);C(v.Key(canvas,13),"Yes");Poll(v,canvas);
   C(v.Stage==JohnInventoryGiftVisit.Phase.Wait&&v.MessageId==0x141&&v.State()[0x2e57]==52,"141append144 before consumption");
   C(v.Key(canvas,13)&&v.MessageId==0x145&&v.State()[0x2e57]==52,"firstextraACK not economic commit");
   C(v.Key(canvas,13)&&v.State()[0x2e57]==255&&v.State()[0x2e58]==52,"final145ACK consumes FIRSTmatching only");Poll(v,canvas);
   C(v.Stage==JohnInventoryGiftVisit.Phase.Finished&&v.RestoreOwner.Waits==(animated?10:0)&&v.State()[0x2c00]==100,"one callback panel10 capped relation");
  }
  byte[] after=v.State();for(int i=0;i<65536;i++){bool allowed=i>=0x538&&i<=0x53b||!cancel&&(i==0x2e57||i==0x2c00);C(allowed||after[i]==before[i],"fullDS bounds");C(ds[i]==before[i],"caller immutable");}routes++;
 }
 Console.WriteLine("PASS positive inventory52 "+routes+" animated/immediate cancel/No-Yes routes/TABLE13-choice4-panel10/source442D-unhighlight307200/141append144-extraACK-145-finalcommit-firstduplicate/fullDS65536 "+checks+" assertions; NOT actual Player or other items");
 }
}
'@
Add-Type -TypeDefinition $source
[InventoryGiftOracle]::Run()
