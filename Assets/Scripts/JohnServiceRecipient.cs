using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Resolve the current AEEE record; never replace live fields with an init template.
    public sealed class JohnServiceRecipient
    {
        readonly Dictionary<int,byte[]> portraits=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        public JohnServiceRecipient(byte[] entranceBank)
        {
            if(entranceBank==null)throw new ArgumentNullException("entranceBank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(entranceBank)).Replace("-","").ToLowerInvariant()!="34c5433eaef4ee2d96f12bcc2b6d15bfc7aafefb4cc182b2b7a0da6b45578e5f")throw new InvalidDataException("Service recipient source identity");
            using(var s=new MemoryStream(entranceBank,false))using(var r=new BinaryReader(s)){
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JFENT1")throw new InvalidDataException("Entrance header");
                int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(15232);}
                n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}
                n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                n=r.ReadUInt16();for(int i=0;i<n;i++)portraits.Add(r.ReadUInt16(),r.ReadBytes(5120));
                if(s.Position!=s.Length)throw new InvalidDataException("Entrance tail");
            }
        }
        public static int Pointer(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            int p=ds[0xaeee]|ds[0xaeef]<<8;if(p==0||p>65536-19)throw new NotSupportedException("Live service recipient required");return p;
        }
        public byte[] Name(byte[] ds)
        {
            int at=Pointer(ds);var name=new List<byte>();
            for(int i=0;i<19;i++){if(ds[at+i]==0)return name.ToArray();name.Add(ds[at+i]);}
            throw new NotSupportedException("Service name missing source terminator");
        }
        public byte[] Portrait(byte[] ds)
        {
            int p=Pointer(ds);
            // Source5C18(0) gives first19-byte record2BDE; caller uses signed difference/19+97.
            short difference=unchecked((short)(p-0x2bde));int index=97+difference/19;
            byte[] face;if(!portraits.TryGetValue(index,out face))throw new NotSupportedException("Service recipient portrait not recovered: "+index);
            return (byte[])face.Clone();
        }
        public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Service recipient PAT not recovered");return (byte[])g.Clone();}
    }
}
