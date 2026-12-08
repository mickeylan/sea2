using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // FEA4FFB/4F47/33D8 TABLE6 projection. NOT TABLE4 ship selector.
    // Caller retains roster/538, shared5A24 poll RNG and796D restoration owner.
    public sealed class JohnPortChatTableScreen
    {
        readonly byte[] ui;readonly JohnPortChatResources text;
        readonly Func<int,byte[]> extraRow,extraGlyph;
        public JohnPortChatTableScreen(byte[] primitives,JohnPortChatResources resources,Func<int,byte[]> row,Func<int,byte[]> glyph):this(primitives,resources){extraRow=row;extraGlyph=glyph;}
        byte[] Row(int actor){return extraRow==null?text.TableRow(actor):extraRow(actor);}
        byte[] Glyph(int code){if(extraGlyph!=null)return extraGlyph(code);return text.Glyph(code);}
        byte[] saved;int count;
        public int Selection {get;private set;}
        public bool IsOpen {get{return saved!=null;}}
        public JohnPortChatTableScreen(byte[] primitives,JohnPortChatResources resources)
        {
            if(primitives==null||resources==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-", "").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("TABLE6 primitives identity");
            ui=(byte[])primitives.Clone();text=resources;
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int xb,int ly,int w,int h)
        {
            for(int y=0;y<h;y++)for(int x=0;x<8*w;x++){
                int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(y*w+x/8)+p]>>(7-x%8))&1)<<p;
                c[(ly+40+y)*640+8*xb+x]=(byte)color;
            }
        }
        void Label(byte[] c,byte[] raw,int x,int y)
        {
            for(int i=0;i<raw.Length;i++){
                if(raw[i]==32)continue;
                if(raw[i]<129||i+1>=raw.Length)throw new NotSupportedException("Unclosed TABLE6 text controls");
                int offset=i;byte[] g=Glyph(raw[i]*256+raw[++i]);for(int dy=0;dy<14;dy++)for(int dx=0;dx<16;dx++)c[(y+dy)*640+x+8*offset+dx]=(byte)(((g[2*dy+dx/8]>>(7-dx%8))&1)==0?7:0);
            }
        }
        void Highlight(byte[] c,int row){for(int y=104+16*row;y<120+16*row;y++)for(int x=408;x<616;x++)c[y*640+x]^=7;}
        public void Open(byte[] canvas,int[] sourceActors,int retainedA162,int retained8A25)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("TABLE6 snapshot already owned");
            // Measured initial mode only. This is an implementation bound, not an original gate.
            if(retainedA162!=0||(retained8A25&0xf0)!=0)throw new NotSupportedException("Unclosed TABLE6 highlight mode");
            if(sourceActors==null||sourceActors.Length<1||sourceActors.Length>10)throw new NotSupportedException("Unclosed TABLE6 scrolling roster");
            var rows=new byte[sourceActors.Length][];for(int i=0;i<rows.Length;i++){rows[i]=Row(sourceActors[i]);if(rows[i].Length>26)throw new NotSupportedException("TABLE6 row width");}
            // Prevalidate every label into a private canvas before publishing snapshot/state.
            byte[] c=(byte[])canvas.Clone();for(int y=72;y<272;y++)for(int x=400;x<640;x++)c[y*640+x]=7;
            Tile(c,0x39a0,50,32,1,8);for(int i=0;i<28;i++)Tile(c,0x39c0,51+i,32,1,8);Tile(c,0x39e0,79,32,1,8);
            for(int i=0;i<23;i++)Tile(c,0x3a00,50,40+8*i,1,8);Tile(c,0x3a20,79,40,1,8);
            Tile(c,0x3a40,50,48,1,8);for(int i=0;i<28;i++)Tile(c,0x3a60,51+i,48,1,8);Tile(c,0x3a80,79,48,1,8);
            Tile(c,0x3aa0,50,56,1,8);for(int i=0;i<26;i++)Tile(c,0x3ac0,51+i,56,1,8);Tile(c,0x3ae0,77,56,1,8);
            for(int i=0;i<20;i++)Tile(c,0x3b00,77,64+8*i,1,8);
            Tile(c,0x3b20,50,224,1,8);for(int i=0;i<26;i++)Tile(c,0x3a60,51+i,224,1,8);Tile(c,0x3b40,77,224,1,8);
            for(int i=0;i<18;i++)Tile(c,0x3b60,78,72+8*i,1,8);for(int i=0;i<18;i++)Tile(c,0x3b80,79,72+8*i,1,8);
            Tile(c,0x3ba0,78,56,2,16);Tile(c,0x3c20,78,216,2,16);
            // BD90=73 logical, strip+40; inclusive source21E90 endpoints.
            for(int y=113;y<=254;y++)for(int x=629;x<=634;x++)c[y*640+x]=7;
            Label(c,text.TableTitle(),480,76);for(int i=0;i<rows.Length;i++)Label(c,rows[i],408,104+16*i);
            Highlight(c,0);saved=(byte[])canvas.Clone();count=rows.Length;Selection=0;Array.Copy(c,canvas,c.Length);
        }
        public bool Key(byte[] c,int key,out int result)
        {
            Canvas(c);result=-1;if(!IsOpen)return false;
            // Return row index only:86 bit40 clear. Caller maps word538 AFTER796D.
            if(key==13){result=Selection;return true;}if(key==27||key==48){result=65535;return true;}
            // 5AEB/5B07: with offset=maxOffset=0, Right/6 becomes2,
            // Left/4 becomes8 BEFORE the ordinary row-navigation dispatch.
            int next=Selection;if(key==30||key==56||key==29||key==52)next=Math.Max(0,next-1);
            else if(key==31||key==50||key==28||key==54)next=Math.Min(count-1,next+1);
            else return false;
            if(next!=Selection){Highlight(c,Selection);Selection=next;Highlight(c,Selection);}return true;
        }
        // Produces restored target ONLY; caller must use796D before callback/input release.
        public byte[] RestoredTarget(byte[] visible)
        {
            Canvas(visible);if(!IsOpen)throw new InvalidOperationException("TABLE6 snapshot not owned");
            byte[] target=(byte[])visible.Clone();for(int y=72;y<272;y++)Array.Copy(saved,y*640+400,target,y*640+400,240);return target;
        }
        public void CompleteRestore(){if(!IsOpen)throw new InvalidOperationException("TABLE6 snapshot not owned");saved=null;count=0;Selection=0;}
    }
}
