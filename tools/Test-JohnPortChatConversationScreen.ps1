$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnPostedQuoteCursor','JohnPortChatResources','JohnPortChatPortraits','JohnPortChatConversationScreen')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class ChatConversationOracle {
 static long assertions;static void Check(bool b,string m){assertions++;if(!b)throw new Exception(m);}
 static void Same(byte[] a,byte[] b,string m){for(int i=0;i<a.Length;i++)Check(a[i]==b[i],m+"/"+i);}
 static byte[] Text(byte[] c,JohnPortChatResources r,int id){byte[] raw=r.Message(id);int x=248;foreach(int dummy in new int[0]){}for(int i=0;i<raw.Length;i+=2){byte[] g=r.Glyph(raw[i]*256+raw[i+1]);for(int bit=0;bit<224;bit++)c[(248+bit/16)*640+x+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);x+=16;}return c;}
 public static void Run(){
  byte[] ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var r=new JohnPortChatResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-chat.bytes"));var faces=new JohnPortChatPortraits(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-chat-portraits.bytes"));
  foreach(int actor in new[]{85,96}){
   byte[] before=new byte[307200];for(int i=0;i<before.Length;i++)before[i]=(byte)((i*11+i/640+actor)%16);byte[] expected=(byte[])before.Clone(),c=(byte[])before.Clone();
   // Independent absolute coordinates:7DAC direct50C4 xByte20,y192,w39,h144;
   // complete7358..74F4 shows no shadows. Corner/edge source offset per pixel.
   for(int y=232;y<376;y++)for(int x=160;x<472;x++){
    int dy=y-232,dx=x-160,at=-1;
    if(dy<8)at=dx<8?0x2c20:dx>=304?0x2c40:0x2ca0;
    else if(dy>=136)at=dx<8?0x2c60:dx>=304?0x2c80:0x2d00;
    else if(dx<8||dx>=304)at=dx<8?0x2cc0:0x2ce0;
    int color=7;if(at>=0){color=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)color|=1<<p;}expected[y*640+x]=(byte)color;
   }
   // Oracle uses approved raw extraction indices, not the production face getter.
   string rawPath=actor==85?"Builds/PortEntryEvidence/ChatFace44/portrait44.indices":"Builds/PortEntryEvidence/ChatFace96Corrected/actor96.indices";
   byte[] original=File.ReadAllBytes(rawPath);Check(original.Length==64*80,"source width8bytes-height50h");for(int i=0;i<original.Length;i++)expected[(248+i/64)*640+176+i%64]=original[i];Text(expected,r,0x48);
   var screen=new JohnPortChatConversationScreen(ui,r,faces);screen.Open(c,actor,24);Same(c,expected,"7F06 wholecanvas/frame/no-shadow/64x80portrait/MSG48");Check(screen.Cursor.XByte==39&&screen.Cursor.Y==208,"48 finalcursor");
   bool failed=false;try{screen.Open(c,actor,24);}catch(InvalidOperationException){failed=true;}Check(failed,"duplicate snapshot refused");Same(c,expected,"duplicate open atomic");
   for(int y=248;y<360;y++)for(int x=248;x<464;x++)expected[y*640+x]=7;Text(expected,r,0x4b);
   screen.AfterGreeting(c);Same(c,expected,"7F6E only clears216x112 then4B");Check(screen.Cursor.XByte==53&&screen.Cursor.Y==208,"4B finalcursor");
   Same(screen.RestoredTarget(c),before,"144height312width target");Same(c,expected,"target does not paint immediately");screen.CompleteRestore();Check(!screen.IsOpen,"snapshot release");
   failed=false;try{screen.Open(c,84,24);}catch(NotSupportedException){failed=true;}Check(failed&&!screen.IsOpen,"unknown portrait atomic refusal");Same(c,expected,"unknown does not paint");
  }
  Console.WriteLine("PASS7F06-7DAC-7358-7F6E twooriginalportraits64x80/MSG48then4B/no-menu-shadow/"+assertions+" assertions includingwholecanvas/atomicrefusal/restoretarget-only; NOT connected8CEB-business or490Bwait");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.ChatConversationOracle]::Run()
