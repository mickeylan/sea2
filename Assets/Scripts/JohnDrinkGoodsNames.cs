using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    public sealed class JohnDrinkGoodsNames
    {
        readonly Dictionary<int,byte[]> names=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnDrinkGoodsNames(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="b8b955f054f8c14c70fed98855500e8e72d7dec65d5e8e0b4f7d9a85032b7f98")throw new InvalidDataException("Drink goods source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2DRGDS1"||r.ReadUInt16()!=4)throw new InvalidDataException("Drink goods header");for(int i=0;i<4;i++){int id=r.ReadUInt16();r.ReadUInt16();int n=r.ReadUInt16();byte[] b=r.ReadBytes(n);if(n>=256||b.Length!=n)throw new InvalidDataException("Drink goods string");names.Add(id,b);}if(r.ReadUInt16()!=17)throw new InvalidDataException("Drink goods PAT count");for(int i=0;i<17;i++){int code=r.ReadUInt16();byte[] b=r.ReadBytes(28);if(b.Length!=28)throw new EndOfStreamException();glyphs.Add(code,b);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Drink goods tail");}
        }
        public byte[] Name(int id){byte[] b;if(!names.TryGetValue(id,out b))throw new NotSupportedException("Unrecovered drink commodity name");return (byte[])b.Clone();}
        public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b))throw new NotSupportedException("Unrecovered drink score/commodity PAT");return (byte[])b.Clone();}
    }
}
