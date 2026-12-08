using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
 // Indexed initial 2E09:085D/00AB or1BD0/0B64/0AA9 picture projection only.
 // Caller owns portrait selection, shared RNG, DS cursor/scratch,47FC and rounds.
 public sealed class JohnRow5OpeningScreen
 {
  readonly byte[] ui;readonly JohnFacility1Row5Resources text;
  public JohnPostedQuoteCursor Cursor {get;private set;}
  public JohnRow5OpeningScreen(byte[] primitives,JohnFacility1Row5Resources resources)
  {
   if(primitives==null||resources==null)throw new ArgumentNullException();
   using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Row5 original frame identity");
   ui=(byte[])primitives.Clone();text=resources;
  }
  void Tile(byte[] c,int at,int x,int y,int width,int height){for(int j=0;j<height;j++)for(int i=0;i<width;i++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(j%8)+p]>>(7-i%8))&1)<<p;c[(y+j)*640+x+i]=(byte)color;}}
  void Fill(byte[] c,int xb,int logicalY,int wb,int height,byte color){for(int y=logicalY+40;y<logicalY+40+height;y++)for(int x=8*xb;x<8*(xb+wb);x++)c[y*640+x]=color;}
  void Frame(byte[] c,int xb,int logicalY,int wb,int height)
  {
   int x=8*xb,y=40+logicalY,w=8*wb;Tile(c,0x2c20,x,y,8,8);Tile(c,0x2da0,x+8,y,w-16,8);Tile(c,0x2c40,x+w-8,y,8,8);
   Tile(c,0x2dc0,x,y+8,8,height-16);Fill(c,xb+1,logicalY+8,wb-2,height-16,7);Tile(c,0x2de0,x+w-8,y+8,8,height-16);
   Tile(c,0x2c60,x,y+height-8,8,8);Tile(c,0x2e00,x+8,y+height-8,w-16,8);Tile(c,0x2c80,x+w-8,y+height-8,8,8);
  }
  static void Face(byte[] c,byte[] face,int xb,int logicalY)
  {
   if(face==null||face.Length!=5120)throw new ArgumentException("Original portrait64x80");foreach(byte p in face)if(p>15)throw new ArgumentException("Portrait palette");
   for(int y=0;y<80;y++)Array.Copy(face,64*y,c,(logicalY+40+y)*640+8*xb,64);
  }
  public void Draw(byte[] canvas,int game,byte[][] opponents,byte[] player,int lineStep)
  {
   if(canvas==null||canvas.Length!=307200||game<0||game>1||opponents==null||opponents.Length!=game+1)throw new ArgumentException("Row5 opening canvas/game/portraits");
   byte[] c=(byte[])canvas.Clone();
   if(game==0){Frame(c,21,8,38,168);Face(c,opponents[0],23,20);Frame(c,21,224,38,168);Face(c,player,23,236);
    Fill(c,32,16,26,88,7);Fill(c,22,104,36,64,4);Fill(c,32,232,26,88,7);Fill(c,22,320,36,64,4);
   }else{Frame(c,2,0,38,128);Face(c,opponents[0],4,16);Frame(c,40,128,38,128);Face(c,opponents[1],68,144);Frame(c,2,256,58,144);Face(c,player,4,288);}
   int left=game==0?32:14,right=game==0?56:37;var cursor=new JohnPostedQuoteCursor(text.Message(game==0?0x3d3:0x3e9),lineStep,left,right,left,16);
   foreach(var cell in cursor.Cells){if(cell.WidthBytes!=2||cell.XByte<left||cell.XByte+2>right+2||cell.Y<16||cell.Y+14>400)throw new NotSupportedException("Row5 original paired-glyph prompt domain");byte[] glyph=text.Glyph(cell.Code);
    for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((glyph[2*y+x/8]>>(7-x%8))&1)==0?7:0);
   }
   Cursor=cursor;Array.Copy(c,canvas,c.Length);
  }
 }
}
