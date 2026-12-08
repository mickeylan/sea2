$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('OriginalSeaWaitCounter','JohnDriverIrqClock','JohnWindowRestore','JohnFacility1Resources','JohnOrdinaryMenuResources','JohnFacility1MenuScreen')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class SpecialMenuOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Run(){byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var r=new JohnOrdinaryMenuResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-ordinary-menus.bytes"));long pixels=0;int pointers=0;
 foreach(int id in new[]{1,4}){byte[][] rows=r.MenuRows(id);int max=0;foreach(byte[] row in rows)max=Math.Max(max,row.Length);int w=(max+4)*8,h=24*(rows.Length+1);
 for(int mask=0;mask<(1<<rows.Length);mask++){
 byte[] before=new byte[307200];for(int i=0;i<before.Length;i++)before[i]=(byte)((i*11+i/640)%16);var expected=(byte[])before.Clone();var c=(byte[])before.Clone();
 for(int y=144;y<144+h;y++)for(int x=480;x<480+w;x++){int dy=y-144,dx=x-480,at=-1;if(dy<8)at=dx<8?0x2c20:dx>=w-8?0x2c40:0x2ca0;else if(dy>=h-8)at=dx<8?0x2c60:dx>=w-8?0x2c80:0x2d00;else if(dx<8||dx>=w-8)at=dx<8?0x2cc0:0x2ce0;byte col=7;if(at>=0){col=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)col|=(byte)(1<<p);}expected[y*640+x]=col;}
 for(int y=148;y<148+h;y++)for(int x=480+w;x<488+w;x++)expected[y*640+x]=(byte)(((y%2==0?0xaf:0x5f)&(128>>(x%8)))!=0?15:0);
 for(int y=144+h;y<148+h;y++)for(int x=480;x<480+w;x++)expected[y*640+x]=(byte)(((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))&(128>>(x%8)))!=0?15:0);
 for(int j=0;j<rows.Length;j++){for(int k=0;k<rows[j].Length;k++){int at=k;if(rows[j][k]==32)continue;byte[] g=r.Glyph(rows[j][k]*256+rows[j][++k]);int left=496+8*((max-rows[j].Length)/2)+8*at;for(int bit=0;bit<224;bit++)expected[(160+24*j+bit/16)*640+left+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);}
 if((mask&(1<<j))!=0)for(int y=0;y<16;y++)for(int x=0;x<8*max;x++)if((ui[0x280+y]&(128>>(x%8)))!=0)expected[(160+24*j+y)*640+496+x]=7;}
 for(int y=160;y<176;y++)for(int x=488;x<488+8*(max+2);x++)expected[y*640+x]^=7;
 var menu=new JohnFacility1MenuScreen(ui,r.MenuRows,r.Glyph);menu.Open(c,id,false,mask);for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"MENU"+id+" mask"+mask+" physical raster"+i);pixels++;}int result;menu.Key(c,27,out result);Check(result==255,"cancel");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"full restore");
 for(int row=0;row<rows.Length;row++){menu.Open(c,id,false,mask);Check(!menu.Click(c,490,159,out result),"old/top-edge click should not hit");bool hit=menu.Click(c,490,161+24*row,out result);Check(hit,"physical pointer hit");if((mask&(1<<row))!=0){Check(menu.IsOpen&&menu.Selection==row&&result==-1,"disabled retains selected owner");menu.Key(c,27,out result);}else Check(!menu.IsOpen&&result==row,"enabled physical submit");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"pointer restore");pointers++;}
 }}
 long deferredPixels=0;int waitCount=0;
 foreach(int id in new[]{1,4})foreach(bool animate in new[]{false,true})foreach(int action in new[]{0,1,2,3}){
  byte[] original=new byte[307200];for(int i=0;i<original.Length;i++)original[i]=(byte)((i*7+i/640)%16);byte[] c=(byte[])original.Clone();var menu=new JohnFacility1MenuScreen(ui,r.MenuRows,r.Glyph);menu.Open(c,id,false,0);int selection=action==3?1:0,result;byte[] expected=(byte[])c.Clone();if(action==3){menu.Key(c,31,out result);expected=(byte[])c.Clone();}
  int longest=0;foreach(byte[] row in r.MenuRows(id))longest=Math.Max(longest,row.Length);for(int y=160+24*selection;y<176+24*selection;y++)for(int x=488;x<488+8*(longest+2);x++)expected[y*640+x]^=7;
  bool used=action==3?menu.ClickDeferred(c,490,185,out result):menu.KeyDeferred(c,action==0?13:action==1?27:48,out result);Check(used&&result==(action==0?0:action==3?1:255)&&menu.Closing&&menu.IsOpen,"deferred selected result/snapshot owner");Check(menu.Selection==selection&&menu.DisabledMask==0,"retain selection metadata");for(int i=0;i<c.Length;i++)Check(c[i]==expected[i],"source highlight removed only before796D");
  Check(menu.RestoreTop==144&&menu.RestoreHeight==(id==1?76:100)&&menu.RestoreWidth==8*(longest+5),"shadow inclusive exact geometry");int ignored;Check(!menu.Key(c,13,out ignored)&&!menu.Click(c,490,161,out ignored),"pending input rejection");byte[] target=menu.RestoreTarget(c);for(int i=0;i<c.Length;i++)Check(target[i]==original[i],"retained snapshot target");var clock=new JohnDriverIrqClock();var restore=new JohnWindowRestore(target,480,144,menu.RestoreWidth,menu.RestoreHeight,animate,clock);int pairs=menu.RestoreHeight/16+1;
  if(animate){for(int pair=0;pair<pairs;pair++){restore.Poll(c,pair*20000L);for(int y=0;y<8;y++)foreach(int at in new[]{144+8*pair+y,144+menu.RestoreHeight-8-8*pair+y})Array.Copy(original,at*640+480,expected,at*640+480,menu.RestoreWidth);for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"independent parent strips/outside");deferredPixels++;}Check(!restore.Finished&&clock.Busy&&menu.IsOpen,"last painted pair still owes wait/snapshot");}restore.Poll(c,pairs*20000L);Check(restore.Waits==pairs&&!clock.Busy,"5/7 finalwait before callback");waitCount+=restore.Waits;}else restore.Poll(c,0);
  Check(restore.Finished&&menu.IsOpen&&menu.Closing,"no callback from pixel completion");menu.CompleteDeferredClose(c);Check(!menu.IsOpen&&!menu.Closing,"release after finalwait");for(int i=0;i<c.Length;i++)Check(c[i]==original[i],"full endpoint unchanged");
 }
 Console.WriteLine("PASS MENU1/4 deferred16routes/5-7shadow-inclusive-F1waits/"+waitCount+"waits/"+deferredPixels+" independentpixels/highlight-cleanup/snapshot-selection-retained/inputblocked/finalwait-before-release; indexed projection only");
 Console.WriteLine("PASS MENU1/4 physical+40 source raster "+pixels+" palettepixels/"+pointers+" pointer-maskcases/allmasks/fullrestore; old MENU0D/0E/0F untouched");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.SpecialMenuOracle]::Run()
