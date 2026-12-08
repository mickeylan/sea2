$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Text;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($n in @('JohnGeneratedPortraits','JohnDrinkResources','JohnPostedQuoteCursor','JohnDrinkDialogue')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class DrinkDialogueCheck {
 static int checks;static Dictionary<int,byte[]> pats=new Dictionary<int,byte[]>();
 static void C(bool b,string why){checks++;if(!b)throw new Exception(why);}
 static byte[] Font(byte ch){byte[] b=new byte[8];for(int i=0;i<8;i++)b[i]=(byte)(ch+i*11);return b;}
 static byte[] Face(ushort face,int s){int[] sizes={792,1128,432,576,456},d={0,792,504,696,1080},sel={face&7,(face>>3)&7,(face>>8)&7,(face>>6)&3,(face>>11)&7};byte[] p=new byte[1920];for(int c=0;c<5;c++){byte[] b=File.ReadAllBytes("Builds/PortEntryEvidence/GeneratedPortraitComponents/s"+s+"-c"+c+"-i"+sel[c]+".bin");for(int i=0;i<sizes[c];i++)p[d[c]+i]=(byte)(c<2?b[i]:p[d[c]+i]|b[i]);}byte[] pix=new byte[5120];for(int cell=0;cell<640;cell++)for(int plane=0;plane<3;plane++)for(int bit=0;bit<8;bit++)if((p[3*cell+plane]&(128>>bit))!=0)pix[8*cell+bit]|=(byte)(1<<plane);return pix;}
 static void Tile(byte[] c,byte[] ui,int at,int x,int y,int width,int height){for(int yy=0;yy<height;yy++)for(int xx=0;xx<width;xx++){int v=0;for(int p=0;p<4;p++)v|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;c[(y+yy)*640+x+xx]=(byte)v;}}
 static void Frame(byte[] c,byte[] ui){Tile(c,ui,0x2c20,160,232,8,8);Tile(c,ui,0x2ca0,168,232,296,8);Tile(c,ui,0x2c40,464,232,8,8);Tile(c,ui,0x2cc0,160,240,8,128);Tile(c,ui,0x2ce0,464,240,8,128);Tile(c,ui,0x2c60,160,368,8,8);Tile(c,ui,0x2d00,168,368,296,8);Tile(c,ui,0x2c80,464,368,8,8);for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;}
 static void Print(byte[] c,byte[] raw){int col=31,row=208;for(int i=0;i<raw.Length;i++){if(raw[i]==10){if(col!=31){col=31;row+=24;}continue;}bool wide=raw[i]>=129&&raw[i]<=216;int code=wide?(raw[i]<<8)|raw[++i]:raw[i];byte[] g=wide?pats[code]:Font((byte)code);for(int y=0;y<(wide?14:16);y++)for(int x=0;x<(wide?16:8);x++)c[(row+40+y)*640+8*col+x]=(byte)(((g[wide?2*y+x/8:y/2]>>(7-x%8))&1)!=0?0:7);col+=wide?2:1;if(col>56){col=31;row+=24;}}}
 static void Equal(byte[] a,byte[] b,string why){C(a.Length==b.Length,why+"size");for(int i=0;i<a.Length;i++)C(a[i]==b[i],why+"/"+i);}
 public static void Run(){byte[] bank=File.ReadAllBytes("Builds/PortEntryEvidence/DrinkResources/drink-resources.bytes"),ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var text=new Sea2.Prototype.JohnDrinkResources(bank);var faces=new Sea2.Prototype.JohnGeneratedPortraits(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-generated-portraits.bytes"));using(var r=new BinaryReader(new MemoryStream(bank))){r.ReadBytes(8);int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadByte();r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}n=r.ReadUInt16();for(int i=0;i<n;i++)pats.Add(r.ReadUInt16(),r.ReadBytes(28));}
 byte[] intro=text.Message(0x24);var next=new List<byte>(text.Message(0x25));next.AddRange(new byte[]{0x9f,0x4d,88,0x96,0x47,0x92,0xb7,0x92,0xa6,0x81,0x34}); // actual28 with explicitly syntheticASCII %s=X
 for(int s=0;s<7;s++){
  ushort face=(ushort)(0xc000|((s*2321)&0x3ffe));var screen=new Sea2.Prototype.JohnDrinkDialogue(ui,faces,text,Font);byte[] canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)((i*7+s)&15);byte[] initial=(byte[])canvas.Clone(),expected=(byte[])canvas.Clone();Frame(expected,ui);byte[] portrait=Face(face,s);for(int y=0;y<80;y++)for(int x=0;x<64;x++)expected[(248+y)*640+176+x]=portrait[64*y+x];Print(expected,intro);
  screen.Open(canvas,face,s,intro,24);C(screen.IsOpen,"snapshot");Equal(canvas,expected,"7E15frame-face-intro");
  byte[] before=(byte[])canvas.Clone();bool refused=false;try{screen.Replace(canvas,new byte[]{27},24);}catch(NotSupportedException){refused=true;}C(refused,"badcontrol");Equal(canvas,before,"atomic badreplace");
  for(int y=248;y<360;y++)for(int x=248;x<464;x++)expected[y*640+x]=7;Print(expected,next.ToArray());screen.Replace(canvas,next.ToArray(),24);Equal(canvas,expected,"7F6Etextonly");
  // Outside snapshot may change while open: final796D target must retain it.
  canvas[0]^=3;initial[0]=canvas[0];Equal(screen.RestoredTarget(canvas),initial,"finaltarget144");screen.CompleteRestore();C(!screen.IsOpen,"released");
  foreach(int badstyle in new[]{-1,7}){before=(byte[])canvas.Clone();refused=false;try{screen.Open(canvas,face,badstyle,intro,24);}catch(NotSupportedException){refused=true;}C(refused&&!screen.IsOpen,"atomicstyle");Equal(canvas,before,"style unchanged");}
  before=(byte[])canvas.Clone();refused=false;try{screen.Open(canvas,face,s,new byte[]{27},24);}catch(NotSupportedException){refused=true;}C(refused&&!screen.IsOpen,"atomicbadopen");Equal(canvas,before,"open unchanged");
 }
 Console.WriteLine("PASS drinklower7E15 seven generated styles/"+checks+" assertions/independent raw fivecomponents+fullcanvas-frame-intro24/7F6E25+formatted28/target144/no-shadow-outside-preserved/atomicstyle-control-refusals; synthetic ASCII NOT ROM; not connecteddrink/payment/Player");
 }
}
'@
Add-Type -TypeDefinition $source
[DrinkDialogueCheck]::Run()
