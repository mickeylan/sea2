using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Standalone conditional composition, NOT facility admission. DATA1 record14,
    // GRAPH record6 and MENU record6/1.PAT only; no world state or transactions.
    public sealed class JohnTradeScreen
    {
        private readonly byte[] ui,picture;
        private readonly byte[][] rows=new byte[4][];
        private readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        private byte[] menuSaved;
        public bool MenuOpen { get { return menuSaved!=null; } }
        public int DisabledMask { get; private set; }
        public JohnTradeScreen(byte[] bank,byte[] frame)
        {
            CheckHash(bank,"05e7d0919413a8b7d474dc57280f8d9c0b4ef7d6519fed7f70df88d51035520f");
            CheckHash(frame,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");
            ui=(byte[])frame.Clone();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2TRADE1")throw new InvalidDataException("Trade header.");
                picture=r.ReadBytes(136*112);
                if(r.ReadByte()!=8 || r.ReadByte()!=4)throw new InvalidDataException("MENU6 raw header.");
                for(int i=0;i<4;i++){rows[i]=r.ReadBytes(8);if(r.ReadByte()!=0)throw new InvalidDataException("MENU6 terminator.");}
                int n=r.ReadUInt16();if(n!=8)throw new InvalidDataException("Trade glyph count.");
                for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trade trailing bytes.");
            }
        }
        private static void CheckHash(byte[] b,string sha)
        {
            if(b==null)throw new ArgumentNullException("resource");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=sha)throw new InvalidDataException("Trade source identity.");
        }
        private void Pattern(byte[] c,int at,int x,int y,int width,int height)
        {
            for(int row=0;row<height;row++)for(int col=0;col<width;col++)for(int bit=0;bit<8;bit++)
                c[(y+row)*640+x+col*8+bit]=(byte)((ui[at+row*width+col]>>(7-bit))&1);
        }
        private void Tile(byte[] c,int at,int x,int y,int width,int height)
        {
            for(int row=0;row<height;row++)for(int col=0;col<width;col++)for(int bit=0;bit<8;bit++)
            {
                int color=0;for(int p=0;p<4;p++)color|=((ui[at+(row%8)*4+p]>>(7-bit))&1)<<p;
                c[(y+row)*640+x+col*8+bit]=(byte)color;
            }
        }
        private static void CheckCanvas(byte[] c)
        {
            if(c==null || c.Length!=307200)throw new ArgumentException("Trade canvas.");
        }
        public void DrawFacility(byte[] c)
        {
            CheckCanvas(c);
            if(MenuOpen)throw new InvalidOperationException("Close the saved menu before drawing the facility.");
            for(int j=0;j<6;j++)for(int i=0;i<3;i++)
            {
                Pattern(c,0x3ca0,96+128*i,48+64*j,8,64);
                Pattern(c,0x3ca0,160+128*i,80+64*j,8,32);
                Pattern(c,0x3da0,160+128*i,48+64*j,8,32);
            }
            for(int row=0;row<112;row++)Array.Copy(picture,row*136,c,(56+row)*640+104,136);
            // Welcome frame/text is deliberately left to the source-state caller.
        }
        // Ordinary8F03, not SNR0: DX=8 frame, cursor(32,16), C0/B7.
        // MESSAGE0001/name formatting is deliberately not substituted for0000.
        public void DrawWelcome0(byte[] c,byte[] bank)
        {
            CheckCanvas(c);
            CheckHash(bank,"034effc040e28efd76426a1b5123458ba1c0113cbf2a44e9257b10bfa4da2edc");
            var welcomeGlyphs=new Dictionary<int,byte[]>();byte[] raw;
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JWLC01" || r.ReadUInt16()!=10)throw new InvalidDataException("Welcome header.");
                raw=r.ReadBytes(10);int count=r.ReadUInt16();
                for(int i=0;i<count;i++)welcomeGlyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(count!=5 || r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Welcome glyphs.");
            }
            Tile(c,0x2c20,240,8,1,8);Tile(c,0x2ca0,248,8,28,8);Tile(c,0x2c40,472,8,1,8);
            Tile(c,0x2cc0,240,16,1,112);Tile(c,0x2ce0,472,16,1,112);
            for(int y=16;y<128;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
            Tile(c,0x2c60,240,128,1,8);Tile(c,0x2d00,248,128,28,8);Tile(c,0x2c80,472,128,1,8);
            for(int i=0;i<10;i+=2)
            {
                byte[] g=welcomeGlyphs[(raw[i]<<8)|raw[i+1]];
                for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(16+y)*640+256+i*8+x]=(byte)(((g[y*2+x/8]>>(7-x%8))&1)==0?7:0);
            }
        }
        public void DrawBuyIntro(byte[] c,byte[] bank,int message)
        {
            CheckCanvas(c);
            if(MenuOpen)throw new InvalidOperationException("Restore MENU6 before callback drawing.");
            CheckHash(bank,"203c34824c80032065d664dbe60acadfb0a8199fd02cc9a073fe48cc6e4b5ca5");
            byte[] raw=null;var font=new Dictionary<int,byte[]>();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JBUY21"||r.ReadUInt16()!=2)throw new InvalidDataException("Buy intro header.");
                for(int i=0;i<2;i++){int id=r.ReadUInt16();byte[] text=r.ReadBytes(r.ReadUInt16());if(id==message)raw=text;}
                int count=r.ReadUInt16();for(int i=0;i<count;i++)font.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(count!=23||r.BaseStream.Position!=r.BaseStream.Length||raw==null)throw new InvalidDataException("Buy intro source message.");
            }
            Tile(c,0x2c20,240,8,1,8);Tile(c,0x2ca0,248,8,28,8);Tile(c,0x2c40,472,8,1,8);
            Tile(c,0x2cc0,240,16,1,112);Tile(c,0x2ce0,472,16,1,112);
            for(int y=16;y<128;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
            Tile(c,0x2c60,240,128,1,8);Tile(c,0x2d00,248,128,28,8);Tile(c,0x2c80,472,128,1,8);
            int xb=32,yy=16;
            for(int i=0;i<raw.Length;i+=2)
            {
                byte[] g=font[(raw[i]<<8)|raw[i+1]];
                for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(yy+y)*640+xb*8+x]=(byte)(((g[y*2+x/8]>>(7-x%8))&1)==0?7:0);
                xb+=2;if(xb>56){xb=32;yy+=24;}
            }
        }
        public void OpenMenu(byte[] c,int eligibleShipCount)
        {
            CheckCanvas(c);
            if(MenuOpen)throw new InvalidOperationException("Trade menu already saved.");
            if(eligibleShipCount<0 || eligibleShipCount>10)throw new ArgumentOutOfRangeException("eligibleShipCount");
            // Fail before touching VRAM: original mode0407 disabled overlay is unresolved.
            if(eligibleShipCount==0)throw new NotSupportedException("Zero eligible ships requires original0407 disabled overlay before presenting menu.");
            DisabledMask=0;
            menuSaved=new byte[104*124];for(int y=0;y<124;y++)Array.Copy(c,(144+y)*640+480,menuSaved,y*104,104);
            Tile(c,0x2c20,480,144,1,8);Tile(c,0x2ca0,488,144,10,8);Tile(c,0x2c40,568,144,1,8);
            Tile(c,0x2cc0,480,152,1,104);Tile(c,0x2ce0,568,152,1,104);
            for(int y=152;y<256;y++)for(int x=488;x<568;x++)c[y*640+x]=7;
            Tile(c,0x2c60,480,256,1,8);Tile(c,0x2d00,488,256,10,8);Tile(c,0x2c80,568,256,1,8);
            for(int y=148;y<268;y++)for(int x=576;x<584;x++)c[y*640+x]=(byte)((((y%2==0?0xaf:0x5f)>>(7-x%8))&1)*15);
            for(int y=264;y<268;y++)for(int x=480;x<576;x++)c[y*640+x]=(byte)((((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))>>(7-x%8))&1)*15);
            for(int i=0;i<4;i++)
            {
                for(int p=0;p<8;)
                {
                    if(rows[i][p]==32){p++;continue;}
                    byte[] g=glyphs[(rows[i][p]<<8)|rows[i][p+1]];
                    for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(160+24*i+y)*640+496+p*8+x]=(byte)(((g[y*2+x/8]>>(7-x%8))&1)==0?7:0);
                    p+=2;
                }
            }
            // Selection cursor and welcome branch are deliberately not guessed.
        }
        public int Selection { get; private set; }
        public bool CursorVisible { get; private set; }
        private static void XorRow(byte[] c,int row)
        {
            for(int y=160+24*row;y<176+24*row;y++)
                for(int x=488;x<568;x++)c[y*640+x]^=7;
        }
        // 13278 style0: C86 FF mask, VGA XOR of low three planes, not RGB inversion.
        public void BeginSelection(byte[] c)
        {
            CheckCanvas(c);
            if(!MenuOpen||CursorVisible)throw new InvalidOperationException("MENU6 selection lifecycle.");
            Selection=0;CursorVisible=true;XorRow(c,Selection);
        }
        public bool MoveSelection(byte[] c,int sourceCharacter)
        {
            CheckCanvas(c);
            if(!MenuOpen||!CursorVisible)throw new InvalidOperationException("MENU6 selection not active.");
            int next=Selection;
            if(sourceCharacter==0x1e||sourceCharacter==56)next=(next+3)%4;
            else if(sourceCharacter==0x1f||sourceCharacter==50)next=(next+1)%4;
            else if(sourceCharacter!=0x1c&&sourceCharacter!=54&&sourceCharacter!=0x1d&&sourceCharacter!=52)return false;
            XorRow(c,Selection);Selection=next;XorRow(c,Selection);return true;
        }
        public int Choose(byte[] c,int index)
        {
            if(!MenuOpen || index<0 || index>3 || (DisabledMask&(1<<index))!=0)return -1;
            CheckCanvas(c);
            RestoreMenu(c);return index; // Dispatch is caller-owned; never fabricate a transaction.
        }
        public bool Cancel(byte[] c,int ascii)
        {
            if(!MenuOpen || (ascii!=27 && ascii!=48))return false;
            CheckCanvas(c);
            RestoreMenu(c);return true;
        }
        private void RestoreMenu(byte[] c)
        {
            for(int y=0;y<124;y++)Array.Copy(menuSaved,y*104,c,(144+y)*640+480,104);
            menuSaved=null;DisabledMask=0;CursorVisible=false;Selection=0;
        }
    }
}
