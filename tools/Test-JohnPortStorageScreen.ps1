$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Security.Cryptography;`nusing System.Collections.Generic;`n"
foreach($name in @('JohnPortStorageScreen','JohnNativePortResources','JohnDriverIrqClock','OriginalSeaWaitCounter')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class StorageScreenOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Run(){string path="Assets/StreamingAssets/OriginalCity/";byte[] ui=File.ReadAllBytes(path+"john-dialogue-ui.bytes");var r=new JohnNativePortResources(File.ReadAllBytes(path+"john-native-port.bytes"));r.LoadStorage(File.ReadAllBytes(path+"john-port-storage.bytes"));long pixels=0;
 for(int fixture=0;fixture<4;fixture++){
  byte[] before=new byte[307200];for(int i=0;i<before.Length;i++)before[i]=(byte)((i*11+i/640+fixture*3)&15);byte[] actual=(byte[])before.Clone(),want=(byte[])before.Clone();
  for(int y=200;y<336;y++)for(int x=480;x<632;x++){
   int dx=x-480,dy=y-200,at=-1;byte color=7;
   if(dy<8)at=dx<8?0x2c20:dx>=144?0x2c40:0x2ca0;
   else if(dy>=128)at=dx<8?0x2c60:dx>=144?0x2c80:0x2d00;
   else if(dx<8||dx>=144)at=dx<8?0x2cc0:0x2ce0;
   if(at>=0){color=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)color|=(byte)(1<<p);}
   want[y*640+x]=color;
  }
  for(int y=204;y<340;y++)for(int x=632;x<640;x++)want[y*640+x]=(byte)(((y%2==0?0xaf:0x5f)&(128>>(x%8)))!=0?15:0);
  for(int y=336;y<340;y++)for(int x=480;x<632;x++)want[y*640+x]=(byte)(((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))&(128>>(x%8)))!=0?15:0);
  // Seven exact source PAT codes from authenticated DS B06F, not agent count6.
  int[] header={0x9ef2,0xa278,0x92e2,0x9ea1,0x94b3,0xadaf,0x9ef2};for(int i=0;i<header.Length;i++){byte[] g=r.Glyph(header[i]);for(int bit=0;bit<224;bit++)want[(216+bit/16)*640+496+16*i+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);}
  for(int y=240;y<320;y++)for(int x=496;x<624;x++)want[y*640+x]=7;
  var v=new JohnPortStorageScreen(ui,r);v.OpenEmpty(actual);for(int i=0;i<307200;i++){Check(actual[i]==want[i],"storageactualsourcepanel "+fixture+"/"+i);pixels++;}
  bool duplicate=false;try{v.OpenEmpty(actual);}catch(InvalidOperationException){duplicate=true;}Check(duplicate,"oneownedstorageframe");v.RestoreEndpoint(actual);for(int i=0;i<307200;i++){Check(actual[i]==before[i],"storagefullendpointrestore "+i);pixels++;}
  bool twice=false;try{v.RestoreEndpoint(actual);}catch(InvalidOperationException){twice=true;}Check(twice,"no-double-pop");
 }
 long stripPixels=0;
 for(int fixture=0;fixture<4;fixture++){
  byte[] under=new byte[307200];for(int i=0;i<under.Length;i++)under[i]=(byte)((i*3+fixture)&15);byte[] c=(byte[])under.Clone();var view=new JohnPortStorageScreen(ui,r);view.OpenEmpty(c);byte[] want=(byte[])c.Clone();var clock=new JohnDriverIrqClock();view.BeginRestore(c,true,clock);
  for(int pair=0;pair<9;pair++){
   long now=(pair*5L*4096000000L+1193181)/1193182;
   Check(view.PollRestore(c,now)&&view.Restoring,"restorepair + mandatorylastwait");
   // Independent original796D y+8*i then y+h-8-8*i, h140.
   foreach(int y0 in new[]{200+8*pair,332-8*pair})for(int y=y0;y<y0+8;y++)for(int x=480;x<640;x++)want[y*640+x]=under[y*640+x];
   for(int i=0;i<c.Length;i++){Check(c[i]==want[i],"796D pair fullcanvas "+pair+"/"+i);stripPixels++;}
   long early=((pair*5L+4)*4096000000L+1193181)/1193182;Check(!view.PollRestore(c,early)&&view.Restoring,"fourIRQwait remains");
  }
  Check(!view.PollRestore(c,(45L*4096000000L+1193181)/1193182)&&!view.Restoring&&view.RestoreWaits==9&&!clock.Busy,"lastpairwaitthenownerrelease");for(int i=0;i<c.Length;i++)Check(c[i]==under[i],"animatedrestoreendpoint");
 }
 Check(stripPixels==11059200,"stripcoverage");Console.WriteLine("PASS original796D storage140height/9top-bottom-pairs/11059200 independent fullcanvas pixels/sharedF1/fivefutureIRQs-perpair/lastpairwait/noinstantrestore; indexed projection NOT planar heap identity");
 Check(pixels==2457600,"storagepixelcoverage");Console.WriteLine("PASS storage7849 2457600 independent fullpalettepixels/4underlays/frame480-200-152-136/shadow160-140/B06FsevenPAT/blank81A4list/endpointrestore/duplicate-refusal; renderer prerequisite NOT original796Dtimedanimation or connectedbusiness");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.StorageScreenOracle]::Run()
