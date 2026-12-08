using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Source7BB5 two COPY/three OR owners. No random calls or fallback portraits.
    public sealed class JohnGeneratedPortraits
    {
        public const string Sha256="9fb66e94321744b086d38970705b2d3d2412ed1daa30b92f4eeb97b69c17084a";
        static readonly int[] Sizes={792,1128,432,576,456}, Counts={8,8,8,4,8}, Dest={0,792,504,696,1080};
        readonly byte[][][] parts=new byte[7][][];
        public JohnGeneratedPortraits(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!=Sha256)throw new InvalidDataException("Generated portrait identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2GENPF1"||r.ReadUInt16()!=252)throw new InvalidDataException("Generated portrait header");
                for(int s=0;s<7;s++)
                {
                    parts[s]=new byte[5][];
                    for(int c=0;c<5;c++)
                    {
                        parts[s][c]=new byte[Sizes[c]*Counts[c]];
                        for(int i=0;i<Counts[c];i++)
                        {
                            if(r.ReadByte()!=s||r.ReadByte()!=c||r.ReadByte()!=i||r.ReadUInt16()!=Sizes[c]||r.ReadUInt16()!=Dest[c])throw new InvalidDataException("Generated component layout");
                            byte[] raw=r.ReadBytes(Sizes[c]);if(raw.Length!=Sizes[c])throw new EndOfStreamException();
                            Array.Copy(raw,0,parts[s][c],i*Sizes[c],raw.Length);
                        }
                    }
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Generated portrait tail");
            }
        }
        public byte[] Portrait(ushort face,int style)
        {
            if(style<0||style>=7)throw new NotSupportedException("Generated portrait style outside source rand7 domain");
            int[] selected={face&7,(face>>3)&7,(face>>8)&7,(face>>6)&3,(face>>11)&7};
            byte[] planes=new byte[1920];
            for(int c=0;c<5;c++)
            {
                int from=selected[c]*Sizes[c];
                if(c<2)Array.Copy(parts[style][c],from,planes,Dest[c],Sizes[c]);
                else for(int i=0;i<Sizes[c];i++)planes[Dest[c]+i]|=parts[style][c][from+i];
            }
            byte[] pixels=new byte[5120];
            for(int y=0;y<80;y++)for(int x=0;x<64;x++)
            {
                int cell=3*(y*8+x/8),bit=128>>(x%8),color=0;
                for(int p=0;p<3;p++)if((planes[cell+p]&bit)!=0)color|=1<<p;
                pixels[y*64+x]=(byte)color;
            }
            return pixels;
        }
    }
}
