using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    public sealed class JohnDrinkDynamicPat
    {
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnDrinkDynamicPat(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="5b1a36ebecb9a623974ab870cc392031792c7e47621c4968017a41796ed564a9")throw new InvalidDataException("Drink dynamic PAT identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2DRPAT1"||r.ReadUInt16()!=19)throw new InvalidDataException("Drink dynamic PAT header");for(int i=0;i<19;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Drink dynamic PAT tail");}
        }
        public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b))throw new NotSupportedException("Unrecovered drink dynamic PAT");return (byte[])b.Clone();}
    }
}
