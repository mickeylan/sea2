using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // MESSAGE96 source stream formatting only; no fake font, C7 or price-choice result.
    public sealed class JohnPostedQuote
    {
        readonly byte[] format;
        readonly Dictionary<int,byte[]> names=new Dictionary<int,byte[]>();
        public JohnPostedQuote(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            string sha;using(var h=SHA256.Create())sha=BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant();
            bool catalog=sha=="7e2dd561b5c8bfd736715de309c9b871c2257a78b8cdce362327a6f46fe13bf6";
            if(!catalog&&sha!="b3f08aad1906d3cb60b723d167fd8d39d54ed40cca09031b74d014580a05a219")throw new InvalidDataException("Posted quote source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                r.ReadBytes(8);int f=r.ReadUInt16();
                if(catalog)
                {
                    format=r.ReadBytes(f);int count=r.ReadUInt16();
                    for(int i=0;i<count;i++){int good=r.ReadUInt16(),n=r.ReadUInt16();names.Add(good,r.ReadBytes(n));}
                }
                else {int n=r.ReadUInt16();format=r.ReadBytes(f);names.Add(11,r.ReadBytes(n));}
            }
        }
        public byte[] FormatCurrentGood11(int price){return FormatGood(11,price);}
        public byte[] FormatGood(int good,int price)
        {
            // Legacy bounded positive-price API; raw AX callers use FormatGoodWord.
            if(price<1||price>32767)throw new NotSupportedException("Use raw word API outside positive signed-price range");
            return FormatGoodWord(good,(ushort)price);
        }
        public byte[] FormatGoodWord(int good,ushort priceWord)
        {
            byte[] name;if(!names.TryGetValue(good,out name))throw new NotSupportedException("Good name outside verified catalog");
            // 24B8B pushes AX, MESSAGE96 %d consumes signed16, including8000=-32768.
            int price=unchecked((short)priceWord);
            var result=new List<byte>();byte[] digits=System.Text.Encoding.ASCII.GetBytes(price.ToString(CultureInfo.InvariantCulture));
            for(int i=0;i<format.Length;i++)
            {
                byte c=format[i];
                if(c>=128){result.Add(c);result.Add(format[++i]);}
                else if(c==37)
                {byte spec=format[++i];if(spec==115)result.AddRange(name);else if(spec==100)result.AddRange(digits);else throw new InvalidDataException("MESSAGE96 format");}
                else result.Add(c);
            }
            return result.ToArray();
        }
    }
}
