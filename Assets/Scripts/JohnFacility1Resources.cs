using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Raw source resources only. Headers are not a license to infer menu geometry.
    public sealed class JohnFacility1Resources
    {
        public const string Sha256 = "40ad60696768b6485ed734391d0aacdb1ad0eda7c2e6f75af975affc41cc5c7e";
        readonly Dictionary<int, byte[]> menus = new Dictionary<int, byte[]>();
        readonly Dictionary<int, byte[]> messages = new Dictionary<int, byte[]>();
        readonly Dictionary<int, byte[]> glyphs = new Dictionary<int, byte[]>();
        static readonly int[] MenuIds = {15,14,13,12,11,10,44,45};
        static readonly int[] MessageIds = {0x92,0x93,0x141,0x142,0x143,0x144,0x145,0x14a,0x14b,
            0x18e,0x18f,0x190,0x191,0x192,0x193,0x194,0x195,0x196,0x197,0x198,
            0x215,0x216,0x217,0x218,0x219,0x21a};
        public JohnFacility1Resources(byte[] source)
        {
            if(source==null)throw new ArgumentNullException("source");
            byte[] bank=(byte[])source.Clone();
            using(var hash=SHA256.Create())
                if(BitConverter.ToString(hash.ComputeHash(bank)).Replace("-", "").ToLowerInvariant()!=Sha256)
                    throw new InvalidDataException("Facility1 resource SHA256 mismatch");
            using(var stream=new MemoryStream(bank,false))using(var r=new BinaryReader(stream))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2F1RES1" || r.ReadUInt16()!=8 || r.ReadUInt16()!=26)
                    throw new InvalidDataException("Facility1 resource header");
                r.ReadBytes(108); // Three pinned source digests and original byte lengths; covered by bank SHA.
                ReadRecords(r,0,MenuIds,menus);
                ReadRecords(r,1,MessageIds,messages);
                int count=r.ReadUInt16();
                for(int i=0;i<count;i++)
                {
                    int code=r.ReadUInt16();r.ReadUInt16();r.ReadUInt32();
                    glyphs.Add(code,r.ReadBytes(28));
                }
                if(count!=186 || stream.Position!=stream.Length)throw new InvalidDataException("Facility1 glyph coverage/tail");
            }
        }
        static void ReadRecords(BinaryReader r,int kind,int[] ids,Dictionary<int,byte[]> target)
        {
            foreach(int id in ids)
            {
                if(r.ReadByte()!=kind || r.ReadUInt16()!=id)throw new InvalidDataException("Facility1 record order");
                r.ReadUInt32();r.ReadBytes(kind==0?4:2);
                int length=checked((int)r.ReadUInt32());byte[] raw=r.ReadBytes(length);
                if(raw.Length!=length || length==0 || raw[length-1]!=0)throw new InvalidDataException("Facility1 record bounds/NUL");
                target.Add(id,raw);
            }
        }
        static byte[] Copy(Dictionary<int,byte[]> records,int id)
        {
            byte[] raw;if(!records.TryGetValue(id,out raw))throw new NotSupportedException("Facility1 resource not extracted: "+id.ToString("X"));
            return (byte[])raw.Clone();
        }
        public byte[] MenuRecord(int id) { return Copy(menus,id); }
        public byte[][] MenuRows(int id)
        {
            byte[] raw=MenuRecord(id);var rows=new List<byte[]>();int start=2;
            for(int i=2;i<raw.Length;i++)if(raw[i]==0)
            {byte[] row=new byte[i-start];Array.Copy(raw,start,row,0,row.Length);rows.Add(row);start=i+1;}
            return rows.ToArray(); // Preserve all original rows, including explicit exit rows and spaces.
        }
        public byte[] Message(int id)
        {
            byte[] raw=Copy(messages,id);Array.Resize(ref raw,raw.Length-1);return raw;
        }
        public byte[] PlainMessage(int id)
        {
            byte[] raw=Message(id);
            foreach(byte value in raw)if(value==0x25)throw new NotSupportedException("Format source message parameters before drawing");
            return raw;
        }
        public byte[] Glyph(int code) { return Copy(glyphs,code); }
    }
}
