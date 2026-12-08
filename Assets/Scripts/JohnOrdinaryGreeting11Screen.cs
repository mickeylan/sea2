using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Globalization;
namespace Sea2.Prototype
{
    // MAIN7EAC/7DAC/7FFC: byte-column X, logical scanline Y; single bank Y40.
    // Greeting11 has one explicit caller wait; 788F is a no-op for actor flags60.
    public sealed class JohnOrdinaryGreeting11Screen
    {
        readonly byte[] ui,picture,face,message;byte[] saved;
        readonly JohnTradeScreen decoration;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly List<JohnStoryNameCell> names=new List<JohnStoryNameCell>();
        public JohnStoryNameCell[] ModernNameCells {get{return names.ToArray();}}
        public bool Waiting {get{return saved!=null;}}
        public JohnOrdinaryGreeting11Screen(byte[] bank,byte[] frame,byte[] trade)
        {
            Hash(bank,"381f989ce047fd717a7d24c0ae7f679a9ff8c8df4d87ec31962d97bafff16fcb");
            Hash(frame,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");
            ui=(byte[])frame.Clone();decoration=new JohnTradeScreen(trade,frame);
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JOG11A")throw new InvalidDataException("Greeting11 header");
                picture=r.ReadBytes(15232);face=r.ReadBytes(5120);message=r.ReadBytes(r.ReadUInt16());
                int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Greeting11 trailing bytes");
            }
        }
        static void Hash(byte[] b,string sha){if(b==null)throw new ArgumentNullException();using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=sha)throw new InvalidDataException("Greeting11 identity");}
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {for(int dy=0;dy<h;dy++)for(int dx=0;dx<8*w;dx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+(dy%8)*4+p]>>(7-dx%8))&1)<<p;c[(y+dy)*640+x+dx]=(byte)color;}}
        void Glyph(byte[] c,int code,int x,int y)
        {byte[] g=glyphs[code];for(int dy=0;dy<14;dy++)for(int dx=0;dx<16;dx++)c[(y+dy)*640+x+dx]=(byte)(((g[2*dy+dx/8]>>(7-dx%8))&1)==0?7:0);}
        public void DrawFacility(byte[] c)
        {Canvas(c);decoration.DrawFacility(c);for(int y=0;y<112;y++)Array.Copy(picture,136*y,c,(56+y)*640+104,136);}
        public void Begin(byte[] canvas,string given)
        {
            Canvas(canvas);if(Waiting)throw new InvalidOperationException("Greeting already open");
            var c=(byte[])canvas.Clone();names.Clear();
            Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);
            Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);
            for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;
            Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);
            for(int y=0;y<80;y++)Array.Copy(face,y*64,c,(248+y)*640+176,64);
            int[] header={0x8162,0x93a5,0xab42,0x9be1,0x98de,0x8163};for(int i=0;i<header.Length;i++)Glyph(c,header[i],248+16*i,248);
            int xx=248,yy=272,arg=0;
            for(int i=0;i<message.Length-1;)
            {
                if(message[i]==10){xx=248;yy+=24;i++;continue;}
                if(message[i]==37)
                {
                    if(message[i+1]!=115)throw new InvalidDataException("Greeting format");i+=2;
                    if(arg++==0)
                    {
                        if(given=="约翰"||given=="約翰"){Glyph(c,0x99fb,xx,yy);xx+=16;Glyph(c,0xa994,xx,yy);xx+=16;}
                        else {var e=StringInfo.GetTextElementEnumerator(given);while(e.MoveNext()){names.Add(new JohnStoryNameCell((string)e.Current,xx,yy));xx+=16;if(xx>448){xx=248;yy+=24;}}}
                    }
                    else foreach(int code in new[]{0x9b97,0x96ea,0x9cd7}){Glyph(c,code,xx,yy);xx+=16;}
                }
                else {int code=(message[i]<<8)|message[i+1];i+=2;Glyph(c,code,xx,yy);xx+=16;}
                if(xx>448){xx=248;yy+=24;}
            }
            saved=(byte[])canvas.Clone();Array.Copy(c,canvas,c.Length);
        }
        public bool Complete(byte[] c,int key)
        {
            Canvas(c);if(!Waiting||(key!=13&&key!=27&&key!=48))return false;
            Array.Copy(saved,c,saved.Length);saved=null;names.Clear();return true;
        }
    }
}
