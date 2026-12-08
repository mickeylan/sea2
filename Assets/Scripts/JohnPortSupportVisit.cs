using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Globalization;
using System.Text;
namespace Sea2.Prototype
{
    // MENU4 row1 / 1FD9:8EC3: display only, 490B wait, immutable DS.
    // Capital-row admission belongs to the existing facility menu, never forced.
    public sealed class JohnPortSupportVisit
    {
        readonly byte[] before;
        public bool Finished {get;private set;}
        public JohnPortSupportVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,Func<byte,byte[]> ascii)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||ascii==null)throw new ArgumentException("Support display owners");
            byte[] bank=load("john-port-support.bytes"),grid=load("john-goods-grid.bytes");
            Hash(bank,"ad79433782cd6a2a5ef7d9da1def0e4b41c8acb91af07a3a0b5f934fb0ff14a4");Hash(grid,"34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50");
            var labels=new Dictionary<int,byte[]>();var glyphs=new Dictionary<int,byte[]>();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2PTSUP1"||r.ReadUInt16()!=4)throw new InvalidDataException("Support labels");
                for(int i=0;i<4;i++){int a=r.ReadUInt16();labels.Add(a,r.ReadBytes(r.ReadUInt16()));}
                if(r.ReadUInt16()!=6)throw new InvalidDataException("Support glyph count");
                for(int i=0;i<6;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Support tail");
            }
            if(Encoding.ASCII.GetString(labels[0xb0ba])!="%-14s %3d%%"||labels[0xb0c6].Length!=1||labels[0xb0c6][0]!=42)throw new InvalidDataException("Support source format");
            var countries=new JohnCountryInformationResources(load("john-country-information.bytes"));
            int port=ds[0xcae];if(port>=100)throw new NotSupportedException("Support original port domain");
            int descriptor=0x5f54+22*port,details=0x6a80+37*port,owner=ds[descriptor+0x15]&7;
            var texts=new List<byte[]>();var xs=new List<int>();var ys=new List<int>();
            texts.Add(labels[0xb0ac]);xs.Add(0x23*8);ys.Add(0x98+40);
            texts.Add(labels[0xb0b3]);xs.Add(0x2b*8);ys.Add(0x98+40);
            for(int i=0;i<6;i++)
            {
                var row=new List<byte>();byte[] name=countries.Country(i);row.AddRange(name);for(int j=name.Length;j<14;j++)row.Add(32);
                row.Add(32);row.AddRange(Encoding.ASCII.GetBytes(ds[details+8+i].ToString(CultureInfo.InvariantCulture).PadLeft(3)));row.Add(37);
                texts.Add(row.ToArray());xs.Add(0x15*8);ys.Add((11+i)*16+40);
                if(owner==i){texts.Add(labels[0xb0c6]);xs.Add(0x2d*8);ys.Add((11+i)*16+40);}
            }
            // Resolve every glyph before any painting; preserve original framing
            // and opaque byte-width text, no support percentage/owner mutation.
            var asciiGlyphs=new Dictionary<byte,byte[]>();
            foreach(byte[] raw in texts)for(int i=0;i<raw.Length;i++)
            {
                byte a=raw[i];if(a>=128){int code=a*256+raw[++i];if(!glyphs.ContainsKey(code))glyphs.Add(code,countries.Glyph(code));}
                else if(!asciiGlyphs.ContainsKey(a)){byte[] g=ascii(a);if(g==null||g.Length!=8)throw new NotSupportedException("Support ASCII "+a);asciiGlyphs.Add(a,(byte[])g.Clone());}
            }
            before=(byte[])canvas.Clone();byte[] c=(byte[])canvas.Clone();
            for(int y=0;y<152;y++)Array.Copy(grid,8+368*y,c,(176+y)*640+104,368);
            for(int row=0;row<texts.Count;row++)
            {
                byte[] raw=texts[row];int x=xs[row],y=ys[row];
                for(int i=0;i<raw.Length;i++)
                {
                    byte a=raw[i];bool wide=a>=128;byte[] g=wide?glyphs[a*256+raw[++i]]:asciiGlyphs[a];int w=wide?16:8,h=wide?14:16;
                    for(int yy=0;yy<h;yy++)for(int xx=0;xx<w;xx++)c[(y+yy)*640+x+xx]=(byte)((g[wide?2*yy+xx/8:yy/2]&(128>>(xx%8)))!=0?0:7);
                    x+=w;
                }
            }
            Array.Copy(c,canvas,c.Length);
        }
        static void Hash(byte[] b,string expected){if(b==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Support bank identity");}
        public bool Key(byte[] canvas,int key)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(Finished||key==0)return false;Array.Copy(before,canvas,before.Length);Finished=true;return true;
        }
    }
}
