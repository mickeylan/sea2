using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    public sealed class JohnPortMessages
    {
        readonly Dictionary<int,byte[]> texts=new Dictionary<int,byte[]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnPortMessages(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="a2fdc8da2149f0c2445e72c023a6dfe0f51adf614f6c253eb519a4dab1ff44c1")throw new InvalidDataException("Port MESSAGE/PAT identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2PORTM1"||r.ReadUInt16()!=9)throw new InvalidDataException("Port header");
                for(int i=0;i<9;i++){int id=r.ReadUInt16();texts.Add(id,r.ReadBytes(r.ReadUInt16()));}
                int n=r.ReadUInt16();if(n!=51)throw new InvalidDataException("Port glyph count");
                for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Port trailing bytes");
            }
        }
        public byte[] Glyph(int code)
        {byte[] g;return glyphs.TryGetValue(code,out g)?(byte[])g.Clone():null;}
        public byte[] Format(int message,params ushort[] words)
        {
            byte[] raw;if(!texts.TryGetValue(message,out raw))throw new NotSupportedException("Port message not exported");
            var result=new List<byte>();int arg=0;
            for(int i=0;i<raw.Length;i++)
            {
                byte b=raw[i];
                if(b>=128){result.Add(b);result.Add(raw[++i]);continue;}
                if(b!=37){result.Add(b);continue;}
                byte spec=raw[++i];if((spec!=100&&spec!=117)||words==null||arg>=words.Length)throw new ArgumentException("Port printf word");
                int value=spec==100?(short)words[arg]:(int)words[arg];arg++;
                result.AddRange(Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
            }
            if(words!=null&&arg!=words.Length)throw new ArgumentException("Unused port format words");
            return result.ToArray(); // Bounded renderer input excludes source NUL.
        }
    }
}
