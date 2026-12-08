$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnFacility1Resources','JohnPortChatResources','JohnFacility1MenuScreen')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class ChatMenuOracle {
 static long assertions;static void Check(bool b,string m){assertions++;if(!b)throw new Exception(m);}
 static void Same(byte[] a,byte[] b,string m){for(int i=0;i<a.Length;i++)Check(a[i]==b[i],m+"/"+i);}
 public static void Run(){
  byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var r=new JohnPortChatResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-chat.bytes"));
  byte[][] rows=r.MenuRows(3);Check(rows.Length==3,"resource header remains3; caller BL2 independently limits selection");int max=Math.Max(rows[0].Length,rows[1].Length),w=8*(max+4);const int t=144,h=72;
  for(int mask=0;mask<4;mask++){
   byte[] before=new byte[307200];for(int i=0;i<before.Length;i++)before[i]=(byte)((i*11+i/640)%16);byte[] expected=(byte[])before.Clone(),c=(byte[])before.Clone();
   // Independent pixel dispatch for FEA7358 frame/shadows, BL2 -> height72.
   for(int y=t;y<t+h;y++)for(int x=480;x<480+w;x++){int dy=y-t,dx=x-480,at=-1;if(dy<8)at=dx<8?0x2c20:dx>=w-8?0x2c40:0x2ca0;else if(dy>=h-8)at=dx<8?0x2c60:dx>=w-8?0x2c80:0x2d00;else if(dx<8||dx>=w-8)at=dx<8?0x2cc0:0x2ce0;byte color=7;if(at>=0){color=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)color|=(byte)(1<<p);}expected[y*640+x]=color;}
   for(int y=t+4;y<t+h+4;y++)for(int x=480+w;x<488+w;x++)expected[y*640+x]=(byte)(((y%2==0?0xaf:0x5f)&(128>>(x%8)))!=0?15:0);
   for(int y=t+h;y<t+h+4;y++)for(int x=480;x<480+w;x++)expected[y*640+x]=(byte)(((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))&(128>>(x%8)))!=0?15:0);
   for(int row=0;row<2;row++){
    int left=496+8*((max-rows[row].Length)/2);
    for(int k=0;k<rows[row].Length;k++){int at=k;if(rows[row][k]==32)continue;byte[] g=r.Glyph(rows[row][k]*256+rows[row][++k]);for(int bit=0;bit<224;bit++)expected[(t+16+24*row+bit/16)*640+left+8*at+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);}
    if((mask&(1<<row))!=0)for(int y=0;y<16;y++)for(int x=0;x<8*max;x++)if((ui[0x280+y]&(128>>(x%8)))!=0)expected[(t+16+24*row+y)*640+496+x]=7;
   }
   for(int y=t+16;y<t+32;y++)for(int x=488;x<488+8*(max+2);x++)expected[y*640+x]^=7;
   var menu=new JohnFacility1MenuScreen(ui,r.MenuRows,r.Glyph);menu.Open(c,3,false,mask);Check(menu.RowCount==2,"BL2 excludes raw resource row2");Same(c,expected,"source2rowframe/PAT/highlight");
   int result;Check(!menu.Click(c,500,208,out result)&&menu.IsOpen,"raw third-row y208 cannot call arbitrary adjacent farword");
   Check(menu.Key(c,31,out result)&&menu.Selection==1,"down to row1");Check(menu.Key(c,31,out result)&&menu.Selection==0,"two-row wrap, never row2");
   Check(menu.Key(c,27,out result)&&result==255,"Esc returnsFF");Same(c,before,"cancel fullrestore");
   for(int row=0;row<2;row++){menu.Open(c,3,false,mask);Check(menu.Click(c,500,160+24*row,out result),"actual two-row hit");if((mask&(1<<row))!=0){Check(result==-1&&menu.IsOpen,"disabled preserved");menu.Key(c,27,out result);}else Check(result==row&&!menu.IsOpen,"only callback0or1");Same(c,before,"pointer fullrestore");}
  }
  Console.WriteLine("PASS MENU3 original BL2 not header3/physical144-height72/4masks/8pointerroutes/"+assertions+" assertions with independent fullcanvas/no adjacent-word thirdcallback; NOT connected business");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.ChatMenuOracle]::Run()
