using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Raw original glyph diagnostics, not Simplified-localized production text.
    public sealed class OpeningTextBank
    {
        private readonly byte[] font;
        private readonly byte[][] names=new byte[11][],bodies=new byte[11][];
        public OpeningTextBank(byte[] bank)
        {
            if(bank==null || bank.Length!=174217)throw new ArgumentException("Text bank length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-", "").ToLowerInvariant()!=
                    "bb08289b3fb1e823c45a3b1a69f08f238236308df1965fe31ab1fd7aef9dcbdf")
                    throw new ArgumentException("Text bank identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(bank)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2OPTXT1" || r.ReadInt32()!=11)
                    throw new ArgumentException("Text bank header.");
                font=r.ReadBytes(173112);
                for(int p=0;p<11;p++)
                {int n=r.ReadUInt16(),b=r.ReadUInt16();names[p]=r.ReadBytes(n);bodies[p]=r.ReadBytes(b);}
                if(r.BaseStream.Position!=bank.Length)throw new ArgumentException("Text bank trailing bytes.");
            }
        }
        public byte[] Glyph(int code)
        {
            int hi=code>>8,lo=code&255,slot,tail;
            if(hi==0x82 && lo>=0xa0 && lo<=0xf3)slot=((lo+0x60)&255)+0xeb;
            else
            {
                if(lo>=0x30 && lo<=0x39)tail=lo-0x30+1;
                else if(lo>=0x41 && lo<=0x5a)tail=lo-0x41+11;
                else if(lo>=0x61 && lo<=0x7a)tail=lo-0x61+37;
                else if(lo>=0x80 && lo<=0xfd)tail=lo-0x80+63;
                else throw new ArgumentException("Unverified opening glyph code.");
                if(hi==0x81)slot=tail;
                else if(hi>=0x92 && hi<=0xaf)slot=(hi-0x92)*188+590+tail;
                else throw new ArgumentException("Unverified opening glyph page.");
            }
            if(slot<1 || slot>6086)throw new ArgumentException("Opening font slot bounds.");
            int offset=(slot-1)*28+((slot-1)/18)*8;
            byte[] result=new byte[28];Buffer.BlockCopy(font,offset,result,0,28);return result;
        }
        public byte[] Render(int page,int columns,int rows)
        {
            if(page<0 || page>=11 || columns<4 || columns>80 || rows<32 || rows>400)
                throw new ArgumentException("Opening page bounds.");
            byte[] canvas=new byte[columns*rows*4];int x=0,y=0;
            RenderString(canvas,names[page],columns,rows,ref x,ref y,true,false);
            y+=36;if(page==5 || page==6 || page==8 || page==9)y=0;x=0;
            RenderString(canvas,bodies[page],columns,rows,ref x,ref y,false,page==8 || page==9);
            return canvas;
        }
        private void RenderString(byte[] canvas,byte[] text,int cols,int rows,ref int x,ref int y,bool name,bool era)
        {
            for(int i=0;i<text.Length;i++)
            {
                if(text[i]==10){y+=name?36:20;x=0;continue;}
                int code=text[i];
                if(code>=0x81 && code<=0xd8)
                {if(++i>=text.Length)throw new ArgumentException("Truncated opening glyph.");code=code*256+text[i];}
                else throw new ArgumentException("Unverified ASCII opening path.");
                byte[] glyph=Glyph(code);
                if(name){OpeningGlyphCanvas.Draw(canvas,cols,rows,x,y,glyph);x+=4;}
                else{OpeningGlyphCanvas.DrawBody(canvas,cols,rows,x,y,glyph,era);x+=2;}
            }
        }
    }
}
