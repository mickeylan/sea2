using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // AX87 type7 only: DS10EE=(50,112,26,10,0), FEA4CBC row.
    // Caller owns FEA2DEA/DS538 mapping, rand100 polling and796D restore waits.
    public sealed class JohnCrewTableScreen
    {
        readonly byte[] ui;readonly JohnCrewResources text;
        byte[] saved;int count;bool closing;
        public bool IsOpen {get{return saved!=null;}}
        public int Selection {get;private set;}
        public JohnCrewTableScreen(byte[] primitives,JohnCrewResources resources)
        {
            if(primitives==null||resources==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Crew TABLE primitives identity");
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
        void Label(byte[] c,byte[] raw,int x,int y,Func<int,byte[]> pat,Func<byte,byte[]> ascii)
        {
            for(int i=0;i<raw.Length;i++){
                byte a=raw[i];if(a>=0x81&&a<=0xd8){
                    if(i+1>=raw.Length)throw new InvalidDataException("Crew TABLE text trail");
                    int code=a*256+raw[++i];byte[] g;
                    try{g=text.Glyph(code);}catch(NotSupportedException){if(pat==null)throw;g=pat(code);}
                    if(g==null||g.Length!=28)throw new NotSupportedException("Crew shipname PAT not covered");
                    for(int yy=0;yy<14;yy++)for(int xx=0;xx<16;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[2*yy+xx/8]>>(7-xx%8))&1)==0?7:0);x+=16;
                }else{
                    if(a==32){x+=8;continue;}
                    if(a<32||a>=127)throw new NotSupportedException("Crew descriptor single-byte domain not covered");
                    if(ascii==null)throw new NotSupportedException("Crew numeric ASCII owner required");byte[] g=ascii(a);
                    if(g==null||g.Length!=8)throw new NotSupportedException("Crew numeric ASCII not covered");
                    for(int yy=0;yy<16;yy++)for(int xx=0;xx<8;xx++)c[(y+yy)*640+x+xx]=(byte)(((g[yy/2]>>(7-xx))&1)==0?7:0);x+=8;
                }
            }
        }
        void Highlight(byte[] c,int row){for(int y=184+16*row;y<200+16*row;y++)for(int x=408;x<616;x++)c[y*640+x]^=7;}
        public void Open(byte[] canvas,byte[][] names,ushort[] crew,ushort[] capacity,int retainedA162,int retained8A25,Func<int,byte[]> namePat,Func<byte,byte[]> ascii)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Crew TABLE snapshot owned");
            if(retainedA162!=0||(retained8A25&0xf0)!=0)throw new NotSupportedException("Unclosed crew TABLE highlight mode");
            if(names==null||names.Length<1||names.Length>10||crew==null||capacity==null||crew.Length!=names.Length||capacity.Length!=names.Length)throw new ArgumentException("Crew TABLE active rows");
            byte[][] rows=new byte[names.Length][];for(int i=0;i<names.Length;i++)rows[i]=text.TableRow(names[i],crew[i],capacity[i]);
            // Private composition: uncovered names/glyphs never partially publish VRAM/snapshot.
            byte[] c=(byte[])canvas.Clone();for(int y=152;y<352;y++)for(int x=400;x<640;x++)c[y*640+x]=7;
            Tile(c,0x39a0,50,112,1,8);for(int i=0;i<28;i++)Tile(c,0x39c0,51+i,112,1,8);Tile(c,0x39e0,79,112,1,8);
            for(int i=0;i<23;i++)Tile(c,0x3a00,50,120+8*i,1,8);Tile(c,0x3a20,79,120,1,8);
            Tile(c,0x3a40,50,128,1,8);for(int i=0;i<28;i++)Tile(c,0x3a60,51+i,128,1,8);Tile(c,0x3a80,79,128,1,8);
            Tile(c,0x3aa0,50,136,1,8);for(int i=0;i<26;i++)Tile(c,0x3ac0,51+i,136,1,8);Tile(c,0x3ae0,77,136,1,8);
            for(int i=0;i<20;i++)Tile(c,0x3b00,77,144+8*i,1,8);
            Tile(c,0x3b20,50,304,1,8);for(int i=0;i<26;i++)Tile(c,0x3a60,51+i,304,1,8);Tile(c,0x3b40,77,304,1,8);
            for(int i=0;i<18;i++)Tile(c,0x3b60,78,152+8*i,1,8);for(int i=0;i<18;i++)Tile(c,0x3b80,79,152+8*i,1,8);
            Tile(c,0x3ba0,78,136,2,16);Tile(c,0x3c20,78,296,2,16);
            for(int y=193;y<=334;y++)for(int x=629;x<=634;x++)c[y*640+x]=7;
            byte[] title=text.TableTitle();Label(c,title,8*(50+(28-title.Length+2)/2),156,namePat,ascii);
            for(int i=0;i<rows.Length;i++)Label(c,rows[i],408,184+16*i,namePat,ascii);
            Highlight(c,0);saved=(byte[])canvas.Clone();count=rows.Length;Selection=0;closing=false;Array.Copy(c,canvas,c.Length);
        }
        public bool Key(byte[] c,int key,out int row)
        {
            Canvas(c);row=-1;if(!IsOpen||closing)return false;
            // 5B9C->33D8 removes highlight before5BD0 begins796D.
            if(key==13||key==27||key==48){row=key==13?Selection:65535;Highlight(c,Selection);closing=true;return true;}
            int next=Selection;if(key==30||key==56||key==29||key==52)next=Math.Max(0,next-1);
            else if(key==31||key==50||key==28||key==54)next=Math.Min(count-1,next+1);else return false;
            if(next!=Selection){Highlight(c,Selection);Selection=next;Highlight(c,Selection);}return true;
        }
        public byte[] RestoredTarget(byte[] visible)
        {
            Canvas(visible);if(!IsOpen)throw new InvalidOperationException("Crew TABLE snapshot not owned");
            byte[] target=(byte[])visible.Clone();for(int y=152;y<352;y++)Array.Copy(saved,y*640+400,target,y*640+400,240);return target;
        }
        public void CompleteRestore(){if(!IsOpen)throw new InvalidOperationException("Crew TABLE snapshot not owned");saved=null;count=0;Selection=0;closing=false;}
    }
}
