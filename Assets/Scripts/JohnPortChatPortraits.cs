using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Only the two source-initial TABLE86 actors, never a substitute face.
    // Actor96 is original7BB5's two copies/three OR components, not LS11 decode.
    public sealed class JohnPortChatPortraits
    {
        readonly byte[] actor85,actor96;
        public JohnPortChatPortraits(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-", "").ToLowerInvariant()!="1921e4a4356fef1e2b1a687ca74dde0ee037e1b5f73c134a85a3cf1ca8549e37")throw new InvalidDataException("Bounded port chat portraits identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CHATF1"||r.ReadUInt16()!=85)throw new InvalidDataException("Port chat actor85");
                actor85=r.ReadBytes(5120);
                if(r.ReadUInt16()!=96)throw new InvalidDataException("Port chat actor96");
                actor96=r.ReadBytes(5120);
                if(actor85.Length!=5120||actor96.Length!=5120||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Port chat portrait bounds");
            }
        }
        public byte[] Portrait(int actor)
        {
            if(actor==85)return (byte[])actor85.Clone();
            if(actor==96)return (byte[])actor96.Clone();
            throw new NotSupportedException("Unrecovered port chat portrait; no substitution");
        }
    }
}
