using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Parameter-free NPC records only. Geometry is supplied by the recovered UI caller.
    public sealed class JohnCityMessages
    {
        private readonly Dictionary<int,byte[]> bodies=new Dictionary<int,byte[]>();
        private readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnCityMessages(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="047d111f19adbb9c9c6332afddfff35c7588d9bb4937eb5304eb19722b147b30")throw new InvalidDataException("NPC message identity.");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2NMSG01")throw new InvalidDataException("Message header.");
                int n=r.ReadUInt16();if(n!=14)throw new InvalidDataException("Message count.");
                for(int i=0;i<n;i++){int id=r.ReadUInt16(),len=r.ReadUInt16();byte[] raw=r.ReadBytes(len);if(raw.Length!=len)throw new EndOfStreamException();bodies.Add(id,raw);}
                int count=r.ReadUInt16();if(count!=134)throw new InvalidDataException("Glyph count.");
                for(int i=0;i<count;i++){int code=r.ReadUInt16();byte[] glyph=r.ReadBytes(28);if(glyph.Length!=28)throw new EndOfStreamException();glyphs.Add(code,glyph);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Message trailing bytes.");
            }
        }
        // MAIN64C6 jump table: contact1 port+282; contact2 day%10+276;
        // contact6 port%3+26B. Other branches require parameters not in this bank.
        public static int SelectParameterFree(int contact,int port,int day)
        {
            if(port<0||port>255||day<0||day>255)throw new ArgumentOutOfRangeException();
            if(contact==1&&port==0)return 0x282;
            if(contact==2)return 0x276+day%10;
            if(contact==6)return 0x26b+port%3;
            return -1;
        }
        public byte[] Raw(int id){return (byte[])bodies[id].Clone();}
        public byte[] Glyph(int code){return (byte[])glyphs[code].Clone();}
        public int Draw(byte[] canvas,int id,int left,int top,int columns,int lineHeight,byte foreground)
        {
            if(canvas==null || canvas.Length!=307200 || columns<1 || lineHeight<14 || foreground>15)throw new ArgumentException("Message canvas/layout.");
            int x=0,y=0,drawn=0;byte[] raw=bodies[id];
            for(int i=0;i<raw.Length;)
            {
                if(raw[i]==10){x=0;y++;i++;continue;}
                if(i+1>=raw.Length || raw[i]<0x81)throw new InvalidDataException("Unsupported message control; not silently discarded.");
                int code=(raw[i]<<8)|raw[i+1];i+=2;
                if(x==columns){x=0;y++;}
                int sx=left+x*16,sy=top+y*lineHeight;
                if(sx<0 || sx+16>640 || sy<0 || sy+14>480)throw new ArgumentOutOfRangeException("Message outside canvas.");
                byte[] glyph=glyphs[code];
                for(int row=0;row<14;row++)for(int col=0;col<16;col++)
                    if((glyph[row*2+col/8]&(128>>(col%8)))!=0)canvas[(sy+row)*640+sx+col]=foreground;
                x++;drawn++;
            }
            return drawn;
        }
    }
}
