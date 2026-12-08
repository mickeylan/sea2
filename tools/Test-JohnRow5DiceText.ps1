$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Security.Cryptography;using System.Collections.Generic;'
foreach($n in @('JohnRow5DiceScreen','JohnFacility1Row5Resources','JohnRow5DiceResources','JohnRow5DiceHand','JohnPostedQuoteCursor')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class DiceTextCheck {
 static byte[] Glyph(int ch){return new byte[]{(byte)ch,129,66,36,24,36,66,129};}
 static void Paint(byte[] c,byte[] g,int x,int y,int width,byte fg,byte bg){int height=width==16?14:16;for(int yy=0;yy<height;yy++)for(int xx=0;xx<width;xx++){int b=width==16?g[yy*2+xx/8]:g[yy/2];c[(y+40+yy)*640+8*x+xx]=(b&(128>>(xx%8)))!=0?fg:bg;}}
 public static string Run(){long checks=0;var r=new Sea2.Prototype.JohnRow5DiceResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-row5-dice.bytes"));var cards=new Sea2.Prototype.JohnFacility1Row5Resources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-row5-resources.bytes"));
 foreach(int kind in new[]{0,1,2,3,4,6,10})foreach(int x in new[]{14,43}){
 var screen=new Sea2.Prototype.JohnRow5DiceScreen(cards,r,Glyph);byte[] actual=new byte[307200],expected=new byte[307200];for(int i=0;i<actual.Length;i++)actual[i]=expected[i]=(byte)(i%16);byte[] category=r.Category(kind);var raw=new List<byte>(new byte[]{27,67,49,27,66,55,65,1});raw.AddRange(category);raw.AddRange(new byte[]{27,67,48,27,66,55,55});screen.Text(actual,raw.ToArray(),x,16,x,x+23,24);Paint(expected,Glyph(65),x,16,8,1,7);int cursor=x+1;for(int i=0;i<category.Length;i++){if(category[i]<129){Paint(expected,Glyph(category[i]),cursor++,16,8,1,7);}else{int code=category[i]*256+category[++i];Paint(expected,r.Glyph(code),cursor,16,16,1,7);cursor+=2;}}Paint(expected,Glyph(55),cursor++,16,8,0,7);if(screen.Cursor.XByte!=cursor||screen.Cursor.Y!=16||screen.Foreground!=0||screen.Background!=7)throw new Exception("literal01 noadv and scoped color state");for(int p=0;p<actual.Length;p++){checks++;if(actual[p]!=expected[p])throw new Exception("fullcanvas colors/PAT/ASCII category="+kind+" p="+p);}
 byte[] snapshot=(byte[])actual.Clone();bool refused=false;try{screen.Text(actual,new byte[]{27,88,49},x,16,x,x+23,24);}catch(NotSupportedException){refused=true;}if(!refused)throw new Exception("unknownESC refuses");for(int p=0;p<actual.Length;p++){checks++;if(actual[p]!=snapshot[p])throw new Exception("atomic unknowncontrol");}
 }
 return "PASS dice bounded B5A8-C1-B7/C0-B7/seven original categoryPAT/ASCII/01-noop/14layouts/fullcanvas/unknownESC atomic/"+checks+" assertions; compatibility ASCII NOT ROM or actualPlayer";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceTextCheck]::Run()
