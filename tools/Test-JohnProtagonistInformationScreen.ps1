$ErrorActionPreference='Stop'
$production=''
foreach($name in @('JohnMoneyDisplay','JohnProtagonistInformationText','JohnPostedQuoteCursor','JohnProtagonistInformationScreen')) {
 $production+=([IO.File]::ReadAllText("Assets/Scripts/$name.cs") -replace '(?m)^using [^;]+;\r?\n','')+"`n"
}
$check=@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.IO;
using System.Security.Cryptography;
using Sea2.Prototype;
public static class ProtagonistScreenOracle {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static long Run(){
  byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");
  byte[] ds=new byte[65536],canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);
  byte[] before=(byte[])canvas.Clone();byte[][] menu={new byte[]{65},new byte[]{66},new byte[]{67}},countries={new byte[]{68},new byte[]{69},new byte[]{70},new byte[]{71},new byte[]{72},new byte[]{73}};
  var screen=new JohnProtagonistInformationScreen(ui);
  screen.Draw(canvas,ds,menu,countries,24,c=>new byte[28],c=>new byte[8]);
  for(int y=0;y<480;y++)for(int x=0;x<640;x++){
   byte expected=before[640*y+x];
   if(x>=120&&x<368&&y>=72&&y<240){
    int at=-1,sy=0;
    if(y<80){at=x<128?0x2c20:x<360?0x2ca0:0x2c40;sy=y-72;}
    else if(y>=232){at=x<128?0x2c60:x<360?0x2d00:0x2c80;sy=y-232;}
    else if(x<128){at=0x2cc0;sy=y-80;}
    else if(x>=360){at=0x2ce0;sy=y-80;}
    expected=7;if(at>=0){int value=0;for(int p=0;p<4;p++)value|=((ui[at+4*(sy%8)+p]>>(7-x%8))&1)<<p;expected=(byte)value;}
   }
   C(canvas[640*y+x]==expected,"full frame/underlay/text background "+x+","+y);
  }
  C(screen.Cursor.XByte==44&&screen.Cursor.Y==152,"final appended cursor");C(screen.Style==1&&screen.Foreground==2&&screen.Background==7,"persistent F/C/B");
  byte[] stable=(byte[])canvas.Clone();bool bad=false;try{screen.Draw(canvas,ds,menu,countries,24,c=>null,c=>new byte[8]);}catch(NotSupportedException){bad=true;}C(bad,"missing glyph rejection");for(int i=0;i<canvas.Length;i++)C(canvas[i]==stable[i],"atomic fail canvas");C(screen.Cursor.XByte==44&&screen.Style==1,"atomic fail state");
  Func<int,byte[]> inkPat=c=>{byte[] b=new byte[28];for(int i=0;i<b.Length;i++)b[i]=255;return b;};Func<byte,byte[]> inkAscii=c=>{byte[] b=new byte[8];for(int i=0;i<b.Length;i++)b[i]=255;return b;};
  foreach(int invert in new[]{0,1})foreach(int affinity in new[]{0,99,100,255}){
   ds[0xc2d6]=(byte)invert;for(int i=0;i<6;i++)ds[0x125a+6+i]=(byte)affinity;
   byte[] old=(byte[])ds.Clone();screen.Draw(canvas,ds,menu,countries,24,inkPat,inkAscii);
   C(canvas[88*640+136]==(invert==0?6:4),"heading C6 mapping");
   C(canvas[112*640+224]==(invert==0?5:4),"country C5 mapping");
   C(canvas[112*640+328]==(affinity<100?(invert==0?2:0):0),"country sign C2 numeric");
   for(int i=0;i<65536;i++)C(ds[i]==old[i],"render projection noDS mutation");
  }
  return checks;
 }
}
'@
Add-Type -TypeDefinition ($check+"`n"+$production)
$n=[ProtagonistScreenOracle]::Run()
Write-Output "PASS CD71 screen $n assertions/full307200frame-underlay/8color-affinitycases/final44-152cursor/Fstate/atomic-missing/DSimmutable; render projection NOT modal/Player/ROM proof"
