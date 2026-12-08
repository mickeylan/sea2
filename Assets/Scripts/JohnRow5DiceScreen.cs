using System;
namespace Sea2.Prototype {
 // 2E09:0BEA ->0000:03CA mode0: width3 bytes,height24,FOUR opaque planes.
 public sealed class JohnRow5DiceScreen {
  readonly byte[] data;readonly JohnRow5DiceResources text;readonly Func<int,byte[]> ascii;
  public JohnPostedQuoteCursor Cursor {get;private set;}public byte Foreground {get;private set;}public byte Background {get;private set;}
  public JohnRow5DiceScreen(JohnFacility1Row5Resources source,JohnRow5DiceResources resources=null,Func<int,byte[]> asciiGlyph=null){if(source==null)throw new ArgumentNullException("source");data=source.GameData;text=resources;ascii=asciiGlyph;Foreground=0;Background=7;}
  // Bounded local adapter for the original B54B/B5A8 color controls; never strips arbitrary ESC globally.
  public void Text(byte[] canvas,byte[] raw,int x,int y,int left,int right,int step){
   if(canvas==null||canvas.Length!=307200||raw==null||text==null||ascii==null)throw new ArgumentException("Dice text owners");
   var clean=new System.Collections.Generic.List<byte>();var fg=new System.Collections.Generic.List<byte>();var bg=new System.Collections.Generic.List<byte>();byte f=Foreground,b=Background;
   for(int i=0;i<raw.Length;i++){
    int ch=raw[i];if(ch==27){if(i+2>=raw.Length||(raw[i+1]!=67&&raw[i+1]!=66)||raw[i+2]<48||raw[i+2]>55)throw new NotSupportedException("Scoped dice color control");if(raw[i+1]==67)f=(byte)(raw[i+2]-48);else b=(byte)(raw[i+2]-48);i+=2;continue;}
    if(ch==1)continue;clean.Add((byte)ch);if(ch==10)continue;fg.Add(f);bg.Add(b);if(ch>=129&&ch<=216){if(++i>=raw.Length)throw new ArgumentException("Incomplete dice lead");clean.Add(raw[i]);}
   }
   var cursor=new JohnPostedQuoteCursor(clean.ToArray(),step,left,right,x,y);byte[] next=(byte[])canvas.Clone();var cells=cursor.Cells;
   for(int i=0;i<cells.Length;i++){var cell=cells[i];bool wide=cell.WidthBytes==2;byte[] glyph=wide?text.Glyph(cell.Code):ascii(cell.Code);int height=wide?14:16,width=wide?16:8;if(glyph==null||glyph.Length!=(wide?28:8)||cell.XByte*8+width>640||cell.Y+40+height>480)throw new NotSupportedException("Dice text geometry/glyph");for(int yy=0;yy<height;yy++)for(int xx=0;xx<width;xx++){bool ink=wide?(glyph[yy*2+xx/8]&(128>>xx%8))!=0:(glyph[yy/2]&(128>>xx))!=0;next[(cell.Y+40+yy)*640+8*cell.XByte+xx]=ink?fg[i]:bg[i];}}
   Array.Copy(next,canvas,next.Length);Cursor=cursor;Foreground=f;Background=b;
  }
  public void Die(byte[] canvas,int xByte,int logicalY,int rawFace){
   if(canvas==null||canvas.Length!=307200||xByte<0||xByte>77||logicalY<0||logicalY>416||rawFace<0||rawFace>5)throw new ArgumentException("Source0BEA die rectangle/face");
   int group=0xf00+0x120*rawFace;
   for(int y=0;y<24;y++)for(int x=0;x<24;x++){int at=group+4*(3*y+x/8),color=0;for(int plane=0;plane<4;plane++)color|=((data[at+plane]>>(7-x%8))&1)<<plane;canvas[(logicalY+40+y)*640+xByte*8+x]=(byte)color;}
  }
 }
}
