using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Source21 port0 grid. ASCII requires an explicitly supplied original ROM glyph owner.
    // Null/invalid provider refuses BEFORE changing VRAM; tests may use marked synthetic glyphs.
    public sealed class JohnGoodsScreen
    {
        readonly byte[] picture,ui;readonly Dictionary<int,byte[]> texts=new Dictionary<int,byte[]>(),font=new Dictionary<int,byte[]>();
        static void Hash(byte[] b,string sha)
        {if(b==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=sha)throw new InvalidDataException("Goods source identity.");}
        public JohnGoodsScreen(byte[] bank,byte[] frame)
        {
            Hash(bank,"34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50");Hash(frame,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");ui=(byte[])frame.Clone();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JGRD21")throw new InvalidDataException("Grid header.");
                picture=r.ReadBytes(368*152);int n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16();texts.Add(id,r.ReadBytes(r.ReadUInt16()));}
                n=r.ReadUInt16();for(int i=0;i<n;i++)font.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Grid trailing bytes.");
            }
        }
        void Tile(byte[] c,int at,int x,int y,int width,int height)
        {for(int j=0;j<height;j++)for(int i=0;i<width*8;i++){int col=0;for(int p=0;p<4;p++)col|=((ui[at+4*(j%8)+p]>>(7-i%8))&1)<<p;c[(y+j)*640+x+i]=(byte)col;}}
        void Text(byte[] c,byte[] raw,int x,int y,Dictionary<int,byte[]> ascii,bool wrap)
        {
            int start=x,fg=0,bg=7;
            for(int i=0;i<raw.Length;)
            {
                int a=raw[i++];if(a==27){int kind=raw[i++],color=raw[i++]-48;if(kind==67)fg=color;else if(kind==66)bg=color;else throw new NotSupportedException("Grid ESC");continue;}
                if(a<128)
                {
                    byte[] g=ascii[a];for(int yy=0;yy<16;yy++)for(int xx=0;xx<8;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[yy/2]>>(7-xx))&1)!=0?fg:bg);x+=8;
                }
                else
                {
                    byte[] g=font[(a<<8)|raw[i++]];for(int yy=0;yy<14;yy++)for(int xx=0;xx<16;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[2*yy+xx/8]>>(7-xx%8))&1)!=0?fg:bg);x+=16;
                }
                if(wrap&&x>448){x=start;y+=24;}
            }
        }
        static byte[] Row(byte[] name,int price)
        {
            var r=new List<byte>();for(int i=name.Length;i<10;i++)r.Add(32);r.AddRange(name);r.Add(32);
            r.AddRange(System.Text.Encoding.ASCII.GetBytes(price.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5)));return r.ToArray();
        }
        public void Draw(byte[] canvas,JohnGoodsGrid grid,Func<int,byte[]> verifiedRomGlyph)
        {
            if(canvas==null||canvas.Length!=307200||grid==null)throw new ArgumentException("Grid canvas/owner");
            if(verifiedRomGlyph==null)throw new NotSupportedException("Original ROM ASCII glyph owner required; no substitute or invisible prices.");
            var ascii=new Dictionary<int,byte[]>();for(int ch=32;ch<=57;ch++)if(ch==32||ch>=48){byte[] g=verifiedRomGlyph(ch);if(g==null||g.Length!=8)throw new InvalidDataException("Original8x8 ROM glyph required.");ascii.Add(ch,(byte[])g.Clone());}
            if(grid.Count!=10)throw new NotSupportedException("Bounded current ten-item screen only.");
            var rows=new byte[grid.Count][];for(int i=0;i<rows.Length;i++)rows[i]=Row(texts[grid.Good(i)],grid.Price(i));
            // Stage all rendering: even an unsupported resource cannot half-publish a frame.
            byte[] c=(byte[])canvas.Clone();
            Tile(c,0x2c20,240,8,1,8);Tile(c,0x2ca0,248,8,28,8);Tile(c,0x2c40,472,8,1,8);
            Tile(c,0x2cc0,240,16,1,112);Tile(c,0x2ce0,472,16,1,112);for(int y=16;y<128;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
            Tile(c,0x2c60,240,128,1,8);Tile(c,0x2d00,248,128,28,8);Tile(c,0x2c80,472,128,1,8);
            byte[] message=texts[0x105],local=texts[grid.Good(9)];var expanded=new List<byte>();
            for(int i=0;i<message.Length;i++){if(message[i]==37&&i+1<message.Length&&message[i+1]==115){expanded.AddRange(local);i++;}else expanded.Add(message[i]);}
            Text(c,expanded.ToArray(),256,16,ascii,true);
            for(int y=0;y<152;y++)Array.Copy(picture,y*368,c,(176+y)*640+104,368);
            for(int i=0;i<2;i++)Text(c,texts[0x200],144+192*i,184,ascii,false);
            for(int i=0;i<rows.Length;i++)Text(c,rows[i],grid.Left(i),grid.Top(i),ascii,false);
            int left=grid.Left(grid.Selection),top=grid.Top(grid.Selection);
            for(int y=top;y<top+16;y++)for(int x=left;x<left+128;x++)c[y*640+x]^=7;
            Array.Copy(c,canvas,c.Length);
        }
    }
}
