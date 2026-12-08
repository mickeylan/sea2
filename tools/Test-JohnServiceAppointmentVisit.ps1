$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Text;using System.Globalization;using System.Security.Cryptography;using Sea2.Prototype;'
foreach($n in @('JohnServiceAppointmentResultVisit','JohnAppointmentResultResources','JohnDrinkCoordinates','JohnServiceAppointmentVisit','JohnFacility1Appointment','JohnFacility1Resources','JohnDrinkResources','JohnServiceRecordScreen','JohnServicePresentationResources','JohnServiceRecipient','JohnFacility1MenuScreen','JohnWindowRestore','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWaitIndicator','JohnPostedQuoteCursor')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class ServiceAppointmentOracle
{
 static int count;static void C(bool b,string why){count++;if(!b)throw new Exception(why);}
 static byte[] Font(byte x){byte[] g=new byte[8];for(int i=0;i<8;i++)g[i]=(byte)(x+i);return g;}
 public static void Run(){
 byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");
 var text=new JohnFacility1Resources(File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes"));
 var drink=new JohnDrinkResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-drink-resources.bytes"));
 var recipient=new JohnServiceRecipient(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-facility-entrances.bytes"));
 var supplemental=new JohnServicePresentationResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-service-message138.bytes"),File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-service-header.bytes"));
 Func<int,byte[]> glyph=delegate(int code){try{return text.Glyph(code);}catch(NotSupportedException){try{return drink.Glyph(code);}catch(NotSupportedException){return recipient.Glyph(code);}}};
 int routes=0;
 foreach(bool animated in new[]{false,true})foreach(int category in new[]{-1,0,1,2,3,4,5,6})foreach(int detail in new[]{-1,0,1,2}){
  if(category<0&&detail!=-1)continue;
  byte[] ds=new byte[65536];var init=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(init,0,ds,0xca4,init.Length);
  ds[0xaeee]=0xf1;ds[0xaeef]=0x2b;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0x12e7]=0x60;
  ds[0x2c00]=100;ds[0x2c01]=255;ds[0x2c02]=255;ds[0x2c03]=0x3f;ds[0xca4]=(byte)(animated?1:0);ds[0xa14c]=0x80;ds[0xa14d]=0x40;
  byte[] original=(byte[])ds.Clone(),canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%13);
  var screen=new JohnServiceRecordScreen(ui,glyph,Font);screen.Open(canvas,recipient.Portrait(ds),supplemental.Header(recipient.Name(ds)),24);
  var clock=new JohnDriverIrqClock();int draws=0;long now=0;
  var visit=new JohnServiceAppointmentVisit(ds,canvas,ui,text,drink,screen,glyph,clock,delegate(int max){C(max==3,"only rand3");draws++;return 2;});
  C(visit.Stage==JohnServiceAppointmentVisit.Phase.Selection&&visit.RowCount==7&&visit.MessageId==0x216,"216 directly seven rows no ACK");
  if(category>=0)for(int i=0;i<category;i++)C(visit.Key(canvas,31),"category down");
  C(visit.Key(canvas,category<0?27:13),"category choose");
  for(int polls=0;visit.Busy;polls++){
   C(polls<100&&!visit.Key(canvas,13),"category restore exclusive");C(visit.State()[0x2c01]==255&&draws==0,"no category early write");now+=20000;visit.Poll(canvas,now);
  }
  // 796D waits at pair0 through floor(height/16), inclusive, including last.
  C(visit.RestoreOwner.Waits==(animated?196/16+1:0),"seven-row selector13 waits incl last");
  if(category>=0){
   C(visit.Stage==JohnServiceAppointmentVisit.Phase.Selection&&visit.RowCount==3&&visit.MessageId==0x217,"217 directly detail3 no ACK");
   C(visit.State()[0x2c01]==category&&visit.State()[0x2c02]==255,"category write before detail");
   if(detail>=0)for(int i=0;i<detail;i++)C(visit.Key(canvas,31),"detail down");
   C(visit.Key(canvas,detail<0?27:13),"detail choose");
   for(int polls=0;visit.Busy;polls++){C(polls<100&&draws==0,"no early RNG");C(visit.State()[0x2c01]==category,"no early detail write");now+=20000;visit.Poll(canvas,now);}
   C(visit.RestoreOwner.Waits==(animated?100/16+1:0),"detail selector7 waits incl last");
   if(detail>=0){C(visit.Stage==JohnServiceAppointmentVisit.Phase.Wait&&visit.MessageId==0x218&&draws==1,"218 only after single RNG");C(visit.State()[0x2c01]==(category|(detail<<4))&&visit.State()[0x2c02]==4,"source delay relation100 actor60 draw2 =>4");C(!visit.Key(canvas,32),"raw Space rejected host adapter separate");C(visit.Key(canvas,13),"218 ACK");}
  }
  C(visit.Stage==JohnServiceAppointmentVisit.Phase.Finished&&!clock.Busy&&screen.IsOpen,"caller still owns panel796D");
  byte[] after=visit.State();for(int i=0;i<65536;i++){bool changed=(i==0x2c01||i==0x2c02||i==0xa14c||i==0xa14d);C(changed||after[i]==original[i],"full DS write bounds");C(ds[i]==original[i],"input immutable");}
  C(after[0xa14c]==0&&after[0xa14d]==0,"selector word clear");
  if(category<0)C(after[0x2c01]==255&&after[0x2c02]==255&&draws==0,"first cancel no appointment write");
  else if(detail<0)C(after[0x2c01]==255&&after[0x2c02]==255&&draws==0,"second cancel preserves wait");
  routes++;
 }
 Console.WriteLine("PASS appointment rendered7country/3detail selectors/no invented entry ACK/all7categories/3details/2cancels/bothanimations/source13+7waits/single rand3/final218ACK/callerpanelownership "+routes+" synthetic routes/"+count+" assertions; not host or actual Player");
 }
}
'@
Add-Type -TypeDefinition $source
[ServiceAppointmentOracle]::Run()
