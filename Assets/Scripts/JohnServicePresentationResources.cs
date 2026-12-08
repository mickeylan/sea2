using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Required row4 MSG138 and DS8B6A only. No business state or eligibility changes.
    public sealed class JohnServicePresentationResources
    {
        readonly byte[] message,header;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        static void Identity(byte[] b,string expected)
        {
            if(b==null)throw new ArgumentNullException("source");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Service presentation source identity");
        }
        public JohnServicePresentationResources(byte[] supplement,byte[] headerFormat)
        {
            Identity(supplement,"2304dbf54c7864d50a03601185461b09ecee0a6818a0d3c7b922271c81273199");
            Identity(headerFormat,"859329501d8f83ec3e3dd9da1e3ef62d4e3f35de7c50f21f2408b9fdff05a58c");
            header=(byte[])headerFormat.Clone();
            using(var s=new MemoryStream(supplement,false))using(var r=new BinaryReader(s))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SVMSG1"||r.ReadUInt16()!=0x138)throw new InvalidDataException("Service message header");
                int n=r.ReadUInt16();message=r.ReadBytes(n);if(message.Length!=n)throw new InvalidDataException("Service message bounds");
                int count=r.ReadUInt16();if(count!=16)throw new InvalidDataException("Service glyph count");
                for(int i=0;i<count;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new InvalidDataException("Service glyph bounds");glyphs.Add(code,g);}
                if(s.Position!=s.Length)throw new InvalidDataException("Service resource tail");
            }
        }
        public byte[] EmptyServiceGiftMessage(){return (byte[])message.Clone();}
        public byte[] Header(byte[] name)
        {
            if(name==null)throw new ArgumentNullException("name");
            // Source 4BAD receives one C string pointer: stop at NUL, never interpret its contents as a format.
            int n=Array.IndexOf(name,(byte)0);if(n<0)n=name.Length;
            byte[] raw=new byte[header.Length-2+n];Array.Copy(header,0,raw,0,2);Array.Copy(name,0,raw,2,n);Array.Copy(header,4,raw,2+n,header.Length-4);return raw;
        }
        public byte[] Glyph(int code)
        {
            byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Unrecovered service presentation PAT "+code.ToString("X"));return (byte[])g.Clone();
        }
    }
}
