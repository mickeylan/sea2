using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Actual1FD9:6710 ordinary port0 information callback, not an invented rumour.
    // Story-task branches and other ports are explicit implementation boundaries.
    public sealed class JohnPortChatInformation
    {
        readonly Dictionary<int,byte[]> records=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnPortChatInformation(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-", "").ToLowerInvariant()!="ccb27ab918e90b24163618876b16c51a2450b894703e457ecaad22b9ae756142")throw new InvalidDataException("6710 bounded information identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CHINF1"||r.ReadUInt16()!=18)throw new InvalidDataException("Information records");
                for(int i=0;i<18;i++){int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n<1||n>255||raw.Length!=n||Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Bounded information string");records.Add(kind*65536+id,raw);}
                if(r.ReadUInt16()!=66)throw new InvalidDataException("Information PATcount");for(int i=0;i<66;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Information tail");
            }
        }
        byte[] Get(int kind,int id){byte[] b;if(!records.TryGetValue(kind*65536+id,out b))throw new NotSupportedException("Unrecovered6710 actual name/message");return (byte[])b.Clone();}
        public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b))throw new NotSupportedException("Unrecovered6710 PAT");return (byte[])b.Clone();}
        static int First(byte[] state,int port){for(int a=0;a<120;a++){int p=0x12b6+50*a;if(state[p+45]==port&&(state[p+49]&32)!=0)return a;}return -1;}
        static void ExactName(byte[] state,int at,byte[] expected){for(int i=0;i<expected.Length;i++)if(state[at+i]!=expected[i])throw new NotSupportedException("Actual6710 name differs from bounded source");if(state[at+expected.Length]!=0)throw new NotSupportedException("Actual6710 name length differs");}
        public void Preflight(byte[] state,int selectedActor)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("DS64K");
            if(state[0xcae]!=0||state[0x6a80+36]!=0)throw new NotSupportedException("Only actual6710 port0/region0 is connected");
            int type=state[0xd74]|state[0xd75]<<8;if(state[0xd5e]!=0&&state[0xd8a]==selectedActor&&(type==11||(type==5&&(state[0xd8c]|state[0xd8d]<<8)!=0)))throw new NotSupportedException("6710 story task63BF/64B6 not connected");
            for(int port=0;port<8;port++){
                // 67C9 current-port branch precedes actor-count test: MSG2F
                // references REGION only, never the actor or port-name strings.
                // Natural player0 can be firstactive here; no portrait/name grant
                // is needed for a string the original never dereferences.
                if(port!=state[0xcae]){ExactName(state,0x5f54+22*port+4,Get(1,port));int actor=First(state,port);if(actor>=0)ExactName(state,0x12b6+50*actor+13,Get(2,actor));}
                foreach(int code in Codes(FormatForPort(state,port)))Glyph(code);
            }
        }
        static IEnumerable<int> Codes(byte[] raw){for(int i=0;i<raw.Length;i++){if(raw[i]<129||raw[i]>216||i+1>=raw.Length)throw new NotSupportedException("Unclosed6710 formatted control");yield return raw[i]*256+raw[++i];}}
        public byte[] FormatForPort(byte[] state,int port)
        {
            if(port<0||port>7)throw new NotSupportedException("Bounded6710 destination0..7");
            int actor=First(state,port),id=port==state[0xcae]?0x2f:actor>=0?0x23a:0x23b;
            byte[][] args=id==0x2f?new byte[][] {Get(3,0)}:id==0x23a?new byte[][] {Get(1,port),Get(2,actor)}:new byte[][] {Get(1,port)};
            var result=new List<byte>();byte[] raw=Get(0,id);int used=0;
            for(int i=0;i<raw.Length;i++){
                if(raw[i]>=129&&raw[i]<=216){result.Add(raw[i]);result.Add(raw[++i]);}
                else if(raw[i]==37&&i+1<raw.Length&&raw[++i]==115&&used<args.Length)result.AddRange(args[used++]);
                else throw new NotSupportedException("Unclosed6710 formatcontrol");
            }
            if(used!=args.Length)throw new InvalidDataException("6710 source argument count");return result.ToArray();
        }
        public int ChoosePort(Func<int,int> sharedRandom){if(sharedRandom==null)throw new ArgumentNullException("sharedRandom");int p=Math.Min(99,sharedRandom(8));return p-Math.Min(sharedRandom(4),p);}
        public JohnPostedQuoteCursor Draw(byte[] canvas,byte[] formatted,int lineStep)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            var cursor=new JohnPostedQuoteCursor(formatted,lineStep,31,56,31,208);var cells=cursor.Cells;var gs=new byte[cells.Length][];
            for(int i=0;i<cells.Length;i++){var cell=cells[i];if(cell.WidthBytes!=2||cell.Y+14>320)throw new NotSupportedException("Unclosed6710 layout");gs[i]=Glyph(cell.Code);}
            byte[] c=(byte[])canvas.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)c[y*640+x]=7;
            for(int i=0;i<cells.Length;i++){var cell=cells[i];byte[] g=gs[i];for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(cell.Y+40+y)*640+8*cell.XByte+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)!=0?0:7);}
            Array.Copy(c,canvas,c.Length);return cursor;
        }
    }
}
