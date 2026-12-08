using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // 1FD9:5624, called by drink port hint5C8A. Source WORD arithmetic and
    // signed IDIV are intentional, including abnormal wrapped coordinates.
    // Produces MESSAGE7E/7F then80/81 bytes; no RNG, cursor, wait or state writes.
    public sealed class JohnDrinkCoordinates
    {
        readonly JohnDrinkResources source;
        public JohnDrinkCoordinates(JohnDrinkResources resources)
        {
            if(resources==null)throw new ArgumentNullException("resources");
            source=resources;
        }
        byte[] Number(int message,int value)
        {
            byte[] raw=source.Message(message);var result=new List<byte>();int arguments=0;
            for(int i=0;i<raw.Length;i++)
            {
                byte b=raw[i];
                // A PAT trail may itself be '%': it is not a conversion.
                if(b>=0x81&&b<=0xd8)
                {
                    if(i+1>=raw.Length)throw new InvalidDataException("Drink coordinate PAT pair");
                    result.Add(b);result.Add(raw[++i]);
                }
                else if(b==37)
                {
                    if(i+1>=raw.Length||raw[++i]!=100||arguments++!=0)throw new InvalidDataException("Drink coordinate requires one %d");
                    result.AddRange(Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
                }
                else throw new NotSupportedException("Unrecovered drink coordinate format");
            }
            if(arguments!=1)throw new InvalidDataException("Missing drink coordinate number");
            return result.ToArray();
        }
        public byte[] Format(ushort x,ushort y)
        {
            short latitude=unchecked((short)(640-y));
            // 4D76 CWD/XOR/SUB gives the word absolute (8000 stays8000).
            // SHL3 truncates BEFORE CWD/IDIV57, not after the division.
            ushort magnitude=unchecked((ushort)(latitude<0?-latitude:latitude));
            short shifted=unchecked((short)(magnitude<<3));
            var result=new List<byte>(Number(latitude<0?0x7f:0x7e,shifted/57));
            short dividend=unchecked((short)(x+1981));
            int longitude=dividend%2160,message=0x80;
            // JLE is signed, and exactly1080 remains east. Negative signed
            // remainders are preserved rather than normalized onto a globe.
            if(longitude>1080){message=0x81;longitude=2160-longitude;}
            result.AddRange(Number(message,longitude/6));
            return result.ToArray();
        }
    }
}
