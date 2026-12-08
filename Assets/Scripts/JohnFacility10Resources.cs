using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Only SNR1 slot10 initial/repeat59..5E; no later dialogue or portraits.
    public sealed class JohnFacility10Resources
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnFacility10Resources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="3bb663ca14eec86d014cc008e2ad283e73c84a5b707e614bec75332b61aadedd")throw new InvalidDataException("Facility10 bounded identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JF10E1"||r.ReadUInt16()!=6)throw new InvalidDataException("Facility10 header");
                for(int id=0x59;id<=0x5e;id++)
                {
                    if(r.ReadUInt16()!=id)throw new InvalidDataException("Facility10 source message order");
                    int len=r.ReadUInt16();if(len==0||len>255)throw new InvalidDataException("Facility10 message bound");
                    byte[] raw=r.ReadBytes(len);if(raw.Length!=len)throw new EndOfStreamException();messages.Add(id,raw);
                }
                if(r.ReadUInt16()!=62)throw new InvalidDataException("Facility10 glyph count");
                for(int i=0;i<62;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility10 tail");
            }
        }
        public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new ArgumentOutOfRangeException("id");return (byte[])raw.Clone();}
        public Dictionary<int,byte[]> Glyphs(){var result=new Dictionary<int,byte[]>();foreach(var g in glyphs)result.Add(g.Key,(byte[])g.Value.Clone());return result;}
    }
}
