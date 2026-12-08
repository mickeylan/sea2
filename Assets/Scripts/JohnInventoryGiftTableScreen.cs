using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // TABLE8D: DS112A=(60,112,16,10,0). Only <=10 visible source rows admitted.
    // Caller owns DS538 mapping, polling RNG and final796D waits.
    public sealed class JohnInventoryGiftTableScreen
    {
        readonly byte[] ui;readonly JohnInventoryGiftResources text;
        byte[] saved;int count;bool closing;
        public bool IsOpen {get{return saved!=null;}}
        public int Selection {get;private set;}
        public JohnInventoryGiftTableScreen(byte[] primitives,JohnInventoryGiftResources resources)
        {
            if(primitives==null||resources==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Inventory TABLE primitives identity");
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
                byte a=raw[i];if(a==32){x+=8;continue;}
                if(a<0x81||a>0xd8||i+1>=raw.Length)throw new NotSupportedException("Inventory TABLE name domain");
                byte[] g=text.Glyph(a*256+raw[++i]);
                for(int yy=0;yy<14;yy++)for(int xx=0;xx<16;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[2*yy+xx/8]>>(7-xx%8))&1)==0?7:0);x+=16;
            }
        }
        void Highlight(byte[] c,int row){for(int y=184+16*row;y<200+16*row;y++)for(int x=488;x<616;x++)c[y*640+x]^=7;}
        public void Open(byte[] canvas,byte[] ds,int[] ids,int retainedA162,int retained8A25)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Inventory TABLE snapshot owned");
            if(retainedA162!=0||(retained8A25&0xf0)!=0)throw new NotSupportedException("Unclosed inventory TABLE highlight mode");
            if(ids==null||ids.Length<1||ids.Length>10)throw new NotSupportedException("Inventory TABLE requires recovered <=10 visible rows");
            foreach(int id in ids){text.ValidateItem(ds,id);if((ds[0x8248+20*id+19]&16)!=0)throw new NotSupportedException("Inventory TABLE equipped-star prefix not yet rendered");}
            byte[] c=(byte[])canvas.Clone();for(int y=152;y<352;y++)for(int x=480;x<640;x++)c[y*640+x]=7;
            Tile(c,0x39a0,60,112,1,8);for(int i=0;i<18;i++)Tile(c,0x39c0,61+i,112,1,8);Tile(c,0x39e0,79,112,1,8);
            for(int i=0;i<23;i++)Tile(c,0x3a00,60,120+8*i,1,8);Tile(c,0x3a20,79,120,1,8);
            Tile(c,0x3a40,60,128,1,8);for(int i=0;i<18;i++)Tile(c,0x3a60,61+i,128,1,8);Tile(c,0x3a80,79,128,1,8);
            Tile(c,0x3aa0,60,136,1,8);for(int i=0;i<16;i++)Tile(c,0x3ac0,61+i,136,1,8);Tile(c,0x3ae0,77,136,1,8);
            for(int i=0;i<20;i++)Tile(c,0x3b00,77,144+8*i,1,8);
            Tile(c,0x3b20,60,304,1,8);for(int i=0;i<16;i++)Tile(c,0x3a60,61+i,304,1,8);Tile(c,0x3b40,77,304,1,8);
            for(int i=0;i<18;i++)Tile(c,0x3b60,78,152+8*i,1,8);for(int i=0;i<18;i++)Tile(c,0x3b80,79,152+8*i,1,8);
            Tile(c,0x3ba0,78,136,2,16);Tile(c,0x3c20,78,296,2,16);
            for(int y=193;y<=334;y++)for(int x=629;x<=634;x++)c[y*640+x]=7;
            byte[] title=text.Text(0);Label(c,title,8*(60+(18-title.Length+2)/2),156);
            // FEA4DC8 prints DSA1D1 space before the current item name, returning name length+1.
            for(int i=0;i<ids.Length;i++)Label(c,text.Text(1),496,184+16*i);
            Highlight(c,0);saved=(byte[])canvas.Clone();count=ids.Length;Selection=0;closing=false;Array.Copy(c,canvas,c.Length);
        }
        public bool Key(byte[] c,int key,out int row)
        {
            Canvas(c);row=-1;if(!IsOpen||closing)return false;
            if(key==13||key==27||key==48){row=key==13?Selection:65535;Highlight(c,Selection);closing=true;return true;}
            int next=Selection;if(key==30||key==56||key==29||key==52)next=Math.Max(0,next-1);
            else if(key==31||key==50||key==28||key==54)next=Math.Min(count-1,next+1);else return false;
            if(next!=Selection){Highlight(c,Selection);Selection=next;Highlight(c,Selection);}return true;
        }
        public byte[] RestoredTarget(byte[] visible)
        {
            Canvas(visible);if(!IsOpen)throw new InvalidOperationException("Inventory TABLE snapshot not owned");
            byte[] target=(byte[])visible.Clone();for(int y=152;y<352;y++)Array.Copy(saved,y*640+480,target,y*640+480,160);return target;
        }
        public void CompleteRestore(){if(!IsOpen)throw new InvalidOperationException("Inventory TABLE snapshot not owned");saved=null;count=0;Selection=0;closing=false;}
    }
}
