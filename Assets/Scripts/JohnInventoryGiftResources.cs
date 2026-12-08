using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Required natural-career item52 only. Other items must be recovered before admission.
    public sealed class JohnInventoryGiftResources
    {
        public const string Sha256="bf3ba1334200357539e77a13b073e86bb54f9078b828b74c29751ce43d154630";
        readonly byte[][] text=new byte[4][];
        readonly byte[] icon;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnInventoryGiftResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!=Sha256)throw new InvalidDataException("Inventory gift resource identity");
            using(var stream=new MemoryStream(bank,false))using(var r=new BinaryReader(stream)){
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2IGFT01"||r.ReadUInt16()!=52)throw new InvalidDataException("Inventory gift header");
                for(int i=0;i<4;i++)text[i]=r.ReadBytes(r.ReadUInt16());icon=r.ReadBytes(2304);
                int count=r.ReadUInt16();for(int i=0;i<count;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(count!=20||stream.Position!=stream.Length)throw new InvalidDataException("Inventory gift tail");
            }
        }
        public byte[] Text(int id){return (byte[])text[id].Clone();}
        public byte[] Icon(){return (byte[])icon.Clone();}
        public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Unrecovered inventory gift PAT "+code.ToString("X4"));return (byte[])g.Clone();}
        public void ValidateItem(byte[] ds,int id)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            if(id!=52)throw new NotSupportedException("Unrecovered inventory gift item "+id);
            // Name/icon/category determine the authenticated presentation; value18 remains live business data.
            int at=0x8248+20*id;byte[] name=Text(1);for(int i=0;i<name.Length;i++)if(ds[at+i]!=name[i])throw new NotSupportedException("Changed inventory gift name");
            if(ds[at+name.Length]!=0||ds[at+15]!=38||(ds[at+19]&15)!=10)throw new NotSupportedException("Changed inventory gift presentation");
        }
    }
}
