$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnFacility1Resources','JohnNativePortResources','JohnFacility1MenuScreen')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class NativePortMenuOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Run(){byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var r=new JohnNativePortResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-native-port.bytes"));r.LoadStorage(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-storage.bytes"));long pixels=0;int pointers=0;
 foreach(int menuId in new[]{9,8}){byte[][] rows=menuId==9?r.MenuRows():r.StorageMenuRows();int top=menuId==8?104:144;
 // Original MENU9 header6/3, caller AX3C DX68 BL3 -> physical frame144.
 const int w=80,h=96;
 for(int mask=0;mask<8;mask++){
  byte[] before=new byte[307200];for(int i=0;i<before.Length;i++)before[i]=(byte)((i*11+i/640)%16);var expected=(byte[])before.Clone();var c=(byte[])before.Clone();
  for(int y=top;y<top+96;y++)for(int x=480;x<560;x++){int dy=y-top,dx=x-480,at=-1;if(dy<8)at=dx<8?0x2c20:dx>=w-8?0x2c40:0x2ca0;else if(dy>=h-8)at=dx<8?0x2c60:dx>=w-8?0x2c80:0x2d00;else if(dx<8||dx>=w-8)at=dx<8?0x2cc0:0x2ce0;byte color=7;if(at>=0){color=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)color|=(byte)(1<<p);}expected[y*640+x]=color;}
  for(int y=top+4;y<top+100;y++)for(int x=560;x<568;x++)expected[y*640+x]=(byte)(((y%2==0?0xaf:0x5f)&(128>>(x%8)))!=0?15:0);
  for(int y=top+96;y<top+100;y++)for(int x=480;x<560;x++)expected[y*640+x]=(byte)(((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))&(128>>(x%8)))!=0?15:0);
  for(int row=0;row<3;row++){Check(rows[row].Length==6,"source width6 retained");for(int k=0;k<6;k++){int at=k;if(rows[row][k]==32)continue;byte[] g=r.Glyph(rows[row][k]*256+rows[row][++k]);for(int bit=0;bit<224;bit++)expected[(top+16+24*row+bit/16)*640+496+8*at+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);}
   if((mask&(1<<row))!=0)for(int y=0;y<16;y++)for(int x=0;x<48;x++)if((ui[0x280+y]&(128>>(x%8)))!=0)expected[(top+16+24*row+y)*640+496+x]=7;
  }
  for(int y=top+16;y<top+32;y++)for(int x=488;x<552;x++)expected[y*640+x]^=7;
  Func<int,byte[][]> provider=delegate(int id){if(id!=menuId)throw new Exception("wrong native menu provider");return menuId==9?r.MenuRows():r.StorageMenuRows();};
  var menu=new JohnFacility1MenuScreen(ui,provider,r.Glyph);menu.Open(c,menuId,false,mask);for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"native9 independent raster "+mask+"/"+i);pixels++;}int result;Check(menu.Key(c,27,out result)&&result==255,"native cancel");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"restore");
  for(int row=0;row<3;row++){menu.Open(c,menuId,false,mask);Check(!menu.Click(c,500,top-24,out result)&&!menu.Click(c,500,top,out result)&&!menu.Click(c,500,top+32,out result),"oldY/frame/gap refusal");Check(menu.Click(c,500,top+16+24*row,out result),"physical native row");if((mask&(1<<row))!=0){Check(menu.IsOpen&&result==-1&&menu.Selection==row,"originaldisabled owner");menu.Key(c,27,out result);}else Check(!menu.IsOpen&&result==row,"callback index not service implementation");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"pointer restore");pointers++;}
 }
 }
 Check(pixels==4915200&&pointers==48,"coverage");Console.WriteLine("PASS native MENU9+MENU8 4915200 independent palettepixels/16masks/48pointercases/source9top144-text160/source8top104-text120/3rows disabled-not-deleted/fullrestore; UI prerequisite NOT complete port business");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.NativePortMenuOracle]::Run()
