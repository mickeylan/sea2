using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Bounded source type4 TABLE: actual one-candidate John state, no index-to-ship shortcut.
    public sealed class JohnShipTableScreen
    {
        readonly JohnShipTableFrame frame;readonly byte[] title,knownName;
        readonly Dictionary<int,byte[]> font=new Dictionary<int,byte[]>();
        bool open;int candidate;
        public JohnShipTableScreen(byte[] ui,byte[] bank)
        {
            frame=new JohnShipTableFrame(ui);if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="b9e38d2a71f045212bc4326ffbbff7534c638dbd2f0d04d7c25deae2851297ae")throw new InvalidDataException("TABLE text identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {r.ReadBytes(8);int a=r.ReadUInt16(),b=r.ReadUInt16();title=r.ReadBytes(a);knownName=r.ReadBytes(b);int n=r.ReadUInt16();for(int i=0;i<n;i++)font.Add(r.ReadUInt16(),r.ReadBytes(28));}
        }
        void Text(byte[] c,byte[] raw,int x,int y,Dictionary<int,byte[]> ascii)
        {
            for(int i=0;i<raw.Length;)
            {
                int a=raw[i++];if(a<128){byte[] g=ascii[a];for(int yy=0;yy<16;yy++)for(int xx=0;xx<8;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[yy/2]>>(7-xx))&1)!=0?0:7);x+=8;}
                else{byte[] g=font[(a<<8)|raw[i++]];for(int yy=0;yy<14;yy++)for(int xx=0;xx<16;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[2*yy+xx/8]>>(7-xx%8))&1)!=0?0:7);x+=16;}
            }
        }
        public void Open(byte[] c,byte[] ds,Func<int,byte[]> verifiedRomGlyph)
        {
            if(open)throw new InvalidOperationException("TABLE already open");
            if(c==null||c.Length!=307200||ds==null||ds.Length!=65536)throw new ArgumentException("TABLE canvas/DS");
            if(verifiedRomGlyph==null)throw new NotSupportedException("Original ROM ASCII glyph owner required");
            int fleet=0x2e76+133*ds[0x12e2],count=0,ship=-1;
            for(int i=0;i<10;i++)if((ds[fleet+0x2b+9*i+8]&0x30)==0x10){ship=i;count++;}
            if(count!=1||(ds[0x538]|ds[0x539]<<8)!=ship)throw new NotSupportedException("Only actual source one-candidate list covered");
            int at=0x5892+22*ds[fleet+0x2b+9*ship+7];var name=new List<byte>();for(int i=0;i<20&&ds[at+i]!=0;i++)name.Add(ds[at+i]);
            if(name.Count!=knownName.Length)throw new NotSupportedException("Uncovered shipname glyph owner");for(int i=0;i<name.Count;i++)if(name[i]!=knownName[i])throw new NotSupportedException("Uncovered shipname glyph owner");
            int free=JohnPostedPurchase.Capacity(ds,ship)-JohnPostedPurchase.Occupied(ds,ship);
            var row=new List<byte>();for(int i=name.Count;i<15;i++)row.Add(32);row.AddRange(name);row.Add(32);row.AddRange(System.Text.Encoding.ASCII.GetBytes(free.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5)));row.AddRange(new byte[]{32,32,32});
            var ascii=new Dictionary<int,byte[]>();
            for(int i=0;i<row.Count;i++)
            {
                byte ch=row[i];if(ch>=128){i++;continue;} // PAT trail is not another ASCII character.
                if(!ascii.ContainsKey(ch)){byte[] g=verifiedRomGlyph(ch);if(g==null||g.Length!=8)throw new InvalidDataException("Original8x8 ROM glyph required");ascii.Add(ch,(byte[])g.Clone());}
            }
            // Frame.Open only after validation, so rejected name/ROM cannot destroy restore owner.
            frame.Open(c);Text(c,title,448,156,ascii);Text(c,row.ToArray(),424,184,ascii);
            for(int y=184;y<200;y++)for(int x=424;x<616;x++)c[y*640+x]^=7;
            candidate=ship;open=true;
        }
        // Generic TABLE poll RNG stays caller-owned. AX84 returns list index0,24524 then maps538.
        public bool Choose(byte[] c,int ascii,out int ship)
        {
            ship=-1;if(!open)return false;
            if(ascii!=13&&ascii!=27&&ascii!=48)return false;
            frame.Restore(c);open=false;if(ascii==13)ship=candidate;return true;
        }
    }
}
