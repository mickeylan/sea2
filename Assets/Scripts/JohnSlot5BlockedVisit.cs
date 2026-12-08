using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Narrow post2B port0 slot5: public AD10 jumps to F2, John MSG58 then F8.
    // Semantic DS writes only; DOS heap/handles/window stacks are not fabricated.
    public sealed class JohnSlot5BlockedVisit
    {
        readonly byte[] state,picture,message,ui;
        readonly JohnTradeScreen decoration;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly List<JohnStoryNameCell> names=new List<JohnStoryNameCell>();
        byte[] saved;
        public bool Waiting {get{return saved!=null;}}
        public int ScriptReturn {get;private set;}
        public JohnStoryNameCell[] ModernNameCells {get{return names.ToArray();}}
        public byte[] State(){return (byte[])state.Clone();}
        static int W(byte[] s,int p){return s[p]|s[p+1]<<8;}
        static void P(byte[] s,int p,int v){s[p]=(byte)v;s[p+1]=(byte)(v>>8);}
        static void Hash(byte[] b,string expected)
        {if(b==null)throw new ArgumentNullException();using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Slot5 source identity");}
        public JohnSlot5BlockedVisit(byte[] bank,byte[] frame,byte[] trade,byte[] retained,byte time)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            // B85C table slot5 -> B874: open only 12 <= unsigned time <60.
            if(time<12||time>=60||retained[0x12b5]!=0||retained[0xcae]!=0||(retained[0xcd6]&~0x90)!=0x2b||
                retained[0xd5e]!=0||retained[0xd5f]!=0||retained[0xcd4]!=0||retained[0xcd5]!=0||
                (retained[0xca4]&0x40)==0||W(retained,0xc2ce)!=0x12b6)
                throw new NotSupportedException("Unclosed slot5 group, actor, hours or story path");
            if((retained[0xd62]&1)!=0)throw new NotSupportedException("Public AD10 alternate path; never force flag or wildcard");
            Hash(bank,"d3587a9ec2d8a3b2828cc3072a1a713f31d70c886d9e8f5e48979a7013e6fc12");
            Hash(frame,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");
            ui=(byte[])frame.Clone();decoration=new JohnTradeScreen(trade,frame);
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2J5BLK1")throw new InvalidDataException("Slot5 header");
                picture=r.ReadBytes(15232);message=r.ReadBytes(r.ReadUInt16());int n=r.ReadUInt16();
                for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Slot5 trailing bytes");
            }
            state=(byte[])retained.Clone();P(state,0xcba,W(state,0xcba)+1);state[0x535]=time;P(state,0xde6,0);
            // Exact reachable public1EC..204 then false AD10 ->file305/F2.
            P(state,0xd7a,0x12b5);P(state,0xd7c,0);P(state,0xd7e,0x1267);P(state,0xda2,state[0x1267]);
            // 5546 independently reinitializes the seed after public53F0:
            // ((year*month*(signed actor+26h + byte actor+24h))+day+time)<<8.
            // There is no EB on this real AD10-clear public branch.
            long factor=(short)W(state,0x12dc)+(long)state[0x12da];
            uint seed=unchecked((uint)((state[0x532]*(long)state[0x533]*factor+state[0x534]+time)*256L));
            for(int i=0;i<4;i++)state[0xb890+i]=(byte)(seed>>(8*i));
            P(state,0xd5c,0);state[0xb876]=5;state[0xb87a]=0xc7;ScriptReturn=1;
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {for(int dy=0;dy<h;dy++)for(int dx=0;dx<8*w;dx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+(dy%8)*4+p]>>(7-dx%8))&1)<<p;c[(y+dy)*640+x+dx]=(byte)color;}}
        public void Draw(byte[] canvas,string given)
        {
            Canvas(canvas);if(Waiting)throw new InvalidOperationException("Slot5 already waiting");if(given==null)throw new ArgumentNullException("given");
            var codes=new List<int>();var custom=new Dictionary<int,string>();
            if(given=="约翰"||given=="約翰")codes.AddRange(new[]{0x99fb,0xa994});
            else {var e=StringInfo.GetTextElementEnumerator(given);while(e.MoveNext()){custom.Add(codes.Count,(string)e.Current);codes.Add(-1);}}
            if(message[0]!=36||message[1]!=110)throw new InvalidDataException("Expected source $n");
            for(int i=2;i<message.Length-1;i+=2){if(message[i]<129||i+1>=message.Length-1)throw new NotSupportedException("Unclosed script58 control");codes.Add(message[i]*256+message[i+1]);}
            if(codes.Count>65)throw new NotSupportedException("Message exceeds original slot0 text rectangle");
            foreach(int code in codes)if(code>=0&&!glyphs.ContainsKey(code))throw new NotSupportedException("Missing original message glyph");
            var c=(byte[])canvas.Clone();decoration.DrawFacility(c);
            for(int y=0;y<112;y++)Array.Copy(picture,136*y,c,(56+y)*640+104,136);
            // Original slot0 descriptor: X30,Y8,W30,H128; text X32,Y16,W26,H112;
            // byte columns*8, bankY40 once. Same C000 window used by first John story.
            Tile(c,0x2c20,240,48,1,8);Tile(c,0x2ca0,248,48,28,8);Tile(c,0x2c40,472,48,1,8);
            Tile(c,0x2cc0,240,56,1,112);Tile(c,0x2ce0,472,56,1,112);
            for(int y=56;y<168;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
            Tile(c,0x2c60,240,168,1,8);Tile(c,0x2d00,248,168,28,8);Tile(c,0x2c80,472,168,1,8);
            names.Clear();int xx=256,yy=56;
            for(int i=0;i<codes.Count;i++)
            {
                if(codes[i]<0)names.Add(new JohnStoryNameCell(custom[i],xx,yy));
                else {byte[] g=glyphs[codes[i]];for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(yy+y)*640+xx+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)==0?7:0);}
                xx+=16;if(xx>=464){xx=256;yy+=24;}
            }
            saved=(byte[])canvas.Clone();Array.Copy(c,canvas,c.Length);
        }
        public bool Complete(byte[] canvas,int key)
        {
            Canvas(canvas);if(!Waiting||(key!=13&&key!=27&&key!=48))return false;
            Array.Copy(saved,canvas,saved.Length);saved=null;names.Clear();ScriptReturn=0;state[0xb87a]=0xf2;return true;
        }
    }
}
