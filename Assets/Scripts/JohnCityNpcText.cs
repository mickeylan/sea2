using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // MAIN64C6 parameter selection. Uses the caller's retained DS, never template
    // substitutions or changes to NPC population, clock, contact counter or flags.
    public sealed class JohnCityNpcText
    {
        readonly Dictionary<int,byte[]> bodies=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> constants=new Dictionary<int,byte[]>();
        readonly Dictionary<int,int> pointers=new Dictionary<int,int>();
        public JohnCityNpcText(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="323f3faef9469ee0c859229b4c363f1ba6149e3f7bad4f9ef23da5b88220dbd5")throw new InvalidDataException("Remaining NPC bank identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2NMSG02")throw new InvalidDataException("Remaining NPC header");
                int count=r.ReadUInt16();if(count!=18)throw new InvalidDataException("Remaining NPC count");
                for(int i=0;i<count;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(raw.Length!=n)throw new EndOfStreamException();bodies.Add(id,raw);}
                count=r.ReadUInt16();if(count!=173)throw new InvalidDataException("Remaining NPC glyph count");
                for(int i=0;i<count;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                count=r.ReadUInt16();if(count!=45)throw new InvalidDataException("NPC constant strings");
                for(int i=0;i<count;i++){int p=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(raw.Length!=n||n==0)throw new InvalidDataException("NPC constant string");constants.Add(p,raw);}
                count=r.ReadUInt16();if(count!=17)throw new InvalidDataException("NPC constant pointers");
                for(int i=0;i<count;i++)pointers.Add(r.ReadUInt16(),r.ReadUInt16());
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Remaining NPC tail");
            }
        }
        byte[] ConstantString(int at){byte[] raw;if(!constants.TryGetValue(at,out raw))throw new NotSupportedException("NPC immutable string outside packed scope");return raw;}
        int ConstantPointer(int at){int pointer;if(!pointers.TryGetValue(at,out pointer))throw new NotSupportedException("NPC immutable pointer outside packed scope");return pointer;}
        static int Word(byte[] s,int at){return s[at]|s[at+1]<<8;}
        static byte[] String(byte[] s,int at)
        {
            var raw=new List<byte>();
            for(int i=0;i<128;i++){int p=(at+i)&65535;if(s[p]==0)return raw.ToArray();raw.Add(s[p]);}
            throw new NotSupportedException("NPC DS string exceeds bounded128");
        }
        byte[] Format(int id,params byte[][] args)
        {
            byte[] raw=bodies[id];var result=new List<byte>();int arg=0;
            for(int i=0;i<raw.Length;)
            {
                if(raw[i]==37&&i+1<raw.Length&&raw[i+1]==115)
                {if(arg>=args.Length)throw new InvalidDataException("Missing original NPC argument");result.AddRange(args[arg++]);i+=2;}
                else if(raw[i]>=0x81){if(i+1>=raw.Length)throw new InvalidDataException("Truncated NPC glyph");result.Add(raw[i++]);result.Add(raw[i++]);}
                else result.Add(raw[i++]);
            }
            if(arg!=args.Length)throw new InvalidDataException("Unused NPC argument");
            return result.ToArray();
        }
        public byte[] Resolve(int contact,byte[] state,out int message)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("Retained64K DS required");
            int port=state[0xcae],descriptor=0x5f54+22*port,detail=0x6a80+37*port;
            // Assets and initialization currently close only Lisbon. No name fallback.
            if(port!=0)throw new NotSupportedException("Remaining NPC parameter bank is port0 only");
            byte[] raw;
            if(contact==3)
            {
                int index=0;while(index<5&&state[0x7f74+index]==255)index++;
                if(index==5){message=0x281;raw=Format(message);}
                else{message=0x280;int record=(state[0x7f74+index]+40)&255;raw=Format(message,String(state,0x5892+22*record));}
            }
            else if(contact==4){message=0x26f+(state[descriptor+0x15]&7);raw=Format(message);}
            else if(contact==5)
            {
                int type=state[descriptor+0x15]&7;bool capital=false;
                for(int i=0;i<6;i++)if(state[0x117a+32*i+10]==port){capital=true;break;}
                byte[] name=String(state,descriptor+4),subtype=ConstantString(ConstantPointer(0x8de+2*type));
                if(capital){message=0x243;raw=Format(message,subtype,name);}
                else if(type==6){message=0x245;raw=Format(message,name);}
                else{message=0x244;raw=Format(message,subtype,ConstantString((state[descriptor+0x15]&128)!=0?0x8b0c:0x8b13),name);}
            }
            else if(contact==7)
            {message=0x26e;int actor=Word(state,0xc2ce),type=state[(actor+0x31)&65535]&15;raw=Format(message,ConstantString(ConstantPointer(0x8de+2*type)));}
            else if(contact==8)
            {
                message=0x268;int value=state[detail+0x1a];var joined=new List<byte>(Format(0x268));
                joined.AddRange(value==255?Format(0x26a):Format(0x269,ConstantString(ConstantPointer(0x728+2*value))));raw=joined.ToArray();
            }
            else throw new ArgumentOutOfRangeException("contact");
            Validate(raw);return raw;
        }
        public void Validate(byte[] raw)
        {
            if(raw==null)throw new ArgumentNullException("raw");int x=0,y=0;
            for(int i=0;i<raw.Length;)
            {
                if(raw[i]==10){x=0;y++;i++;continue;}
                if(raw[i]<0x81||i+1>=raw.Length)throw new NotSupportedException("Unsupported original NPC control");
                int code=raw[i]*256+raw[i+1];i+=2;if(!glyphs.ContainsKey(code))throw new NotSupportedException("NPC glyph not in authorized parameter bank: "+code.ToString("x4"));
                if(x==16){x=0;y++;}if(y>=5)throw new NotSupportedException("NPC page requires unclosed scrolling");x++;
            }
        }
        public byte[] Glyph(int code){return (byte[])glyphs[code].Clone();}
        public int Draw(byte[] canvas,byte[] raw)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("NPC canvas");Validate(raw);int x=0,y=0,n=0;
            for(int i=0;i<raw.Length;)
            {
                if(raw[i]==10){x=0;y++;i++;continue;}if(x==16){x=0;y++;}
                byte[] g=glyphs[raw[i]*256+raw[i+1]];i+=2;
                for(int dy=0;dy<14;dy++)for(int dx=0;dx<16;dx++)if((g[2*dy+dx/8]&(128>>(dx%8)))!=0)canvas[(216+24*y+dy)*640+144+16*x+dx]=0;
                x++;n++;
            }
            return n;
        }
    }
}
