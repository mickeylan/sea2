using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // User-authorized Windows SystemFonts.DefaultFont compatibility raster.
    // NOT F000 ROM evidence. Original Chinese PAT and graphics remain unchanged.
    public sealed class JohnWindowsAsciiFallback
    {
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public const string Provenance="Windows default font compatibility fallback; not original ROM";
        public JohnWindowsAsciiFallback(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="4b35ce63cfbc1fff42abdce7d31424ddd123097ad202c7210914e7b55ea31077")throw new InvalidDataException("Windows fallback raster identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2WINASC"||r.ReadByte()!=12)throw new InvalidDataException("Windows fallback format");
                for(int i=0;i<12;i++)glyphs.Add(r.ReadByte(),r.ReadBytes(8));
            }
        }
        public byte[] Glyph(int code)
        {
            byte[] rows;if(!glyphs.TryGetValue(code,out rows))throw new NotSupportedException("Windows fallback covers space/minus/digits only");
            return(byte[])rows.Clone();
        }
    }
}
