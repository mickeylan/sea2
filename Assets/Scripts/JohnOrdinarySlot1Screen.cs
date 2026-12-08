using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Visual prerequisite only. This class neither admits nor completes a facility visit.
    public sealed class JohnOrdinarySlot1Screen
    {
        const string BankHash="f7ed1da4431a60f52aea3e92ce4784ff46c71ff974f60085fb673410e01b705b";
        readonly byte[] ui,picture,message;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly JohnTradeScreen decoration;
        public JohnOrdinarySlot1Screen(byte[] bank,byte[] frame,byte[] tradeBank)
        {
            CheckHash(bank,BankHash,"ordinary bank");
            CheckHash(frame,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef","entry14 frame");
            ui=(byte[])frame.Clone();decoration=new JohnTradeScreen(tradeBank,frame);
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JOS1V1")throw new InvalidDataException("Ordinary header");
                if(r.ReadUInt16()!=136||r.ReadUInt16()!=112)throw new InvalidDataException("Ordinary picture dimensions");
                int textLength=r.ReadUInt16();picture=r.ReadBytes(136*112);message=r.ReadBytes(textLength);
                if(picture.Length!=136*112||message.Length!=textLength||textLength<1||message[textLength-1]!=0)throw new InvalidDataException("Ordinary payload bounds");
                int count=r.ReadUInt16();if(count!=17)throw new InvalidDataException("Ordinary glyph count");
                for(int i=0;i<count;i++){int code=r.ReadUInt16();byte[] glyph=r.ReadBytes(28);if(glyph.Length!=28||glyphs.ContainsKey(code))throw new InvalidDataException("Ordinary glyph table");glyphs.Add(code,glyph);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Ordinary trailing bytes");
            }
            ValidateMessage();
        }
        static void CheckHash(byte[] value,string expected,string label)
        {
            if(value==null)throw new ArgumentNullException(label);
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(value)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException(label+" identity");
        }
        void ValidateMessage()
        {
            int i=0,newlines=0;
            while(i<message.Length-1)
            {
                if(message[i]==10){newlines++;i++;continue;}
                if(message[i]<0x81||message[i]>0xaf||i+1>=message.Length-1)throw new InvalidDataException("Ordinary unsupported text byte");
                int code=(message[i]<<8)|message[i+1];if(!glyphs.ContainsKey(code))throw new InvalidDataException("Ordinary missing glyph");i+=2;
            }
            if(i!=message.Length-1||newlines!=1)throw new InvalidDataException("Ordinary message format");
        }
        void Tile(byte[] c,int at,int x,int y,int width,int height)
        {
            for(int row=0;row<height;row++)for(int col=0;col<width;col++)for(int bit=0;bit<8;bit++)
            {int color=0;for(int p=0;p<4;p++)color|=((ui[at+(row%8)*4+p]>>(7-bit))&1)<<p;c[(y+row)*640+x+col*8+bit]=(byte)color;}
        }
        public void Draw(byte[] canvas)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Ordinary canvas640x480");
            byte[] c=(byte[])canvas.Clone();
            decoration.DrawFacility(c);
            for(int row=0;row<112;row++)Array.Copy(picture,row*136,c,(56+row)*640+104,136);
            Tile(c,0x2c20,240,8,1,8);Tile(c,0x2ca0,248,8,28,8);Tile(c,0x2c40,472,8,1,8);
            Tile(c,0x2cc0,240,16,1,112);Tile(c,0x2ce0,472,16,1,112);
            for(int y=16;y<128;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
            Tile(c,0x2c60,240,128,1,8);Tile(c,0x2d00,248,128,28,8);Tile(c,0x2c80,472,128,1,8);
            int xb=32,yy=16;
            for(int i=0;i<message.Length-1;)
            {
                if(message[i]==10){xb=32;yy+=24;i++;continue;}
                int code=(message[i]<<8)|message[i+1];byte[] g=glyphs[code];
                for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(yy+y)*640+xb*8+x]=(byte)(((g[y*2+x/8]>>(7-x%8))&1)==0?7:0);
                xb+=2;i+=2;if(xb>56){xb=32;yy+=24;}
            }
            Array.Copy(c,canvas,c.Length);
        }
    }
}
