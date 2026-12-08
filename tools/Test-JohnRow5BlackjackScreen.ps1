$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($name in @('JohnFacility1Row5Resources','JohnRow5BlackjackResources','JohnRow5BlackjackScreen','JohnPostedQuoteCursor')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class BlackjackScreenCheck {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static byte[] Glyph(int c){byte[] g=new byte[8];for(int y=0;y<8;y++)g[y]=(byte)(c*3+y*17);return g;}
 public static string Run(){var resources=new Sea2.Prototype.JohnFacility1Row5Resources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-row5-resources.bytes"));var text=new Sea2.Prototype.JohnRow5BlackjackResources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-row5-blackjack.bytes"));var screen=new Sea2.Prototype.JohnRow5BlackjackScreen(resources,text,Glyph);byte[] data=File.ReadAllBytes("Builds/PortEntryEvidence/Facility1Row5Data/entry9.bin");string[] ranks={"A","2","3","4","5","6","7","8","9","10","J","Q","K"};
 for(int card=0;card<=52;card++){
 int xb=card%2==0?23:53,ly=card%2==0?112:328;byte[] got=new byte[307200];for(int i=0;i<got.Length;i++)got[i]=(byte)(i%16);byte[] expected=(byte[])got.Clone();screen.Card(got,xb,ly,card);
 // Independent plane-by-plane source02D6 store; all4 planes overwrite, no mask.
 for(int y=0;y<48;y++)for(int b=0;b<4;b++){int raw=768*(card/13)+(y*4+b)*4;for(int x=0;x<8;x++){int pixel=0,mask=128>>x;for(int p=0;p<4;p++)if((data[raw+p]&mask)!=0)pixel+=1<<p;expected[(40+ly+y)*640+xb*8+8*b+x]=(byte)pixel;}}
 if(card!=52){string rank=ranks[card%13];for(int i=0;i<rank.Length;i++){byte[] g=Glyph(rank[i]);for(int y=0;y<8;y++)for(int dy=0;dy<2;dy++)for(int x=0;x<8;x++)expected[(40+ly+2*y+dy)*640+8*(xb+i)+x]=(byte)((g[y]&(128>>x))==0?7:0);}}
 for(int i=0;i<got.Length;i++)C(got[i]==expected[i],"0104 suit4planes/32x48/toprank/otherpixels");
 }
 byte[] before=new byte[307200];for(int i=0;i<before.Length;i++)before[i]=(byte)(i%16);byte[] canvas=(byte[])before.Clone();bool refused=false;var bad=new Sea2.Prototype.JohnRow5BlackjackScreen(resources,text,n=>new byte[7]);try{bad.Card(canvas,23,112,9);}catch(NotSupportedException){refused=true;}C(refused,"rank glyph preflight");for(int i=0;i<canvas.Length;i++)C(canvas[i]==before[i],"invalid glyph atomically leaves fullcanvas");
 screen.Card(canvas,23,112,52); // Back never requests rank glyphs.
 refused=false;try{screen.Card(canvas,77,112,0);}catch(ArgumentException){refused=true;}C(refused,"unclosed clipping refuses");
 var runtime=new Sea2.Prototype.JohnRow5GameData(resources);runtime.ToggleDiceSentinel();C(runtime.DiceSentinelWord==1,"FF source data01A4 toggled");var nextScreen=new Sea2.Prototype.JohnRow5BlackjackScreen(resources,text,Glyph,runtime);byte[] originalCanvas=new byte[307200],mutatedCanvas=new byte[307200];screen.Card(originalCanvas,23,112,0);nextScreen.Card(mutatedCanvas,23,112,0);int differences=0;for(int i=0;i<307200;i++){bool changed=i==(40+112+(0x1a4/16))*640+23*8+8*((0x1a4/4)%4)+7;C(mutatedCanvas[i]==(changed?(byte)(originalCanvas[i]^1):originalCanvas[i]),"FF mutable buffer affects exact card0 rawplane pixel");if(mutatedCanvas[i]!=originalCanvas[i])differences++;}C(differences==1,"one plane0-bit0 changed after FF");runtime.ToggleDiceSentinel();C(runtime.DiceSentinelWord==0&&resources.GameData[0x1a4]==0,"nextFF restores buffer source remains immutable");
 return "PASS source0104 all52 faces+back/000003CA mode0 FOURopaqueplanes/original85B rankformats/01-noop/fullcanvas measured="+checks+" assertions/invalidglyph atomic; synthetic ASCII compatibility NOT ROM or round/Player";
 }
}
'@
Add-Type -TypeDefinition $source
[BlackjackScreenCheck]::Run()
