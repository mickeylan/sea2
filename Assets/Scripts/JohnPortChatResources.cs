using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Only8E73/8CEB/TABLE86 referenced text and two sourceinitial actor names.
    // No portrait substitution or actor/name blanket exporter.
    public sealed class JohnPortChatResources
    {
        readonly Dictionary<int,byte[]> records=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnPortChatResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="5f9f630dde89815043e540cb4efff98e41fb29cd8f4294c183f546566509e806")throw new InvalidDataException("Original port chat resource identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2PCHAT1"||r.ReadUInt16()!=19)throw new InvalidDataException("Chat source header");
                for(int i=0;i<19;i++)
                {
                    int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);
                    if(kind>5||n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Chat bounded source record");
                    if(kind!=2&&Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Chat string NUL");
                    records.Add((kind<<16)|id,raw);
                }
                if(r.ReadUInt16()!=83)throw new InvalidDataException("Chat PAT count");
                for(int i=0;i<83;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Chat source tail");
            }
        }
        byte[] Get(int kind,int id){byte[] raw;if(id<0||id>65535||!records.TryGetValue((kind<<16)|id,out raw))throw new NotSupportedException("Unrecovered chat source record");return (byte[])raw.Clone();}
        public byte[] Message(int id){return Get(0,id);}
        public byte[] TableFormat(){return Get(1,0xa1a6);}
        public byte[] TableTitle(){return Get(5,6);}
        public byte[] GivenName(int actor){return Get(3,actor);}
        public byte[] Surname(int actor){return Get(4,actor);}
        public byte[] MenuRecord(int id){return Get(2,id);}
        public byte[][] MenuRows(int id)
        {
            byte[] raw=MenuRecord(id);var rows=new List<byte[]>();int start=2;
            for(int i=2;i<raw.Length;i++)if(raw[i]==0){var row=new byte[i-start];Array.Copy(raw,start,row,0,row.Length);rows.Add(row);start=i+1;}
            if(rows.Count!=raw[1]||start!=raw.Length)throw new InvalidDataException("Original chat menu rows");return rows.ToArray();
        }
        public byte[] TableRow(int actor)
        {
            // MAIN0FEA:4BB5 passes actor pointer and actor+0D to A1A6;
            // original format is %s8135%s, never a guessed separator/label.
            byte[] format=TableFormat(),given=GivenName(actor),surname=Surname(actor);
            var b=new List<byte>();int used=0;
            for(int i=0;i<format.Length;i++)
            {
                if(format[i]==37){if(++i>=format.Length||format[i]!=115||used>1)throw new InvalidDataException("Original TABLE86 %s format");b.AddRange(used++==0?given:surname);}
                else if(format[i]>=0x81){b.Add(format[i]);b.Add(format[++i]);}
                else b.Add(format[i]);
            }
            if(used!=2||b.Count!=given.Length+surname.Length+2)throw new InvalidDataException("Original TABLE86 byte width");return b.ToArray();
        }
        public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Missing chat PAT");return (byte[])g.Clone();}
    }
}
