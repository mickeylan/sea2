using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Actual 56F5/57D8/5A46/595B records; formatting unknown AF1D is NOT guessed.
    public sealed class JohnCrewResources
    {
        readonly Dictionary<int,byte[]> records=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnCrewResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="aa8f528c7b7a76d0088e2764cecf1a109245b4a2cdf58239b6a977efac9e9675")throw new InvalidDataException("Crew source resource identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CREWR1"||r.ReadUInt16()!=23)throw new InvalidDataException("Crew source header");
                for(int i=0;i<23;i++)
                {
                    int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);
                    if(kind>2||n<1||n>=256||raw.Length!=n||Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Crew bounded source record");
                    records.Add((kind<<16)|id,raw);
                }
                if(r.ReadUInt16()!=70)throw new InvalidDataException("Crew PAT count");
                for(int i=0;i<70;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Crew source tail");
            }
        }
        byte[] Get(int kind,int id)
        {
            byte[] raw;if(id<0||id>65535||!records.TryGetValue((kind<<16)|id,out raw))throw new NotSupportedException("Unrecovered crew source record");
            return (byte[])raw.Clone();
        }
        public byte[] Message(int id){return Get(0,id);}
        public byte[] SourceFormat(int address){return Get(2,address);}
        public byte[] TableTitle(){return Get(1,0x2f);}
        public byte[] Glyph(int code)
        {
            byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Unrecovered crew PAT");return (byte[])g.Clone();
        }
        // FEA:4CBC: name, A1BB padding to17, A1BD="%4d/%4d", width26.
        // More than17 name bytes source-overflows its column: bounded UI refuses,
        // not a source eligibility gate. This does not supply unknown name glyphs.
        public byte[] TableRow(byte[] descriptorName,ushort crew,ushort capacity)
        {
            if(descriptorName==null)throw new ArgumentNullException("descriptorName");
            if(descriptorName.Length==0||descriptorName.Length>17||Array.IndexOf(descriptorName,(byte)0)>=0)throw new NotSupportedException("Crew descriptor name width not covered");
            for(int i=0;i<descriptorName.Length;i++){
                byte a=descriptorName[i];
                if(a>=0x81&&a<=0xd8){if(++i>=descriptorName.Length)throw new InvalidDataException("Crew descriptor name trail");}
                else if(a<32||a>=127)throw new NotSupportedException("Crew descriptor single-byte domain not covered");
            }
            string fields=unchecked((short)crew).ToString(CultureInfo.InvariantCulture).PadLeft(4)+"/"+unchecked((short)capacity).ToString(CultureInfo.InvariantCulture).PadLeft(4);
            if(fields.Length!=9)throw new NotSupportedException("Crew signed field exceeds source row width");
            var row=new List<byte>(descriptorName);while(row.Count<17)row.Add(32);row.AddRange(Encoding.ASCII.GetBytes(fields));return row.ToArray();
        }
    }
}
