using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    public sealed class JohnProtagonistInformationResources
    {
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly byte[][] names;
        public JohnProtagonistInformationResources(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="9f43f54830428175898adb036787165835de087a3dacd24ae212847644bc9f82")throw new InvalidDataException("CD71 resources identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2PRINF1"||r.ReadUInt16()!=9)throw new InvalidDataException("CD71 bank header");
                byte[] menu=null;
                for(int i=0;i<9;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(raw.Length!=n)throw new EndOfStreamException();if(id==42)menu=raw;}
                if(menu==null||menu[0]!=4||menu[1]!=3)throw new InvalidDataException("MENU2A");
                names=new byte[3][];int at=2;
                for(int i=0;i<3;i++){names[i]=new byte[4];Array.Copy(menu,at,names[i],0,4);at+=4;if(menu[at++]!=0)throw new InvalidDataException("MENU2A terminator");}
                if(at!=menu.Length||r.ReadUInt16()!=16)throw new InvalidDataException("CD71 glyph count");
                for(int i=0;i<16;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}
                if(r.BaseStream.Position!=bank.Length)throw new InvalidDataException("CD71 tail");
            }
        }
        public byte[][] Names(){var result=new byte[3][];for(int i=0;i<3;i++)result[i]=(byte[])names[i].Clone();return result;}
        public byte[] Glyph(int code){byte[] g;return glyphs.TryGetValue(code,out g)?(byte[])g.Clone():null;}
    }
}
