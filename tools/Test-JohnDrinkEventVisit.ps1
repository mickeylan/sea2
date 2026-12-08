$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Text;using System.Globalization;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($n in @('JohnFacility1Resources','JohnDrinkEventVisit','JohnDrinkPages','JohnDrinkCoordinates','JohnDrinkDialogue','JohnGeneratedPortraits','JohnDrinkResources','JohnDrinkRumorRoute','JohnDrinkDynamicPat','JohnDrinkGoodsNames','JohnPostedQuoteCursor','JohnFacility1EventFlow','JohnDriverIrqClock','JohnWaitIndicator','JohnWindowRestore','OriginalSeaWaitCounter')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class DrinkEventCheck {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}static void Same(byte[] a,byte[] b,string why){C(a.Length==b.Length,why);for(int i=0;i<a.Length;i++)C(a[i]==b[i],why+"/"+i);}
 static byte[] Load(string p){return File.ReadAllBytes(p);}static byte[] Font(byte x){byte[] b=new byte[8];for(int i=0;i<8;i++)b[i]=(byte)(x+i*7);return b;}
 public static void Run(){
 byte[] ui=Load("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var text=new Sea2.Prototype.JohnDrinkResources(Load("Builds/PortEntryEvidence/DrinkResources/drink-resources.bytes"));var faces=new Sea2.Prototype.JohnGeneratedPortraits(Load("Assets/StreamingAssets/OriginalCity/john-generated-portraits.bytes"));var dyn=new Sea2.Prototype.JohnDrinkDynamicPat(Load("Builds/PortEntryEvidence/DrinkDynamicPat/dynamic-pat.bytes"));var goods=new Sea2.Prototype.JohnDrinkGoodsNames(Load("Builds/PortEntryEvidence/DrinkPurchasedGoods/goods-names.bytes"));var facility=new Sea2.Prototype.JohnFacility1Resources(Load("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes"));Func<int,byte[]> pat=delegate(int code){try{return dyn.Glyph(code);}catch(NotSupportedException){try{return goods.Glyph(code);}catch(NotSupportedException){return facility.Glyph(code);}}};
 // Explicit supported-domain contract: reject before any canvas/RNG publication.
 foreach(int address in new[]{0xc2dc,0x8a1e}){
 byte[] invalid=new byte[65536];invalid[0xc2ce]=0xb6;invalid[0xc2cf]=0x12;invalid[0xc2dc]=0x80;invalid[0xc2dd]=0x6a;invalid[0x8a1e]=24;invalid[address]^=1;
 byte[] untouched=new byte[307200];var renderer=new Sea2.Prototype.JohnDrinkDialogue(ui,faces,text,Font,pat);bool refused=false;
 try{Sea2.Prototype.JohnDrinkEventVisit.Preflight(invalid,untouched,renderer,new Sea2.Prototype.JohnDrinkPages(text,goods.Name),address==0x8a1e?25:24);}catch(NotSupportedException){refused=true;}
 C(refused,"source pointer/line-step domain refusal "+address.ToString("X4"));C(!renderer.IsOpen,"refusal leaves panel unowned");Same(untouched,new byte[307200],"refusal canvas immutable");
 }
 int routes=0;
 for(int animation=0;animation<2;animation++)for(int route=0;route<7;route++){
 byte[] ds=new byte[65536];byte[] template=Load("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(template,0,ds,0xca4,template.Length);ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0xca4]=(byte)animation;
 // Explicit synthetic event fixtures, never normal-career eligibility forcing.
 ds[0xc2dc]=0x80;ds[0xc2dd]=0x6a;ds[0x8a1e]=24;ds[0x8a1f]=0;
 ds[0xcae]=0;ds[0xd5e]=0;ds[0xd62]=(byte)(route==0?1:0);ds[0x12b6+35]=(byte)(route==1?255:0);
 for(int i=0;i<7;i++)ds[0x117a+32*i+3]=3;
 if(route>=4){ds[0xd5e]=1;ds[0xd62]=1;ds[0xd74]=(byte)(route==6?0:5);ds[0xd75]=0;ds[0xd8a]=ds[0xd8b]=0;ds[0x12b6+45]=(byte)(route==5?255:0);ds[0x12b6+44]=0;}
 if(route==3)for(int i=0;i<10;i++)for(int j=0;j<5;j++)ds[0x52d4+30*i+22+j]=16;
 byte[] original=(byte[])ds.Clone(),canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i&15);byte[] before=(byte[])canvas.Clone();var clock=new Sea2.Prototype.JohnDriverIrqClock();int calls=0;var bounds=new List<int>();Func<int,int> random=delegate(int bound){bounds.Add(bound);calls++;if(bound==0x3fff)return 0x1d04;if(bound==7)return 1;if(bound==200)return 0;if(bound==3)return 1;if(bound==8)return 1;if(bound==5)return 4;if(bound==2)return 1;return 0;};
 var screen=new Sea2.Prototype.JohnDrinkDialogue(ui,faces,text,Font,pat);var pages=new Sea2.Prototype.JohnDrinkPages(text,goods.Name);var v=new Sea2.Prototype.JohnDrinkEventVisit(ds,canvas,10,ui,screen,pages,clock,random);C(calls==2&&bounds[0]==0x3fff&&bounds[1]==7,"exact7E15 ordered draws");C(v.Stage==Sea2.Prototype.JohnDrinkEventVisit.Phase.Wait,"intro wait");byte[] visible=(byte[])canvas.Clone();C(!v.Key(canvas,65),"letter refusal");Same(canvas,visible,"letter immutable");int introCalls=calls;long now=500000;v.Poll(canvas,now);C(calls==introCalls,"indicator noRNG");C(v.Key(canvas,13),"intro ack");int pagesSeen=0;
 while(v.Stage==Sea2.Prototype.JohnDrinkEventVisit.Phase.Wait){C(++pagesSeen<5,"pagebound");v.Key(canvas,27);}
 if(route==4||route==5)C(calls==2,"special5E71 no additional RNG before finalrestore");
 if(route==6)C(calls>2&&v.State()[0xd62]==1,"specialreturn0 ordinary bypasses request and noOR02");
 C(v.RestoreOwner!=null,"one final796D owner");int waitExpected=animation==1?10:0;var restore=v.RestoreOwner;int frozen=calls;
 while(v.Stage!=Sea2.Prototype.JohnDrinkEventVisit.Phase.Finished){C(!v.Key(canvas,13),"busy refusal");now+=20000;v.Poll(canvas,now);C(calls==frozen,"restore RNG immutable");C(now<10000000,"restore bounded");}
 C(restore.Waits==waitExpected,"144height tenwaits incllast");Same(canvas,before,"onepanel final target");Same(ds,original,"caller DS immutable");byte[] result=v.State();for(int i=0;i<65536;i++)C(result[i]==(i==0xd62&&route==0?(byte)(original[i]|2):original[i]),"onlyrequestD62change");C(pagesSeen==(route==2||route==4||route==5||route==6?2:1),"source page count");routes++;
 }
 Console.WriteLine("PASS drink6009 "+routes+" explicit synthetic request/hint/port/category animated-immediate routes/"+checks+" assertions/7E15exact2draws/intro490B-before-routing/textonlypages/single796D10waits/fullDSbounds; no quantity/payment or actualPlayer certification");
 }
}
'@
Add-Type -TypeDefinition $source
[DrinkEventCheck]::Run()
