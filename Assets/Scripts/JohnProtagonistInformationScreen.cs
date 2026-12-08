using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // CD71/7358 render projection; caller retains MENU scratch/wait/map-redraw ownership.
    public sealed class JohnProtagonistInformationScreen
    {
        readonly byte[] ui;
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public byte Foreground {get;private set;}
        public byte Background {get;private set;}
        public byte Style {get;private set;}
        public JohnProtagonistInformationScreen(byte[] primitives)
        {
            if(primitives==null)throw new ArgumentNullException("primitives");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("7358 primitives identity");
            ui=(byte[])primitives.Clone();
        }
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {for(int yy=0;yy<h;yy++)for(int xx=0;xx<w;xx++){int p=0;for(int bit=0;bit<4;bit++)p|=((ui[at+4*(yy%8)+bit]>>(7-xx%8))&1)<<bit;c[(y+yy)*640+x+xx]=(byte)p;}}
        public void Draw(byte[] canvas,byte[] ds,byte[][] menu,byte[][] countries,int inheritedLineStep,Func<int,byte[]> pat,Func<byte,byte[]> ascii)
        {
            if(canvas==null||canvas.Length!=307200||pat==null||ascii==null)throw new ArgumentException("CD71 canvas/glyph owner");
            var runs=JohnProtagonistInformationText.Layout(ds,menu,countries);var c=(byte[])canvas.Clone();
            Tile(c,0x2c20,120,72,8,8);Tile(c,0x2ca0,128,72,232,8);Tile(c,0x2c40,360,72,8,8);
            Tile(c,0x2cc0,120,80,8,152);Tile(c,0x2ce0,360,80,8,152);
            for(int y=80;y<232;y++)for(int x=128;x<360;x++)c[y*640+x]=7;
            Tile(c,0x2c60,120,232,8,8);Tile(c,0x2d00,128,232,232,8);Tile(c,0x2c80,360,232,8,8);
            byte foreground=0,background=7,style=0;JohnPostedQuoteCursor cursor=null;
            foreach(var run in runs)
            {
                var clean=new List<byte>();var colors=new List<byte>();var papers=new List<byte>();byte[] raw=run.Raw;
                for(int i=0;i<raw.Length;i++)
                {
                    byte ch=raw[i];
                    if(ch==27)
                    {
                        if(i+2>=raw.Length||raw[i+2]<48||raw[i+2]>55)throw new NotSupportedException("CD71 ESC value");
                        int kind=raw[++i];byte value=(byte)(raw[++i]-48);
                        if(kind==67)foreground=ds[0xc2d6]==0?value:(byte)(value<4?0:value<7?4:7);
                        else if(kind==66)background=value;
                        else if(kind==70)style=value;
                        else throw new NotSupportedException("CD71 ESC kind");
                        continue;
                    }
                    clean.Add(ch);if(ch==10)continue;colors.Add(foreground);papers.Add(background);
                    if(ch>=129&&ch<=216){if(++i>=raw.Length)throw new ArgumentException("CD71 PAT lead");clean.Add(raw[i]);}
                }
                cursor=new JohnPostedQuoteCursor(clean.ToArray(),inheritedLineStep,16,44,run.XByte,run.Y);
                var cells=cursor.Cells;
                for(int i=0;i<cells.Length;i++)
                {
                    var cell=cells[i];bool wide=cell.WidthBytes==2;byte[] g=wide?pat(cell.Code):ascii((byte)cell.Code);
                    int height=wide?14:16,width=8*cell.WidthBytes;
                    if(g==null||g.Length!=(wide?28:8))throw new NotSupportedException("CD71 missing glyph");
                    if(cell.XByte>79||cell.XByte+cell.WidthBytes>80||cell.Y>399||cell.Y+height>400)continue;
                    for(int y=0;y<height;y++)for(int x=0;x<width;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)((g[wide?2*y+x/8:y/2]&(128>>x%8))!=0?colors[i]:papers[i]);
                }
            }
            // All future resources/geometry were resolved on a private canvas first.
            Array.Copy(c,canvas,c.Length);Cursor=cursor;Foreground=foreground;Background=background;Style=style;
        }
    }
}
