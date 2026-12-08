using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // 595B indexed projection only. Caller MUST own A730/99E8 palette and490B;
    // this does not admit hiring, charge money or publish crew/CB0.
    public sealed class JohnCrewHireProjection
    {
        readonly JohnCrewResources source;readonly byte[] picture,grid,defaultName,title;
        readonly Dictionary<int,byte[]> nameGlyphs=new Dictionary<int,byte[]>();
        readonly Func<byte,byte[]> ascii;
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnCrewHireProjection(Func<string,byte[]> load,Func<byte,byte[]> font)
        {
            if(load==null||font==null)throw new ArgumentNullException();ascii=font;source=new JohnCrewResources(load("john-crew-resources.bytes"));
            byte[] bank=load("john-crew-hire-projection.bytes");Hash(bank,"cf15080557348ea8b77589100e29c73d6410075b57810ff518859db171fcf466");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CRHPR1"||r.ReadUInt16()!=0||r.ReadUInt16()!=0x21||r.ReadUInt16()!=128||r.ReadUInt16()!=96)throw new InvalidDataException("Crew595B header");title=r.ReadBytes(r.ReadUInt16());defaultName=r.ReadBytes(r.ReadUInt16());picture=r.ReadBytes(128*96);int n=r.ReadUInt16();for(int i=0;i<n;i++)nameGlyphs.Add(r.ReadUInt16(),r.ReadBytes(28));if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Crew595B tail");}
            byte[] g=load("john-goods-grid.bytes");Hash(g,"34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50");grid=new byte[368*152];Array.Copy(g,8,grid,0,grid.Length);
            byte[] names=load("john-shiptable-text.bytes");Hash(names,"b9e38d2a71f045212bc4326ffbbff7534c638dbd2f0d04d7c25deae2851297ae");
            using(var r=new BinaryReader(new MemoryStream(names,false))){r.ReadBytes(8);int t=r.ReadUInt16(),n=r.ReadUInt16();r.ReadBytes(t);r.ReadBytes(n);n=r.ReadUInt16();for(int i=0;i<n;i++){int code=r.ReadUInt16();byte[] glyph=r.ReadBytes(28);if(!nameGlyphs.ContainsKey(code))nameGlyphs.Add(code,glyph);}}
        }
        static void Hash(byte[] b,string expected){using(var h=SHA256.Create())if(b==null||BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Crew595B resource identity");}
        static int Word(byte[] s,int at){return s[at]|s[at+1]<<8;}
        static byte[] Name(byte[] s,int at,int max){var b=new List<byte>();for(int i=0;i<max;i++){if(s[at+i]==0)return b.ToArray();b.Add(s[at+i]);}throw new NotSupportedException("Crew595B bounded name terminator");}
        static bool Equal(byte[] a,byte[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
        // Source4194 unknown conversion emits its original byte, consumes no arg.
        byte[] Format(int address,byte[] text,params short[] numbers)
        {
            byte[] raw=source.SourceFormat(address);var b=new List<byte>();int arg=0;
            for(int i=0;i<raw.Length;i++){
                byte c=raw[i];if(c!=37){b.Add(c);continue;}
                if(++i==raw.Length)throw new InvalidDataException("Crew595B conversion");int width=0;while(raw[i]>=48&&raw[i]<=57){width=width*10+raw[i++]-48;if(i>=raw.Length)throw new InvalidDataException("Crew595B width");}
                if(raw[i]==115){if(text==null)throw new InvalidDataException("Crew595B string argument");b.AddRange(text);}
                else if(raw[i]==100){if(arg>=numbers.Length)throw new InvalidDataException("Crew595B numeric argument");b.AddRange(Encoding.ASCII.GetBytes(numbers[arg++].ToString(CultureInfo.InvariantCulture).PadLeft(width)));}
                else b.Add(raw[i]);
            }
            if(arg!=numbers.Length)throw new InvalidDataException("Crew595B unused argument");return b.ToArray();
        }
        public byte[] RankTitle(){return (byte[])title.Clone();}
        public void Draw(byte[] canvas,byte[] state,int slot,int lineStep)
        {
            if(canvas==null||canvas.Length!=307200||state==null||state.Length!=65536||slot<0||slot>=10)throw new ArgumentException("Crew595B canvas/DS/slot");
            int fleet=Word(state,0xc2d4),at=fleet+43+9*slot,detail=0x52d4+30*slot;
            if(state[0x12b5]!=0||state[0x1267]!=0||fleet!=0x2e76||Word(state,0x5892+18)!=30||state[at+7]!=0||(state[at+8]&0x30)!=0x10||state[0x5892+15]!=5||state[detail+27]!=0||state[0xc2d6]!=0)throw new NotSupportedException("Crew595B measured player0/rank0/type5/captain0 domain only");
            byte[] captain=Name(state,0x12b6,32);if(!Equal(captain,defaultName))throw new NotSupportedException("Crew595B captain name glyph domain not recovered");
            int crew=Word(state,at),a=unchecked((ushort)(state[detail+9]*crew))/100,b=unchecked((ushort)(state[detail+8]*crew))/100,other=unchecked((ushort)(crew-b-a));
            int type=state[0x5892+15],shipType=0x5e28+12*type; // 5C8E:B0 0C (decimal12)
            var formatted=new List<byte>();formatted.AddRange(Format(0xaef2,Name(state,0x5892,15)));formatted.AddRange(Format(0xaef8,captain));formatted.AddRange(Format(0xaf07,null));formatted.AddRange(Format(0xaf1d,null,unchecked((short)a),unchecked((short)b),unchecked((short)other)));formatted.AddRange(Format(0xaf2f,null,(short)state[shipType+5]));
            byte[] next=(byte[])canvas.Clone();for(int y=0;y<152;y++)Array.Copy(grid,y*368,next,(176+y)*640+104,368);for(int y=0;y<96;y++)Array.Copy(picture,y*128,next,(200+y)*640+128,128);
            int xByte=34,yPos=144,color=0;var run=new List<byte>();JohnPostedQuoteCursor last=null;byte[] textBytes=formatted.ToArray();
            for(int i=0;i<=textBytes.Length;i++){
                if(i<textBytes.Length&&textBytes[i]!=27){run.Add(textBytes[i]);continue;}
                if(run.Count>0){last=new JohnPostedQuoteCursor(run.ToArray(),lineStep,34,53,xByte,yPos);foreach(var cell in last.Cells){byte[] glyph;bool wide=cell.WidthBytes==2;if(wide){if(!nameGlyphs.TryGetValue(cell.Code,out glyph))glyph=source.Glyph(cell.Code);}else glyph=ascii((byte)cell.Code);if(glyph==null||glyph.Length!=(wide?28:8))throw new NotSupportedException("Crew595B glyph dimensions");int px=cell.XByte*8,py=cell.Y+40;if(px+(wide?16:8)>640||py+16>480)throw new NotSupportedException("Crew595B text bounds");for(int yy=0;yy<(wide?14:16);yy++)for(int xx=0;xx<(wide?16:8);xx++){bool ink=wide?(glyph[yy*2+xx/8]&(128>>(xx%8)))!=0:(glyph[yy/2]&(128>>xx))!=0;next[(py+yy)*640+px+xx]=(byte)(ink?color:7);}}xByte=last.XByte;yPos=last.Y;run.Clear();}
                if(i<textBytes.Length){if(i+2>=textBytes.Length||textBytes[++i]!=67||(textBytes[i+1]!=48&&textBytes[i+1]!=54))throw new NotSupportedException("Crew595B source ESC control");color=textBytes[++i]-48;}
            }
            Array.Copy(next,canvas,canvas.Length);Cursor=last;
        }
    }
}
