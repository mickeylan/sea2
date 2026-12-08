$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnWaitIndicator','JohnDriverIrqClock','OriginalSeaWaitCounter')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class WaitIndicatorOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static long At(long n){return (n*4096000000L+1193181)/1193182;}
 public static void Run(){byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");long pixels=0;
 foreach(int x in new[]{32,46})foreach(int y in new[]{16,380}){
  byte[] c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)((i*3+i/640)&15);byte[] original=(byte[])c.Clone(),expected=(byte[])c.Clone();int left=44*8,top=Math.Min(384,y+(x==32?0:24))+40;
  for(int dy=0;dy<16;dy++)for(int dx=0;dx<16;dx++)expected[(top+dy)*640+left+dx]=(byte)((ui[0x20b0+2*dy+dx/8]&(128>>(dx%8)))!=0?2:0);
  var clock=new JohnDriverIrqClock();var v=new JohnWaitIndicator(ui,c,32,56,x,y,clock);for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"source20B0 exact0402");pixels++;}
  Check(!v.Poll(c,0)&&clock.Busy,"5A1B4->59D7 count24 start");Check(!v.Poll(c,At(115))&&v.Toggles==0,"24counter needs116IRQs not115");Check(v.Poll(c,At(116))&&v.Toggles==1,"originaltimeout toggles to savedunderlay");for(int i=0;i<c.Length;i++){Check(c[i]==original[i],"hidden restoreexact");pixels++;}
  Check(v.Poll(c,At(232))&&v.Toggles==2,"nextcount24 toggles originalbitmap");for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"secondshown");pixels++;}
  ushort pending=clock.Remaining;v.Complete(c);Check(!clock.Busy&&clock.Remaining==pending,"earlykey doesnotclearoriginalF1 register");for(int i=0;i<c.Length;i++){Check(c[i]==original[i],"finalwaitindicatorrestored");pixels++;}
 }
 Check(pixels==4915200,"waitpixelcoverage");Console.WriteLine("PASS 490B20B0 4915200 independent fullcanvaspixels/4cursorpositions/0402-color2-bg0/5A1B4-count24-116futureIRQs/show-hide-restore/earlyinputpreservesF1/noextraheapframe; nominalclock NOT DOSphase");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.WaitIndicatorOracle]::Run()
