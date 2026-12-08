using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
namespace Sea2.Prototype
{
    // Nonzero SNR slots save exact frame rectangles, not NPC shadows.
    public sealed class JohnSlot7Window
    {
        private readonly byte[] ui,picture;
        private readonly Dictionary<int,byte[]> portraits=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        private readonly Dictionary<int,byte[]> saved=new Dictionary<int,byte[]>();
        private readonly List<int> stack=new List<int>();
        private readonly List<JohnStoryNameCell> names=new List<JohnStoryNameCell>();
        private int active=-1;
        private bool zeroOpen;
        public JohnStoryNameCell[] ModernNameCells {get{return names.ToArray();}}
        public int WaitX {get;private set;}
        public int WaitY {get;private set;}
        public JohnSlot7Window(byte[] source,byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())
            {
                if(source==null || BitConverter.ToString(h.ComputeHash(source)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Slot7 UI primitives.");
                if(bank==null || BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9")throw new InvalidDataException("Slot7 UI identity.");
            }
            ui=(byte[])source.Clone();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JSUI01")throw new InvalidDataException("Slot7 UI bank.");
                string a=BitConverter.ToString(r.ReadBytes(24)).Replace("-","").ToLowerInvariant();
                string b=BitConverter.ToString(r.ReadBytes(24)).Replace("-","").ToLowerInvariant();
                if(a!="0d001000270090000f00200008005000180020001a007000" || b!="1400b000270090001600c000080050001f00c0001a007000")throw new InvalidDataException("Slot templates.");
                picture=r.ReadBytes(136*112);foreach(int id in new[]{0,18,31})portraits.Add(id,r.ReadBytes(64*80));
                int count=r.ReadUInt16();for(int i=0;i<count;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Slot7 UI trailing bytes.");
            }
        }
        public byte[] LoadRevisit(byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())
                if(bank==null || BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="105d99f9dca6c77f0f89e4e40fd21e82c584ea057ac8ff1a5c5c9fe16febdc86")throw new InvalidDataException("Slot7 revisit identity.");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JREV08")throw new InvalidDataException("Revisit header.");
                byte[] raw=r.ReadBytes(r.ReadUInt16());portraits[6]=r.ReadBytes(5120);
                int count=r.ReadUInt16();for(int i=0;i<count;i++){int id=r.ReadUInt16();byte[] g=r.ReadBytes(28);glyphs[id]=g;}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Revisit trailing bytes.");return raw;
            }
        }
        public void LoadEvent09(byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null || BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="614eafc97a2f1f5350a3b9ee0bf022156e38dfb6720aca81d036047e29e7fb55")throw new InvalidDataException("Event09 UI identity.");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(9))!="S2JEVENT9")throw new InvalidDataException("Event09 UI header.");r.ReadBytes(r.ReadUInt16());
                Array.Copy(r.ReadBytes(136*112),picture,picture.Length);portraits[97]=r.ReadBytes(5120);portraits[98]=r.ReadBytes(5120);
                int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}int g=r.ReadUInt16();for(int i=0;i<g;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Event09 UI trailing.");
            }
        }
        public void LoadFacilityEntrance(byte[] bank,int facility)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="34c5433eaef4ee2d96f12bcc2b6d15bfc7aafefb4cc182b2b7a0da6b45578e5f")throw new InvalidDataException("Facility entrance bank identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JFENT1")throw new InvalidDataException("Facility entrance header");
                bool found=false;int n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16();byte[] p=r.ReadBytes(15232);if(id==facility){Array.Copy(p,picture,15232);found=true;}}
                n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}
                n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
                n=r.ReadUInt16();for(int i=0;i<n;i++)portraits[r.ReadUInt16()]=r.ReadBytes(5120);
                if(!found||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility entrance bounds");
            }
        }
        public void LoadFacility9Glyphs(byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="9fbc148367b57690725c6c8c1369400cfa8e5304bc7cdb33fa9770bf2bc33ef6")throw new InvalidDataException("Facility9 bounded resource identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){r.ReadBytes(10);r.ReadBytes(r.ReadUInt16());int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility9 glyph bounds");}
        }
        public void LoadFacility10Glyphs(byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="3bb663ca14eec86d014cc008e2ad283e73c84a5b707e614bec75332b61aadedd")throw new InvalidDataException("Facility10 bounded glyph identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JF10E1"||r.ReadUInt16()!=6)throw new InvalidDataException("Facility10 glyph header");
                for(int i=0;i<6;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}
                int n=r.ReadUInt16();if(n!=62)throw new InvalidDataException("Facility10 glyph count");
                for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility10 glyph tail");
            }
        }
        public byte[] LoadEntranceMessage3F(byte[] bank)
        {
            const string identity="3b7fa1a94a7df818623f03b0e8fd9fb5220eb28a916515968563774e0134f88f";
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null || BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!=identity)throw new InvalidDataException("Entrance message identity");
            byte[] result=null;
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JENT01")throw new InvalidDataException("Entrance message header");
                int messages=r.ReadUInt16();
                for(int i=0;i<messages;i++){int id=r.ReadUInt16();byte[] raw=r.ReadBytes(r.ReadUInt16());if(id==0x3f)result=raw;}
                int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
                if(r.BaseStream.Position!=r.BaseStream.Length || result==null)throw new InvalidDataException("Entrance message bank");
            }
            return result;
        }
        public void LoadEvent10(byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null || BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="53b6da589d32b60a6aa5c86df7cc80332e3eac33cc92f0ea9e1d0ada2feb710e")throw new InvalidDataException("Event10 UI identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JEVT10")throw new InvalidDataException();r.ReadBytes(r.ReadUInt16());portraits[19]=r.ReadBytes(5120);
                for(int i=0;i<17;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
            }
        }
        public void LoadEvent11(byte[] bank,bool useGraph8)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="67cb267fc22e55dcb6d17dea0d327f1ea1d2439838c96f1572d55a5b67f1f5bb")throw new InvalidDataException("Event11 identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){r.ReadBytes(8);byte[] p=r.ReadBytes(15232);if(useGraph8)Array.Copy(p,picture,p.Length);for(int i=0;i<8;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);}
        }
        public void LoadPortBlock(byte[] bank)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="eed22cb969760787923b56963edc85a87759695bab069ad6f7f5593ac02d71e2")throw new InvalidDataException("Port block identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JPBL20")throw new InvalidDataException("Port block header");
                Array.Copy(r.ReadBytes(15232),picture,15232);
                for(int i=0;i<2;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}
                int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Port block trailing bytes");
            }
        }
        private static int X(int s){return s==0?240:s==1?104:160;}
        private static int Y(int s){return s==0?48:s==1?56:216;}
        private static int TextX(int s){return s==0?256:s==1?192:248;}
        private static int TextY(int s){return s==0?56:s==1?72:232;}
        public void DrawPicture(byte[] c){for(int y=0;y<112;y++)Array.Copy(picture,y*136,c,(56+y)*640+104,136);}
        private void Tile(byte[] c,int at,int x,int y,int w,int h)
        {
            for(int row=0;row<h;row++)for(int col=0;col<w;col++)for(int bit=0;bit<8;bit++)
            {int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(row%8)+p]>>(7-bit))&1)<<p;c[(y+row)*640+x+col*8+bit]=(byte)color;}
        }
        private void Clear(byte[] c,int slot)
        {for(int y=TextY(slot);y<TextY(slot)+112;y++)for(int x=TextX(slot);x<TextX(slot)+208;x++)c[y*640+x]=7;}
        private void Select(byte[] c,int slot)
        {
            if(slot<0 || slot>2)throw new ArgumentOutOfRangeException("slot");
            if(active>=0)Clear(c,active);names.Clear();
            if(slot==0)
            {
                if(!zeroOpen){stack.Add(0);zeroOpen=true;Tile(c,0x2c20,240,48,1,8);Tile(c,0x2ca0,248,48,28,8);Tile(c,0x2c40,472,48,1,8);Tile(c,0x2cc0,240,56,1,112);Tile(c,0x2ce0,472,56,1,112);for(int y=56;y<168;y++)for(int x=248;x<472;x++)c[y*640+x]=7;Tile(c,0x2c60,240,168,1,8);Tile(c,0x2d00,248,168,28,8);Tile(c,0x2c80,472,168,1,8);}
                active=0;Clear(c,0);return;
            }
            if(!saved.ContainsKey(slot))
            {
                int x=X(slot),y=Y(slot);var snapshot=new byte[312*144];
                for(int row=0;row<144;row++)Array.Copy(c,(y+row)*640+x,snapshot,row*312,312);
                saved.Add(slot,snapshot);stack.Add(slot);
                Tile(c,0x2c20,x,y,1,8);Tile(c,0x2ca0,x+8,y,37,8);Tile(c,0x2c40,x+304,y,1,8);
                Tile(c,0x2cc0,x,y+8,1,128);Tile(c,0x2ce0,x+304,y+8,1,128);
                for(int row=y+8;row<y+136;row++)for(int col=x+8;col<x+304;col++)c[row*640+col]=7;
                Tile(c,0x2c60,x,y+136,1,8);Tile(c,0x2d00,x+8,y+136,37,8);Tile(c,0x2c80,x+304,y+136,1,8);
            }
            active=slot;Clear(c,slot);
        }
        public void Print(byte[] c,int slot,int portrait,byte[] raw,string given,string surname)
        {
            if(c==null || c.Length!=307200)throw new ArgumentException("Slot7 canvas.");Select(c,slot);
            if(slot!=0){var face=portraits[portrait];int px=X(slot)+16,py=Y(slot)+16;
            for(int row=0;row<80;row++)Array.Copy(face,row*64,c,(py+row)*640+px,64);}
            var seq=new List<int>();var custom=new Dictionary<int,string>();
            for(int i=0;i<raw.Length;)
            {
                if(raw[i]==10){seq.Add(10);i++;continue;}
                if(raw[i]==36)
                {
                    if(i+1>=raw.Length)throw new InvalidDataException("Name macro.");int macro=raw[i+1];i+=2;
                    string name;if(macro==110)name=given;else if(macro==115)name=surname;else throw new NotSupportedException("Name macro.");
                    if(macro==110 && (name=="约翰" || name=="約翰"))seq.AddRange(new[]{0x99fb,0xa994});
                    else if(macro==115 && (name=="法雷尔" || name=="法雷爾"))seq.AddRange(new[]{0x97cd,0xa474,0xa580});
                    else {var e=StringInfo.GetTextElementEnumerator(name);while(e.MoveNext()){custom.Add(seq.Count,(string)e.Current);seq.Add(-1);}}
                }
                else {if(i+1>=raw.Length || raw[i]<129)throw new NotSupportedException("Slot7 control.");seq.Add((raw[i]<<8)|raw[i+1]);i+=2;}
            }
            int tx=TextX(slot),ty=TextY(slot),cx=tx,cy=ty;
            for(int i=0;i<seq.Count;i++)
            {
                if(seq[i]==10){cx=tx;cy+=24;continue;}
                if(cy+14>ty+112)throw new InvalidDataException("Slot7 text overflow.");
                if(seq[i]==-1)names.Add(new JohnStoryNameCell(custom[i],cx,cy));
                else {byte[] g=glyphs[seq[i]];for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(cy+y)*640+cx+x]=(byte)(((g[y*2+x/8]>>(7-x%8))&1)==0?7:0);}
                cx+=16;if(cx>tx+192){cx=tx;cy+=24;}
            }
            WaitX=tx+96;WaitY=Math.Min(424,cy+(cx!=tx?24:0));
        }
        public void Finish(byte[] c)
        {
            for(int i=stack.Count-1;i>=0;i--){int slot=stack[i];if(slot==0){Clear(c,0);continue;}for(int row=0;row<144;row++)Array.Copy(saved[slot],row*312,c,(Y(slot)+row)*640+X(slot),312);}
            stack.Clear();saved.Clear();names.Clear();active=-1;zeroOpen=false;
        }
    }
}
