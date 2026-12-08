using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    public sealed class JohnStoryNameCell
    {
        public readonly string Text;public readonly int X,Y;
        public JohnStoryNameCell(string text,int x,int y){Text=text;X=x;Y=y;}
    }
    // C000 slot0: opens once, subsequent C000 clears text only; no background save/shadow.
    public sealed class JohnFirstStoryWindow
    {
        private readonly byte[] ui;
        private readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        private readonly List<JohnStoryNameCell> modernName=new List<JohnStoryNameCell>();
        public bool IsOpen { get; private set; }
        public int WaitX { get; private set; }
        public int WaitY { get; private set; }
        public JohnStoryNameCell[] ModernNameCells { get { return modernName.ToArray(); } }
        public JohnFirstStoryWindow(byte[] source,byte[] font)
        {
            Hash(source,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");
            Hash(font,"20f2559b91b29bbb3af28f9a13a6d9a76fb3d4438b5fe9eee613dc0389d52302");
            ui=(byte[])source.Clone();
            using(var r=new BinaryReader(new MemoryStream(font,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JGLY01")throw new InvalidDataException("Story glyph header.");
                int n=r.ReadUInt16();if(n!=52)throw new InvalidDataException("Story glyph count.");
                for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Story glyph trailing data.");
            }
        }
        private static void Hash(byte[] b,string sha)
        {
            if(b==null)throw new ArgumentNullException("resource");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=sha)throw new InvalidDataException("Story source identity.");
        }
        private void Tile(byte[] canvas,int at,int x,int y,int width,int height)
        {
            for(int row=0;row<height;row++)for(int col=0;col<width;col++)for(int bit=0;bit<8;bit++)
            {
                int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(row%8)+p]>>(7-bit))&1)<<p;
                canvas[(y+row)*640+x+8*col+bit]=(byte)color;
            }
        }
        public void ClearText(byte[] c)
        {
            if(c==null || c.Length!=307200)throw new ArgumentException("Story canvas.");
            for(int y=56;y<168;y++)for(int x=256;x<464;x++)c[y*640+x]=7;
            modernName.Clear();
        }
        public void Print(byte[] c,byte[] raw,string surname)
        {
            if(c==null || c.Length!=307200 || raw==null || surname==null)throw new ArgumentException("Story print input.");
            if(!IsOpen)
            {
                Tile(c,0x2c20,240,48,1,8);Tile(c,0x2ca0,248,48,28,8);Tile(c,0x2c40,472,48,1,8);
                Tile(c,0x2cc0,240,56,1,112);Tile(c,0x2ce0,472,56,1,112);
                for(int y=56;y<168;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
                Tile(c,0x2c60,240,168,1,8);Tile(c,0x2d00,248,168,28,8);Tile(c,0x2c80,472,168,1,8);
                IsOpen=true;
            }
            ClearText(c);
            var sequence=new List<int>();var custom=new Dictionary<int,string>();
            for(int i=0;i<raw.Length;)
            {
                if(raw[i]==36)
                {
                    if(i+1>=raw.Length || raw[i+1]!=115)throw new NotSupportedException("Only source$s is used on this first-visit path.");
                    i+=2;
                    if(surname=="\u6cd5\u96f7\u5c14" || surname=="\u6cd5\u96f7\u723e")sequence.AddRange(new[]{0x97cd,0xa474,0xa580});
                    else
                    {
                        var e=StringInfo.GetTextElementEnumerator(surname);
                        while(e.MoveNext()){custom.Add(sequence.Count,(string)e.Current);sequence.Add(-1);}
                    }
                }
                else
                {
                    if(i+1>=raw.Length || raw[i]<0x81)throw new NotSupportedException("Uncovered SNR character/control.");
                    sequence.Add((raw[i]<<8)|raw[i+1]);i+=2;
                }
            }
            int cursor=32,yText=56;
            for(int i=0;i<sequence.Count;i++)
            {
                int x=cursor*8;if(yText+14>168)throw new InvalidDataException("Story text exceeds first-visit region.");
                if(sequence[i]==-1)modernName.Add(new JohnStoryNameCell(custom[i],x,yText));
                else
                {
                    byte[] g=glyphs[sequence[i]];
                    for(int y=0;y<14;y++)for(int col=0;col<16;col++)c[(yText+y)*640+x+col]=(byte)(((g[y*2+col/8]>>(7-col%8))&1)==0?7:0);
                }
                cursor+=2;if(cursor>56){cursor=32;yText+=24;}
            }
            WaitX=44*8;WaitY=yText+(cursor!=32?24:0);
        }
        public void Finish(byte[] c)
        {
            if(!IsOpen)throw new InvalidOperationException("Story slot not open.");
            ClearText(c);IsOpen=false; // Outer facility caller redraws the city afterwards.
        }
    }
}
