$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`n"
foreach($name in @('JohnNativePortResources','JohnPostedQuote','JohnPostedQuoteCursor','JohnPostedQuoteScreen')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class NativePortTextOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 public static void Run(){var r=new JohnNativePortResources(Load("john-native-port.bytes"));r.LoadPrefix(Load("john-native-port-prefix.bytes"));long pixels=0;int parts=0;
 for(int country=0;country<6;country++){
  var view=new JohnPostedQuoteScreen(Load("john-dialogue-ui.bytes"));byte[] c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)((i*11+i/640)%16);
  bool refused=false;try{view.AppendPortText(c,r.Message(0x199),r.Glyph,24,null);}catch(InvalidOperationException){refused=true;}Check(refused,"no implicit frame/cursor");
  view.DrawPortText(c,new byte[0],r.Glyph,24,null);byte[] expected=(byte[])c.Clone();int x=32,y=16;
  foreach(int id in new[]{0x199,0x19a+country,0x1a0}){
   byte[] raw=r.Message(id);
   // Independent raw49BD normal stream oracle, not production cursor/raster.
   for(int i=0;i<raw.Length;i++){
    int code=raw[i];if(code==10){if(x!=32){x=32;if(y+24<=400)y+=24;}continue;}
    Check(code>=0x81&&code<=0xd8&&i+1<raw.Length,"prefix actual PAT-only controls");code=code*256+raw[++i];byte[] g=r.Glyph(code);
    for(int bit=0;bit<224;bit++)expected[(y+40+bit/16)*640+8*x+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);
    x+=2;if(x>56){x=32;if(y+24<=400)y+=24;}
   }
   view.AppendPortText(c,raw,r.Glyph,24,null);Check(view.LastPortCursor.XByte==x&&view.LastPortCursor.Y==y,"actual continued cursor");for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"prefix continued full raster "+country+"/"+id+"/"+i);pixels++;}parts++;
  }
  byte[] before=(byte[])c.Clone();var old=view.LastPortCursor;
  refused=false;try{view.AppendPortText(c,r.Message(0x199),delegate(int code){return null;},24,null);}catch(NotSupportedException){refused=true;}Check(refused&&Object.ReferenceEquals(old,view.LastPortCursor),"failedappend cursor atomic");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"failedappend canvas atomic");
  refused=false;try{view.AppendPortText(c,new byte[]{27,67,48},r.Glyph,24,null);}catch(NotSupportedException){refused=true;}Check(refused&&Object.ReferenceEquals(old,view.LastPortCursor),"unclosed ESC refused not invented");
 }
 Check(parts==18&&pixels==5529600,"coverage");Console.WriteLine("PASS native request199+six19A-19F+1A0 continued56EE normal text/18parts/5529600 independent fullpalettepixels/physical+40/finalcursors/atomic-missingPAT-and-ESC/noimplicitframe; renderer prerequisite NOT native8993 runtime or lowerportrait acceptance");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.NativePortTextOracle]::Run()
