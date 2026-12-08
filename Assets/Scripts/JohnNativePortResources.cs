using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Bounded MENU9 / 80A1 resource prerequisite, not a native business owner.
    public sealed class JohnNativePortResources
    {
        readonly Dictionary<int,byte[]> records=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnNativePortResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="5ef04768b2d4f1ad96b592094edbf28d4c243eb92fb860f38b43ef7b5c698ee2")throw new InvalidDataException("Native port source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2NPORT1"||r.ReadUInt16()!=13)throw new InvalidDataException("Native port header");
                for(int i=0;i<13;i++)
                {
                    int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();
                    if(kind>2||n==0||n>=256)throw new InvalidDataException("Native port bounded record");
                    byte[] raw=r.ReadBytes(n);if(raw.Length!=n)throw new EndOfStreamException();
                    if(kind!=2&&Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Native port string NUL");
                    if(kind==2&&(id!=9||n!=23||raw[0]!=6||raw[1]!=3||raw[n-1]!=0))throw new InvalidDataException("Native MENU9 record");
                    records.Add((kind<<16)|id,raw);
                }
                if(r.ReadUInt16()!=40)throw new InvalidDataException("Native port PAT count");
                for(int i=0;i<40;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Native port tail");
            }
        }
        byte[] Get(int kind,int id){byte[] raw;if(id<0||id>65535||!records.TryGetValue((kind<<16)|id,out raw))throw new NotSupportedException("Unrecovered native port record");return (byte[])raw.Clone();}
        public void LoadPrefix(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="9da4b8d3efe5448a73fb19f8b5b44381f9a62f876fdbcff7f2cbf3c877ef9306")throw new InvalidDataException("Native port prefix identity");
            var messages=new Dictionary<int,byte[]>();var font=new Dictionary<int,byte[]>();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2NPRFX1"||r.ReadUInt16()!=12)throw new InvalidDataException("Native prefix header");
                for(int i=0;i<12;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n<1||n>=256||raw.Length!=n||Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Native prefix bounded string");messages.Add(id,raw);}
                if(r.ReadUInt16()!=64)throw new InvalidDataException("Native prefix PAT count");
                for(int i=0;i<64;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();font.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Native prefix tail");
            }
            // No partial publication on a failed parse. Existing fixed bank remains valid.
            foreach(var p in messages)records[p.Key]=p.Value;
            foreach(var p in font)glyphs[p.Key]=p.Value;
        }
        public void LoadStorage(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="e83f80ed0d18aaa4effb31aca5a6b0363b5b78f9db00f574af27dc2f83454400")throw new InvalidDataException("Port storage source identity");
            var extra=new Dictionary<int,byte[]>();var font=new Dictionary<int,byte[]>();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2PSTOR1"||r.ReadUInt16()!=25)throw new InvalidDataException("Storage header");
                for(int i=0;i<25;i++)
                {
                    int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);
                    if(kind>2||n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Storage bounded record");
                    if(kind!=2&&Array.IndexOf(raw,(byte)0)>=0)throw new InvalidDataException("Storage NUL");
                    if(kind==2&&(id!=8||n!=23||raw[0]!=6||raw[1]!=3||raw[n-1]!=0))throw new InvalidDataException("Original MENU8");
                    extra.Add((kind<<16)|id,raw);
                }
                if(r.ReadUInt16()!=88)throw new InvalidDataException("Storage PAT count");
                for(int i=0;i<88;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();font.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Storage tail");
            }
            foreach(var p in extra)records[p.Key]=p.Value;
            foreach(var p in font)glyphs[p.Key]=p.Value;
        }
        public byte[] StorageMenuRecord(){return Get(2,8);}
        public byte[][] StorageMenuRows()
        {
            byte[] raw=StorageMenuRecord();var rows=new List<byte[]>();int start=2;
            for(int i=2;i<raw.Length;i++)if(raw[i]==0){var row=new byte[i-start];Array.Copy(raw,start,row,0,row.Length);rows.Add(row);start=i+1;}
            if(rows.Count!=3||start!=raw.Length)throw new InvalidDataException("Storage MENU8 rows");return rows.ToArray();
        }
        public byte[] Message(int id){return Get(0,id);}
        public byte[] Label(int id){return Get(1,id);}
        public byte[] MenuRecord(){return Get(2,9);}
        public byte[][] MenuRows()
        {
            byte[] raw=MenuRecord();var rows=new List<byte[]>();int start=2;
            for(int i=2;i<raw.Length;i++)if(raw[i]==0){var row=new byte[i-start];Array.Copy(raw,start,row,0,row.Length);rows.Add(row);start=i+1;}
            if(rows.Count!=3||start!=raw.Length)throw new InvalidDataException("Native MENU9 rows");return rows.ToArray();
        }
        public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Missing native port PAT");return (byte[])g.Clone();}
    }
}
