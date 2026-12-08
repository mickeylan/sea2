using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Current source21 firstgood market52/comment19/character69portrait31 only.
    //147AB wait has no rand100. Broader9076 roster resolution remains caller-owned.
    public sealed class JohnMarketComment
    {
        readonly byte[] ui,raw,face;readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();byte[] saved;
        readonly Dictionary<int,byte[]> comments=new Dictionary<int,byte[]>();
        public int Message { get; private set; }
        public bool Waiting { get { return saved!=null; } }
        static void Check(byte[] b,string sha)
        {if(b==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=sha)throw new InvalidDataException("Market comment identity");}
        public JohnMarketComment(byte[] primitives,byte[] bank)
        {
            Check(primitives,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");Check(bank,"98f464f6c9a22adaaee28da14f65e34732a75f45dcdaa331e1a9d32cd65409ee");ui=(byte[])primitives.Clone();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {r.ReadBytes(8);raw=r.ReadBytes(r.ReadUInt16());face=r.ReadBytes(5120);int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));}
        }
        public void LoadMarketVariants(byte[] bank)
        {
            if(Waiting)throw new InvalidOperationException("Close comment before loading variants");
            Check(bank,"64252bdf14918de7ac8cd52054d7413e3030d6e32323ed27c284aa9fb692a7a1");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                r.ReadBytes(8);int count=r.ReadUInt16();
                for(int i=0;i<count;i++){int id=r.ReadUInt16();comments[id]=r.ReadBytes(r.ReadUInt16());}
                int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
            }
        }
        public void OpenMarketFromRoster(byte[] c,byte[] state,int market)
        {
            if(market<0||market>255)throw new ArgumentOutOfRangeException("market");
            int id=market<=40?0x17:market<=60?0x19:0x18;
            byte[] text;if(!comments.TryGetValue(id,out text))throw new NotSupportedException("Load verified market variants first");
            DrawComment(c,text,JohnTradeSpeaker.Select(state));Message=id;
        }
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {for(int yy=0;yy<h;yy++)for(int xx=0;xx<w*8;xx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;c[(y+yy)*640+x+xx]=(byte)color;}}
        // State-derived admission: never inject69 as the selection result.
        public void OpenFromRoster(byte[] c,byte[] state,int market)
        {
            OpenCurrentComment19(c,market,JohnTradeSpeaker.Select(state));
        }
        public void OpenCurrentComment19(byte[] c,int market,int speaker)
        {
            if(market<=40||market>60)throw new NotSupportedException("Use verified market variants for other messages");
            DrawComment(c,raw,speaker);Message=0x19;
        }
        void DrawComment(byte[] c,byte[] text,int speaker)
        {
            if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");if(Waiting)throw new InvalidOperationException("Comment already open");
            if(speaker!=69)throw new NotSupportedException("Only verified speaker69 portrait covered");
            saved=new byte[312*144];for(int y=0;y<144;y++)Array.Copy(c,(232+y)*640+160,saved,y*312,312);
            Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);
            Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);
            for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;
            Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);
            for(int y=0;y<80;y++)for(int x=0;x<64;x++){int at=(248+y)*640+176+x;c[at]=(byte)((c[at]&8)|face[y*64+x]);}
            for(int i=0;i<text.Length;i+=2)
            {byte[] g=glyphs[text[i]*256+text[i+1]];for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(248+y)*640+248+8*i+x]=(byte)(((g[y*2+x/8]>>(7-x%8))&1)!=0?0:7);}
        }
        public bool CompleteWait(byte[] c,int ascii)
        {
            if(!Waiting||(ascii!=13&&ascii!=27&&ascii!=48))return false;
            if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");
            for(int y=0;y<144;y++)Array.Copy(saved,y*312,c,(232+y)*640+160,312);saved=null;return true;
        }
    }
}
