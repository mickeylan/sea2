using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Bounded 6186/6009 source strings and PAT. No implicit dynamic-name fallback.
    public sealed class JohnDrinkResources
    {
        readonly Dictionary<int,byte[]> records=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnDrinkResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="72ce8343a2e2d92937eaecb89d3807a70d5c283bb0146751197b5dc02ca40340")throw new InvalidDataException("Drink source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2DRINK1"||r.ReadUInt16()!=60)throw new InvalidDataException("Drink source header");
                for(int i=0;i<60;i++)
                {
                    int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);
                    if((kind!=0&&kind!=2&&kind!=3)||n>=256||raw.Length!=n)throw new InvalidDataException("Drink source record");
                    if(kind!=3&&Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Drink source string terminator");
                    records.Add((kind<<16)|id,raw);
                }
                if(r.ReadUInt16()!=164)throw new InvalidDataException("Drink PAT count");
                for(int i=0;i<164;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Drink source tail");
            }
        }
        byte[] Get(int kind,int id){byte[] b;if(id<0||id>65535||!records.TryGetValue((kind<<16)|id,out b))throw new NotSupportedException("Unrecovered drink source record");return (byte[])b.Clone();}
        public byte[] Message(int id){return Get(0,id);}
        public byte[] SourceString(int pointer){return Get(2,pointer);}
        public byte[] SourceData(int pointer){return Get(3,pointer);}
        public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b))throw new NotSupportedException("Unrecovered drink PAT");return (byte[])b.Clone();}
    }
}
