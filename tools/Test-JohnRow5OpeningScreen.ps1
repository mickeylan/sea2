$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($name in @('JohnFacility1Row5Resources','JohnPostedQuoteCursor','JohnRow5OpeningScreen')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class Row5OpeningCheck {
 static long count;static byte[] ui;static void C(bool b,string m){count++;if(!b)throw new Exception(m);}
 static void Blit(byte[] c,int at,int xb,int y,int wb,int h){for(int j=0;j<h;j++)for(int i=0;i<wb*8;i++){int px=0;for(int p=0;p<4;p++)if((ui[at+4*(j&7)+p]&(128>>(i&7)))!=0)px|=1<<p;c[(40+y+j)*640+8*xb+i]=(byte)px;}}
 static void Solid(byte[] c,int xb,int y,int wb,int h,int color){for(int j=0;j<h;j++)for(int i=0;i<wb*8;i++)c[(40+y+j)*640+8*xb+i]=(byte)color;}
 static void Panel(byte[] c,int x,int y,int w,int h){Blit(c,0x2c20,x,y,1,8);Blit(c,0x2da0,x+1,y,w-2,8);Blit(c,0x2c40,x+w-1,y,1,8);Blit(c,0x2dc0,x,y+8,1,h-16);Solid(c,x+1,y+8,w-2,h-16,7);Blit(c,0x2de0,x+w-1,y+8,1,h-16);Blit(c,0x2c60,x,y+h-8,1,8);Blit(c,0x2e00,x+1,y+h-8,w-2,8);Blit(c,0x2c80,x+w-1,y+h-8,1,8);}
 static void Face(byte[] c,byte[] f,int x,int y){for(int j=0;j<80;j++)for(int i=0;i<64;i++)c[(40+y+j)*640+8*x+i]=f[j*64+i];}
 public static string Run(){ui=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes");var r=new Sea2.Prototype.JohnFacility1Row5Resources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-row5-resources.bytes"));var s=new Sea2.Prototype.JohnRow5OpeningScreen(ui,r);
 for(int seed=0;seed<4;seed++)for(int game=0;game<2;game++){
 byte[] c=new byte[307200],p=new byte[5120];byte[][] faces=new byte[game+1][];for(int i=0;i<c.Length;i++)c[i]=(byte)((i+seed)%16);for(int i=0;i<p.Length;i++)p[i]=(byte)((i*3+seed)%16);for(int a=0;a<faces.Length;a++){faces[a]=new byte[5120];for(int i=0;i<5120;i++)faces[a][i]=(byte)((i*7+a+seed)%16);}byte[] e=(byte[])c.Clone();
 if(game==0){Panel(e,21,8,38,168);Face(e,faces[0],23,20);Panel(e,21,224,38,168);Face(e,p,23,236);Solid(e,32,16,26,88,7);Solid(e,22,104,36,64,4);Solid(e,32,232,26,88,7);Solid(e,22,320,36,64,4);}else{Panel(e,2,0,38,128);Face(e,faces[0],4,16);Panel(e,40,128,38,128);Face(e,faces[1],68,144);Panel(e,2,256,58,144);Face(e,p,4,288);}
 int left=game==0?32:14,right=game==0?56:37,x=left,y=16;byte[] message=r.Message(game==0?0x3d3:0x3e9);for(int i=0;i<message.Length;i+=2){byte[] pat=r.Glyph(256*message[i]+message[i+1]);for(int j=0;j<14;j++)for(int k=0;k<16;k++)e[(40+y+j)*640+8*x+k]=(byte)((pat[2*j+k/8]&(128>>(k%8)))!=0?0:7);x+=2;if(x>right){x=left;y+=24;}}
 s.Draw(c,game,faces,p,24);C(s.Cursor.XByte==x&&s.Cursor.Y==y,"source prompt cursor");for(int i=0;i<c.Length;i++)C(c[i]==e[i],"independent fullcanvas original opcode sequence "+i);byte[] before=(byte[])c.Clone();p[5119]=16;bool bad=false;try{s.Draw(c,game,faces,p,24);}catch(ArgumentException){bad=true;}C(bad,"invalid portrait refused");for(int i=0;i<c.Length;i++)C(c[i]==before[i],"atomic portrait refusal");
 }
 return "PASS row5 initial opening 8 synthetic pictures/"+count+" independent fullcanvas assertions/source7358-style2-two-or-threepanels/00ABfills/pairedglyph3D3-3E9-cursor/invalidportrait-atomic; NOT RNG-business-confirmation-sourceDS-or-Player";
 }
}
'@
Add-Type -TypeDefinition $source
[Row5OpeningCheck]::Run()
