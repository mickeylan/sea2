using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // 6978's exact seven bounded messages and already-authorized player0 face.
    // Direct7358 frame, NOT the older Slot7 compositor's menu-shadow adapter.
    public sealed class JohnPortChatHiringScreen
    {
        readonly byte[] ui,face;readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        byte[] playerSaved;
        public JohnPostedQuoteCursor Cursor {get;private set;}
        static void Identity(byte[] b,string expected){if(b==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant()!=expected)throw new InvalidDataException("Hiring source identity");}
        public JohnPortChatHiringScreen(byte[] primitives,byte[] bank,byte[] entrances)
        {
            Identity(primitives,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");ui=(byte[])primitives.Clone();
            Identity(bank,"417b236953a5e5bead6bb91cb9423006cc392bb1e8c45ac425056216825303ed");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CHHIR1"||r.ReadUInt16()!=7)throw new InvalidDataException("Hiring messages");for(int i=0;i<7;i++){int id=r.ReadUInt16();messages.Add(id,r.ReadBytes(r.ReadUInt16()));}if(r.ReadUInt16()!=52)throw new InvalidDataException("Hiring PAT");for(int i=0;i<52;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Hiring tail");}
            Identity(entrances,"34c5433eaef4ee2d96f12bcc2b6d15bfc7aafefb4cc182b2b7a0da6b45578e5f");
            using(var r=new BinaryReader(new MemoryStream(entrances,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JFENT1")throw new InvalidDataException("Existing entrance bank");int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(15232);}n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(28);}n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16();byte[] f=r.ReadBytes(5120);if(id==0)face=f;}if(face==null||face.Length!=5120||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Already-authorized player0 missing");}
        }
        public void LoadLoyaltyGate(byte[] bank,Func<byte,byte[]> ascii)
        {
            Identity(bank,"65bc987893caaa2af9831a200258ebbe565186b05a55cb32e5735c649c24aa70");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2R3HIR1"||r.ReadUInt16()!=0x8d)throw new InvalidDataException("Hiring gate header");int n=r.ReadUInt16();messages[0x8d]=r.ReadBytes(n);if(r.ReadUInt16()!=9)throw new InvalidDataException("Hiring gate PAT");for(int i=0;i<9;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Hiring gate tail");}
            Print(new byte[307200],0x8d,0,false,ascii);
        }
        public void PreflightLoyaltyGate(Func<byte,byte[]> ascii){Print(new byte[307200],0x8d,0,false,ascii);}
        public byte[] PlayerPortrait(){return (byte[])face.Clone();}
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        byte[] Text(int id,int share){byte[] b;if(!messages.TryGetValue(id,out b))throw new NotSupportedException("Unrecovered hiring MESSAGE");var outBytes=new List<byte>();for(int i=0;i<b.Length;i++){if(b[i]>=129&&b[i]<=216){outBytes.Add(b[i]);outBytes.Add(b[++i]);}else if(b[i]==37&&i+1<b.Length&&b[++i]==100&&share>=10&&share<=200)outBytes.AddRange(System.Text.Encoding.ASCII.GetBytes(share.ToString(System.Globalization.CultureInfo.InvariantCulture)));else if(b[i]==10)outBytes.Add(10);else throw new NotSupportedException("Hiring control");}return outBytes.ToArray();}
        void Tile(byte[] c,int at,int x,int y,int w,int height){for(int row=0;row<height;row++)for(int col=0;col<8*w;col++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(row%8)+p]>>(7-col%8))&1)<<p;c[(y+row)*640+x+col]=(byte)color;}}
        void Frame(byte[] c){Tile(c,0x2c20,104,56,1,8);Tile(c,0x2ca0,112,56,37,8);Tile(c,0x2c40,408,56,1,8);Tile(c,0x2cc0,104,64,1,128);Tile(c,0x2ce0,408,64,1,128);for(int y=64;y<192;y++)for(int x=112;x<408;x++)c[y*640+x]=7;Tile(c,0x2c60,104,192,1,8);Tile(c,0x2d00,112,192,37,8);Tile(c,0x2c80,408,192,1,8);}
        JohnPostedQuoteCursor Print(byte[] c,int id,int share,bool player,Func<byte,byte[]> ascii)
        {
            int left=player?24:31,right=player?49:56,top=player?32:208;
            var cursor=new JohnPostedQuoteCursor(Text(id,share),24,left,right,left,top);
            foreach(var cell in cursor.Cells){int height=cell.WidthBytes==2?14:16;byte[] g=cell.WidthBytes==2?glyphs[cell.Code]:ascii==null?null:ascii((byte)cell.Code);if(g==null||g.Length!=(cell.WidthBytes==2?28:8)||cell.Y<top||cell.Y+height>top+112)throw new NotSupportedException("Hiring glyph/layout");for(int y=0;y<height;y++)for(int x=0;x<cell.WidthBytes*8;x++){int a=cell.WidthBytes==2?2*y+x/8:y/2;c[(cell.Y+40+y)*640+cell.XByte*8+x]=(byte)(((g[a]>>(7-x%8))&1)!=0?0:7);}}
            return cursor;
        }
        public void Preflight(Func<byte,byte[]> ascii){byte[] scratch=new byte[307200];foreach(int id in new[]{48,49,140,142,143,144,145})Print(scratch,id,200,id==48,ascii);}
        public void OpenPlayer(byte[] c){Canvas(c);if(playerSaved!=null)throw new InvalidOperationException("7ED8 owner busy");byte[] next=(byte[])c.Clone();Frame(next);for(int y=0;y<80;y++)Array.Copy(face,64*y,next,(72+y)*640+120,64);var cursor=Print(next,48,0,true,null);byte[] saved=new byte[312*144];for(int y=0;y<144;y++)Array.Copy(c,(56+y)*640+104,saved,312*y,312);playerSaved=saved;Cursor=cursor;Array.Copy(next,c,c.Length);}
        public byte[] PlayerRestoredTarget(byte[] c){Canvas(c);if(playerSaved==null)throw new InvalidOperationException("7ED8 not owned");byte[] next=(byte[])c.Clone();for(int y=0;y<144;y++)Array.Copy(playerSaved,312*y,next,(56+y)*640+104,312);return next;}
        public void CompletePlayerRestore(){if(playerSaved==null)throw new InvalidOperationException("7ED8 not owned");playerSaved=null;}
        public void DrawResponse(byte[] c,int message,int share,Func<byte,byte[]> ascii){Canvas(c);byte[] next=(byte[])c.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)next[y*640+x]=7;var cursor=Print(next,message,share,false,ascii);Array.Copy(next,c,c.Length);Cursor=cursor;}
    }
}
