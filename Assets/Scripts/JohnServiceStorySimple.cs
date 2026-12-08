using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Complete bounded719F paths only: WORD D74=5/9/10. Other paths remain limits,
    // never disabled as an invented original eligibility rule. No state or RNG writes.
    public sealed class JohnServiceStorySimple
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public static int MessageFor(byte[] state)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("Story information DS64K");
            int type=state[0xd74]|state[0xd75]<<8;
            if(type==9)return 0x24a;if(type==10)return 0x24b;if(type==5)return 0x24d;
            throw new NotSupportedException("Service719F story type presentation not yet admitted");
        }
        public JohnServiceStorySimple(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="764c91f5912eb8da258636a1edf717a4604eff46834d7f6565cf4dc256750ddf")throw new InvalidDataException("Simple719F source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVST01"||r.ReadUInt16()!=3)throw new InvalidDataException("Simple719F header");
                foreach(int id in new[]{0x24a,0x24b,0x24d})
                {
                    if(r.ReadUInt16()!=id)throw new InvalidDataException("Simple719F message order");
                    int n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n==0||n>=256||raw.Length!=n)throw new InvalidDataException("Simple719F string");messages.Add(id,raw);
                }
                if(r.ReadUInt16()!=43)throw new InvalidDataException("Simple719F PAT count");
                for(int i=0;i<43;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Simple719F tail");
            }
        }
        public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Simple719F message");return (byte[])raw.Clone();}
        public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Simple719F PAT");return (byte[])raw.Clone();}
    }
    //719F type11: inventory scan uses byte subtraction BEFORE equality; owned item
    // messages3FA/3FB have no490B. Missing item uses24C/24D with strict490B.
    public sealed class JohnServiceStoryItem
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnServiceStoryItem(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="a0d5d803a2efe6029eda975d1eb0ceca33d4a4760b9cf6c7e6e1efa337549acf")throw new InvalidDataException("Item719F source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVIT01"||r.ReadUInt16()!=3)throw new InvalidDataException("Item719F header");
                foreach(int id in new[]{0x24c,0x3fa,0x3fb}){if(r.ReadUInt16()!=id)throw new InvalidDataException("Item719F order");int n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n==0||n>=256||raw.Length!=n)throw new InvalidDataException("Item719F string");messages.Add(id,raw);}
                if(r.ReadUInt16()!=40)throw new InvalidDataException("Item719F PAT count");
                for(int i=0;i<40;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Item719F tail");
            }
        }
        public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Item719F message");return (byte[])raw.Clone();}
        public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Item719F PAT");return (byte[])raw.Clone();}
        public static int MessageFor(byte[] state,out byte[] name)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("Item719F DS64K");
            if((state[0xd74]|state[0xd75]<<8)!=11)throw new NotSupportedException("Item719F WORD type");
            name=null;
            for(int i=0;i<20;i++){
                int id=state[0x2e57+i],message=unchecked((byte)(id-state[0xd8c]))==246?0x3fa:id==state[0xd8c]?0x3fb:0;
                if(message==0)continue;
                name=ItemName(state,id);return message;
            }
            return (state[0xd8a]|state[0xd8b]<<8)==255?0x24c:0x24d;
        }
        public static byte[] ItemName(byte[] state,int id)
        {
            if(state==null||state.Length!=65536||id<0||id>255)throw new ArgumentException("Item719F name source");
            int at=0x8248+20*id,n=0;while(n<20&&state[at+n]!=0)n++;
            if(n==20)throw new NotSupportedException("Item719F unterminated name presentation");
            byte[] name=new byte[n];Array.Copy(state,at,name,0,n);return name;
        }
        public static void CompleteImmediate(byte[] state,int message)
        {
            if(message!=0x3fa&&message!=0x3fb)throw new InvalidOperationException("Item719F immediate message");
            if(message==0x3fb&&(state[0xcb0]&64)==0){int at=JohnServiceRecipient.Pointer(state);state[at+15]=(byte)Math.Min((int)state[at+15]+10,100);state[0xcb0]|=64;}
        }
    }
    public sealed class JohnServiceStoryLocation
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnServiceStoryLocation(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="1d3a15599b60e4d4535d64f24195e1cdec6e39e40fcfac877ad0864f039ca87c")throw new InvalidDataException("Location719F source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVLC01"||r.ReadUInt16()!=6)throw new InvalidDataException("Location719F header");
                foreach(int id in new[]{0x249,0x24e,0x24f,0x250,0x251,0x252}){if(r.ReadUInt16()!=id)throw new InvalidDataException("Location719F order");int n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n==0||n>=256||raw.Length!=n)throw new InvalidDataException("Location719F string");messages.Add(id,raw);}
                if(r.ReadUInt16()!=24)throw new InvalidDataException("Location719F PAT count");
                for(int i=0;i<24;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Location719F tail");
            }
        }
        public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Location719F message");return (byte[])raw.Clone();}
        public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Location719F PAT");return (byte[])raw.Clone();}
        internal static byte[] Name(byte[] ds,int at){var b=new List<byte>();for(int i=0;i<18;i++){if(ds[at+i]==0)return b.ToArray();b.Add(ds[at+i]);}throw new NotSupportedException("Location719F descriptor name presentation");}
        internal static byte[] StringArgument(byte[] raw,byte[] argument)
        {
            var b=new List<byte>();int count=0;
            for(int i=0;i<raw.Length;i++){
                byte ch=raw[i];if(ch>=0x81&&ch<=0xd8){if(++i==raw.Length)throw new InvalidDataException("Location719F PAT pair");b.Add(ch);b.Add(raw[i]);}
                else if(ch==37){if(++i==raw.Length||raw[i]!=115||count++!=0)throw new InvalidDataException("Location719F one string argument");b.AddRange(argument);}else b.Add(ch);
            }
            if(count!=1)throw new InvalidDataException("Location719F missing argument");return b.ToArray();
        }
        public byte[] Page(byte[] ds,JohnDrinkResources country,out int message)
        {
            if(ds==null||ds.Length!=65536||country==null)throw new ArgumentException("Location719F owners");
            int type=ds[0xd74]|ds[0xd75]<<8;if(type!=7&&type!=8)throw new NotSupportedException("Location719F only7/8 source ABI closed");
            if(ds[0xcae]==ds[0xd8a]){message=0x249;return Message(message);}
            int index=ds[0xd8c]|ds[0xd8d]<<8;if(index>6)throw new NotSupportedException("Location719F country string presentation");
            byte[] pointers=country.SourceData(0x8de);byte[] nation=country.SourceString(pointers[2*index]|pointers[2*index+1]<<8);
            int at=0x5f54+22*ds[0xd8a];message=index<4?0x24f:0x250;
            var page=new List<byte>(StringArgument(Message(message),nation));page.AddRange(StringArgument(Message(0x251),Name(ds,at+4)));
            page.AddRange(new JohnDrinkCoordinates(country).Format((ushort)(ds[at]|ds[at+1]<<8),(ushort)(ds[at+2]|ds[at+3]<<8)));page.AddRange(Message(0x252));return page.ToArray();
        }
    }
    //719F type1. Pure page selection, caller alone draws once with150 AFTER
    // the selector restore; all possible pages must preflight before92/payment.
    public sealed class JohnServiceStoryRelation
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnServiceStoryRelation(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="33ae441295012acccc934d7020c97fcda52c6f3fc0a18d7acb42084abaee8441")throw new InvalidDataException("Relation719F source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVRL01"||r.ReadUInt16()!=8)throw new InvalidDataException("Relation719F header");
                foreach(int id in new[]{0x189,0x18a,0x18b,0x18c,0x18d,0x18f,0x191,0x192}){if(r.ReadUInt16()!=id)throw new InvalidDataException("Relation719F order");int n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n==0||n>=256||raw.Length!=n)throw new InvalidDataException("Relation719F string");messages.Add(id,raw);}
                if(r.ReadUInt16()!=29)throw new InvalidDataException("Relation719F PAT count");
                for(int i=0;i<29;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Relation719F tail");
            }
        }
        public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Relation719F message");return (byte[])raw.Clone();}
        public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Relation719F PAT");return (byte[])raw.Clone();}
        public static bool SameCity(byte[] ds){return ds[0xcae]==ds[0xd8a];}
        public byte[] Success(byte[] ds,JohnDrinkResources countries)
        {
            int at=0x5f54+22*ds[0xd8a],detail=0x6a80+37*ds[0xd8a],country=ds[detail+33];
            if(country>12)throw new NotSupportedException("Relation719F country appendix presentation");
            var page=new List<byte>(JohnServiceStoryLocation.StringArgument(Message(0x191),JohnServiceStoryLocation.Name(ds,at+4)));
            page.AddRange(country<8?countries.Message(0x181+country):Message(0x181+country));page.AddRange(Message(0x192));return page.ToArray();
        }
        public byte[] Page(byte[] ds,JohnDrinkResources countries,JohnServiceStoryLocation location,int roll,out int message)
        {
            if(ds==null||ds.Length!=65536||countries==null||location==null||(ds[0xd74]|ds[0xd75]<<8)!=1)throw new ArgumentException("Relation719F owners/type");
            if(SameCity(ds)){message=0x249;return location.Message(message);}
            if(roll<0||roll>=150)throw new ArgumentOutOfRangeException("roll");
            int actor=ds[0xc2ce]|ds[0xc2cf]<<8;if(actor>65536-50)throw new NotSupportedException("Relation719F actor pointer");
            int recipient=JohnServiceRecipient.Pointer(ds);
            if(ds[actor+34]+ds[recipient+15]>roll||(ds[actor+49]&16)!=0){message=0x191;return Success(ds,countries);}
            message=0x18f;return Message(message);
        }
    }
    public sealed class JohnServiceStoryGoods
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnServiceStoryGoods(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="617b2ca9cf9511b205f67dbed4a8b1d2e6c85f2e9a15c412ea8218f1c1ccc7e0")throw new InvalidDataException("Goods719F source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVGD01"||r.ReadUInt16()!=3)throw new InvalidDataException("Goods719F header");
                foreach(int id in new[]{0xca,0xcb,0x190}){if(r.ReadUInt16()!=id)throw new InvalidDataException("Goods719F order");int n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n==0||n>=256||raw.Length!=n)throw new InvalidDataException("Goods719F string");messages.Add(id,raw);}
                if(r.ReadUInt16()!=25)throw new InvalidDataException("Goods719F PAT count");
                for(int i=0;i<25;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Goods719F tail");
            }
        }
        public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Goods719F message");return (byte[])raw.Clone();}
        public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Goods719F PAT");return (byte[])raw.Clone();}
        static int Word(byte[] ds,int at){return ds[at]|ds[at+1]<<8;}
        public static int Find(byte[] ds,out bool port)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Goods719F DS64K");int good=Word(ds,0xd8c);port=true;
            //738D uses signed JLE on product10*byte versus current WORD stock.
            for(int i=0;i<40;i++){int at=0x6a80+37*i;if(ds[at+26]==good&&10*ds[at+27]<=unchecked((short)Word(ds,at)))return i;}
            port=false;int selected=255;
            //Source continues all descending records after a match: lowest wins.
            for(int i=12;i>=0;i--)for(int j=0;j<9;j++)if(ds[0x78f4+128*i+110+j]==good){selected=i;break;}
            return selected;
        }
        static byte[] TwoStrings(byte[] raw,byte[] first,byte[] second)
        {
            var b=new List<byte>();int count=0;for(int i=0;i<raw.Length;i++){
                byte ch=raw[i];if(ch>=0x81&&ch<=0xd8){if(++i==raw.Length)throw new InvalidDataException("Goods719F PAT pair");b.Add(ch);b.Add(raw[i]);}
                else if(ch==37){if(++i==raw.Length||raw[i]!=115||count>1)throw new InvalidDataException("Goods719F two string args");b.AddRange(count++==0?first:second);}else b.Add(ch);
            }if(count!=2)throw new InvalidDataException("Goods719F missing args");return b.ToArray();
        }
        public byte[] Success(byte[] ds,JohnDrinkResources countries,JohnServiceStoryRelation relation,out int message,JohnServiceGoodsNames names=null)
        {
            bool port;int found=Find(ds,out port);if(found==255){message=0x18f;return relation.Message(message);}
            int good=Word(ds,0xd8c);byte[] name;
            if(names!=null)name=names.Name(good);
            else{byte[] pointers=countries.SourceData(0x728);if(good>=pointers.Length/2)throw new NotSupportedException("Goods719F goods-name presentation not recovered");name=countries.SourceString(pointers[good*2]|pointers[good*2+1]<<8);}
            if(port){message=0x190;return TwoStrings(Message(message),name,JohnServiceStoryLocation.Name(ds,0x5f54+22*found+4));}
            message=0xca;var page=new List<byte>(JohnServiceStoryLocation.StringArgument(Message(message),name));page.AddRange(found<8?countries.Message(0x181+found):relation.Message(0x181+found));page.AddRange(Message(0xcb));return page.ToArray();
        }
        public byte[] Page(byte[] ds,JohnDrinkResources countries,JohnServiceStoryRelation relation,int roll,out int message,JohnServiceGoodsNames names=null)
        {
            if(ds==null||ds.Length!=65536||countries==null||relation==null||(Word(ds,0xd74)!=2&&Word(ds,0xd74)!=6))throw new ArgumentException("Goods719F owners/type");
            if(roll<0||roll>=150)throw new ArgumentOutOfRangeException("roll");int actor=Word(ds,0xc2ce);if(actor>65536-50)throw new NotSupportedException("Goods719F actor pointer");int recipient=JohnServiceRecipient.Pointer(ds);
            if(ds[actor+34]+ds[recipient+15]>roll||(ds[actor+49]&16)!=0)return Success(ds,countries,relation,out message,names);
            message=0x18f;return relation.Message(message);
        }
    }
    // All46 required DS0728 names. Name3 mixes1.PAT with authentic2.PAT
    // C94C (source4554 slot4722); neither string nor glyph is substituted.
    public sealed class JohnServiceGoodsNames
    {
        readonly Dictionary<int,byte[]> names=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnServiceGoodsNames(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="6ee3d5aa90bd1a0c909a4b6508252d623cac394392617be796eafddfe7eeeeef")throw new InvalidDataException("Service goods names source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVGDN1"||r.ReadUInt16()!=46)throw new InvalidDataException("Service goods names header");
                for(int i=0;i<46;i++){if(r.ReadUInt16()!=i)throw new InvalidDataException("Service goods names order");r.ReadUInt16();int n=r.ReadUInt16();byte[] b=r.ReadBytes(n);if(n==0||n>=128||b.Length!=n)throw new InvalidDataException("Service goods names string");names.Add(i,b);}
                if(r.ReadUInt16()!=84)throw new InvalidDataException("Service goods names PAT count");
                for(int i=0;i<84;i++){int code=r.ReadUInt16();byte[] b=r.ReadBytes(28);if(b.Length!=28)throw new EndOfStreamException();glyphs.Add(code,b);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Service goods names tail");
            }
        }
        public byte[] Name(int id){byte[] b;if(!names.TryGetValue(id,out b))throw new NotSupportedException("Service goods name presentation not recovered");return (byte[])b.Clone();}
        public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b))throw new NotSupportedException("Service goods name PAT");return (byte[])b.Clone();}
    }
}
