using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Only D321/D18E referenced MESSAGE/DS strings and PAT glyphs; no economic owner.
    public sealed class JohnCountryInformationResources
    {
        readonly Dictionary<int,byte[]> records=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnCountryInformationResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="d42bd3789a03eeded14015b5c0fcdb355c073b6b65d6aa48312c2fe5d7b6e8fb")throw new InvalidDataException("Country information source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CTINF1"||r.ReadUInt16()!=24)throw new InvalidDataException("Country header");
                for(int i=0;i<24;i++)
                {
                    int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();
                    if(kind>2||n==0||n>=256)throw new InvalidDataException("Bounded country record");
                    byte[] raw=r.ReadBytes(n);if(raw.Length!=n||Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Country NUL/bounds");
                    records.Add((kind<<16)|id,raw);
                }
                if(r.ReadUInt16()!=74)throw new InvalidDataException("Country PAT count");
                for(int i=0;i<74;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Country tail");
            }
        }
        byte[] Get(int kind,int id)
        {byte[] raw;if(!records.TryGetValue((kind<<16)|id,out raw))throw new NotSupportedException("Unrecovered country record");return (byte[])raw.Clone();}
        public void LoadInformationPorts(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="902bbdc633ba40cdc3c4d9b790c48b414a9d0d96f93534ce53a1cebf4ae05606")throw new InvalidDataException("D321 country+4 place identity");
            var names=new Dictionary<int,byte[]>();var extraGlyphs=new Dictionary<int,byte[]>();byte[] reportName;
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CTLOC2"||r.ReadUInt16()!=6)throw new InvalidDataException("D321 places header");
                for(int i=0;i<6;i++){if(r.ReadByte()!=i)throw new InvalidDataException("Source country order");int port=r.ReadByte(),n=r.ReadUInt16();byte[] name=r.ReadBytes(n);if(n<2||n>=18||(n&1)!=0||name.Length!=n)throw new InvalidDataException("D321 place bounds");names.Add(port,name);}
                if(r.ReadUInt16()!=4)throw new InvalidDataException("D321 report6 length");reportName=r.ReadBytes(4);if(reportName.Length!=4)throw new EndOfStreamException();
                if(r.ReadUInt16()!=23)throw new InvalidDataException("D321 place glyph count");
                for(int i=0;i<23;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();extraGlyphs.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("D321 place tail");
            }
            records[(4<<16)|6]=reportName;
            foreach(var p in names)records[(3<<16)|p.Key]=p.Value;
            foreach(var p in extraGlyphs)glyphs[p.Key]=p.Value;
        }
        // Indexed by actual current country+4 PORT, never by country index.
        // Changed runtime locations not present in the bounded pack refuse.
        public byte[] InformationPort(int port){return Get(3,port);}
        public byte[] ReportCountry(int index){return index==6?Get(4,6):Country(index);}
        public byte[] Message(int id){return Get(0,id);}
        public byte[] FormatMessage(int id,params byte[][] arguments)
        {
            int expected=id==0x58?2:(id==0x355||id==0x59?1:0);
            if(arguments==null||arguments.Length!=expected)throw new ArgumentException("Country message argument count");
            foreach(byte[] a in arguments)if(a==null||a.Length==0||a.Length>=256||Array.IndexOf(a,(byte)0)>=0)throw new ArgumentException("Bounded non-NUL country argument");
            byte[] format=Message(id);var result=new List<byte>();int used=0;
            for(int i=0;i<format.Length;i++)
            {
                byte a=format[i];
                if(a>=128){if(i+1>=format.Length)throw new InvalidDataException("Country message PAT pair");result.Add(a);result.Add(format[++i]);}
                else if(a==37){if(i+1>=format.Length||format[++i]!=115||used>=arguments.Length)throw new NotSupportedException("Only source country %s");result.AddRange(arguments[used++]);}
                else result.Add(a);
            }
            if(used!=expected)throw new InvalidDataException("Country message source format count");
            return result.ToArray();
        }
        public byte[] Label(int address){return Get(1,address);}
        public byte[] Country(int index){if(index<0||index>=6)throw new ArgumentOutOfRangeException("index");return Get(2,index);}
        public byte[][] CountryRows(){var rows=new byte[6][];for(int i=0;i<6;i++)rows[i]=Country(i);return rows;}
        public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Missing country PAT");return (byte[])g.Clone();}
    }
}
