using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Separate 869F compatibility raster. Never represents F000 BIOS ROM evidence.
    public sealed class JohnInformationAsciiFallback
    {
        public const string Provenance="Windows default font compatibility fallback; not original ROM";
        public const string Sha256="beb9584d0d61071407637794c7747f3b70aff19a5fdedafaadebf20fa4fad3e6";
        static readonly int[] Codes={32,45,46,48,49,50,51,52,53,54,55,56,57,58,65,77,80};
        readonly byte[] bank;readonly bool readableDigits;
        // Explicit modern readability option: fixed 5x7 pixels in the original
        // 8x8 cell (renderers still double rows to8x16). No font resampling.
        // The historical Windows bank remains authenticated and unchanged.
        static readonly byte[][] Digits={
            new byte[]{56,68,76,84,100,68,56,0},
            new byte[]{16,48,16,16,16,16,56,0},
            new byte[]{56,68,4,8,16,32,124,0},
            new byte[]{120,4,4,56,4,4,120,0},
            new byte[]{8,24,40,72,124,8,8,0},
            new byte[]{124,64,64,120,4,4,120,0},
            new byte[]{56,64,64,120,68,68,56,0},
            new byte[]{124,4,8,16,32,32,32,0},
            new byte[]{56,68,68,56,68,68,56,0},
            new byte[]{56,68,68,60,4,4,56,0}
        };
        public JohnInformationAsciiFallback(byte[] source):this(source,false){}
        public JohnInformationAsciiFallback(byte[] source,bool useReadableDigits)
        {
            if(source==null)throw new ArgumentNullException("source");
            using(var h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(source)).Replace("-", "").ToLowerInvariant()!=Sha256)
                    throw new InvalidDataException("Information compatibility raster identity");
            if(source.Length!=162 || System.Text.Encoding.ASCII.GetString(source,0,8)!="S2WININF" || source[8]!=17)
                throw new InvalidDataException("Information compatibility raster format");
            for(int i=0;i<Codes.Length;i++)if(source[9+9*i]!=Codes[i])throw new InvalidDataException("Information compatibility glyph order");
            bank=(byte[])source.Clone();readableDigits=useReadableDigits;
        }
        public byte[] Glyph(int code)
        {
            int i=Array.IndexOf(Codes,code);
            if(i<0)throw new NotSupportedException("Information fallback covers only 869F numeric/date/time ASCII");
            if(readableDigits&&code>=48&&code<=57)return (byte[])Digits[code-48].Clone();
            var glyph=new byte[8];Array.Copy(bank,10+9*i,glyph,0,8);return glyph;
        }
    }
}
