using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Image24CEA+B6BC source400-line coords: GRAPH22 at104,136;
    // title200,144; cargo184,160+24r. Existing logical480 adapter adds40, NOT window pixels.
    // Logical original canvas only, never physical window/asset pixel hit testing.
    // Selection is supplied by4684 owner; no guessed mouse/keyboard navigation.
    public sealed class JohnSaleCargoScreen
    {
        readonly byte[] picture,header;
        readonly Dictionary<int,byte[]> names=new Dictionary<int,byte[]>(),font=new Dictionary<int,byte[]>();
        static void Hash(byte[] b,string sha){if(b==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=sha)throw new InvalidDataException("Sale source identity");}
        public JohnSaleCargoScreen(byte[] grid,byte[] sale)
        {
            Hash(grid,"34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50");
            Hash(sale,"6645fdb480bb29e920a59ff7689ad6d56e9faa5e4d804b58aefaddb3ffcf02cd");
            using(var r=new BinaryReader(new MemoryStream(grid,false)))
            {
                r.ReadBytes(8);picture=r.ReadBytes(368*152);int n=r.ReadUInt16();
                for(int i=0;i<n;i++){int id=r.ReadUInt16();byte[] raw=r.ReadBytes(r.ReadUInt16());if(id<46)names.Add(id,raw);}
                n=r.ReadUInt16();for(int i=0;i<n;i++)font.Add(r.ReadUInt16(),r.ReadBytes(28));
            }
            using(var r=new BinaryReader(new MemoryStream(sale,false)))
            {
                r.ReadBytes(8);int a=r.ReadUInt16(),b=r.ReadUInt16();header=r.ReadBytes(a);
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(b))!="%10s   %5d %5d")throw new InvalidDataException("Sale format");
                int n=r.ReadUInt16();for(int i=0;i<n;i++)font[r.ReadUInt16()]=r.ReadBytes(28);
            }
        }
        byte[] Row(byte[] ds,int ship,int slot)
        {
            int at=0x52d4+30*ship;int good=ds[at+22+slot];byte[] name;
            if(!names.TryGetValue(good,out name))throw new NotSupportedException("Sale commodity glyphs not extracted: "+good);
            var row=new List<byte>();for(int i=name.Length;i<10;i++)row.Add(32);row.AddRange(name);
            row.AddRange(System.Text.Encoding.ASCII.GetBytes("   "+JohnCargoSale.QuantityMaximum(ds,ship,slot).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5)+" "+unchecked((short)JohnCargoSale.Price(ds,good)).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5)));
            return row.ToArray();
        }
        void Text(byte[] c,byte[] raw,int x,int y,Dictionary<int,byte[]> ascii)
        {
            int fg=0,bg=7;
            for(int i=0;i<raw.Length;)
            {
                int a=raw[i++];if(a==27){int kind=raw[i++],color=raw[i++]-48;if(kind==67)fg=color;else if(kind==66)bg=color;else throw new NotSupportedException("Source ESC");continue;}
                if(a<128){byte[] g=ascii[a];for(int yy=0;yy<16;yy++)for(int xx=0;xx<8;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[yy/2]>>(7-xx))&1)!=0?fg:bg);x+=8;}
                else{byte[] g=font[(a<<8)|raw[i++]];for(int yy=0;yy<14;yy++)for(int xx=0;xx<16;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[2*yy+xx/8]>>(7-xx%8))&1)!=0?fg:bg);x+=16;}
            }
        }
        public void Draw(byte[] canvas,byte[] ds,int ship,int selection,Func<int,byte[]> asciiProvider)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Logical canvas640x480");
            int[] slots=JohnCargoSale.VisibleCargoSlots(ds,ship);
            if(selection<0||selection>=slots.Length)throw new ArgumentOutOfRangeException("selection");
            if(asciiProvider==null)throw new NotSupportedException("Explicit original ROM or authorized Windows default compatibility ASCII required");
            var glyphs=new Dictionary<int,byte[]>();foreach(int ch in new[]{32,45,48,49,50,51,52,53,54,55,56,57}){byte[] g=asciiProvider(ch);if(g==null||g.Length!=8)throw new InvalidDataException("ASCII8rows");glyphs.Add(ch,(byte[])g.Clone());}
            var rows=new byte[slots.Length][];for(int i=0;i<slots.Length;i++)rows[i]=Row(ds,ship,slots[i]);
            var c=(byte[])canvas.Clone();for(int y=0;y<152;y++)Array.Copy(picture,368*y,c,(176+y)*640+104,368);
            Text(c,header,200,184,glyphs);for(int i=0;i<rows.Length;i++)Text(c,rows[i],184,200+24*i,glyphs);
            for(int y=200+24*selection;y<216+24*selection;y++)for(int x=184;x<376;x++)c[y*640+x]^=7;
            Array.Copy(c,canvas,307200);
        }
    }
}
