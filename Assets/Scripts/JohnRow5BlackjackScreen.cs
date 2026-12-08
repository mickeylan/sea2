using System;
namespace Sea2.Prototype {
 // 2E09:0104 ->0000:03CA/02A7 mode0(029D[0]=02D6): FOUR opaque planes.
 // It is not the nearby masked-three-plane03E1 routine.
 public sealed class JohnRow5BlackjackScreen {
  readonly byte[] data;readonly JohnRow5BlackjackResources source;readonly Func<int,byte[]> ascii;
  static readonly int[] rankPointers={0xb4f6,0xb4f8,0xb4fa,0xb4fc,0xb4fe,0xb500,0xb502,0xb504,0xb506,0xb508,0xb50b,0xb50d,0xb50f};
  public JohnRow5BlackjackScreen(JohnFacility1Row5Resources resources,JohnRow5BlackjackResources text,Func<int,byte[]> asciiGlyph,JohnRow5GameData retainedGameData=null){
   if(resources==null||text==null||asciiGlyph==null)throw new ArgumentNullException();data=retainedGameData==null?resources.GameData:retainedGameData.Snapshot;source=text;ascii=asciiGlyph;
   byte[] f=source.Format(0xb511),expected={27,67,48,1,27,66,55,1,37,115};if(f.Length!=expected.Length)throw new NotSupportedException("Blackjack rank format");for(int i=0;i<f.Length;i++)if(f[i]!=expected[i])throw new NotSupportedException("Blackjack rank controls");
  }
  public JohnPostedQuoteCursor Cursor {get;private set;}
  public static byte[] Format(byte[] raw,params int[] numbers){
   var b=new System.Collections.Generic.List<byte>();int arg=0;
   for(int i=0;i<raw.Length;i++){if(raw[i]!=37){b.Add(raw[i]);continue;}int width=0;if(++i==raw.Length)throw new ArgumentException("Format end");while(raw[i]>=48&&raw[i]<=57){width=width*10+raw[i++]-48;}if(raw[i]==108)i++;if(raw[i]!=100||arg>=numbers.Length)throw new NotSupportedException("Blackjack only original numeric formats");b.AddRange(System.Text.Encoding.ASCII.GetBytes(numbers[arg++].ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(width)));}
   if(arg!=numbers.Length)throw new ArgumentException("Unused blackjack argument");return b.ToArray();
  }
  public void Text(byte[] canvas,byte[] raw,int x,int y,int left,int right,int step){
   if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas");var cursor=new JohnPostedQuoteCursor(raw,step,left,right,x,y);byte[] c=(byte[])canvas.Clone();
   foreach(var cell in cursor.Cells){bool wide=cell.WidthBytes==2;byte[] g=wide?source.Glyph(cell.Code):ascii(cell.Code);if(g==null||g.Length!=(wide?28:8)||cell.XByte*8+(wide?16:8)>640||cell.Y+40+16>480)throw new NotSupportedException("Blackjack bounded text glyphs");for(int yy=0;yy<(wide?14:16);yy++)for(int xx=0;xx<(wide?16:8);xx++){bool ink=wide?(g[yy*2+xx/8]&(128>>xx%8))!=0:(g[yy/2]&(128>>xx))!=0;c[(cell.Y+40+yy)*640+cell.XByte*8+xx]=(byte)(ink?0:7);}}
   Array.Copy(c,canvas,c.Length);Cursor=cursor;
  }
  public static void Fill(byte[] c,int xb,int y,int wb,int h,byte color){for(int yy=y+40;yy<y+40+h;yy++)for(int x=8*xb;x<8*(xb+wb);x++)c[yy*640+x]=color;}
  public static void ClearPanels(byte[] c){Fill(c,32,16,26,88,7);Fill(c,22,104,36,64,4);Fill(c,32,232,26,88,7);Fill(c,22,320,36,64,4);}
  public void Card(byte[] canvas,int xByte,int logicalY,int card){
   if(canvas==null||canvas.Length!=307200||xByte<0||xByte>76||logicalY<0||logicalY>392||card<0||card>52)throw new ArgumentException("Source0104 card rectangle");
   byte[] rank=card==52?new byte[0]:source.Format(rankPointers[card%13]);var glyphs=new byte[rank.Length][];
   for(int i=0;i<rank.Length;i++){glyphs[i]=ascii(rank[i]);if(glyphs[i]==null||glyphs[i].Length!=8)throw new NotSupportedException("Blackjack ASCII8x8 compatibility glyph");}
   byte[] next=(byte[])canvas.Clone();int at=768*(card/13);
   for(int y=0;y<48;y++)for(int x=0;x<32;x++){int b=at+4*(y*4+x/8),color=0;for(int p=0;p<4;p++)color|=((data[b+p]>>(7-x%8))&1)<<p;next[(logicalY+40+y)*640+8*xByte+x]=(byte)color;}
   // B511 establishes opaque foreground0/background7. Normal control01 is a no-op
   // (49E4->4988->499B), not an ASCII glyph or implicit cursor advance.
   for(int i=0;i<rank.Length;i++)for(int y=0;y<16;y++)for(int x=0;x<8;x++)next[(logicalY+40+y)*640+8*(xByte+i)+x]=(byte)(((glyphs[i][y/2]>>(7-x))&1)==0?7:0);
   Array.Copy(next,canvas,next.Length);
  }
 }
}
