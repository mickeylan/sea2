using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb8 file7881..7c7d: record8/page5. Mapping is not inferred from callback number.
    public sealed class OriginalOpeningSceneEight
    {
        public const int Duration=2900;
        private readonly byte[][] pictures=new byte[15][];
        private readonly byte[] text;
        private readonly int[] slots=new int[8];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningSceneEight(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<15;i++)pictures[i]=bank.Get(8,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(5,40,64),320,64);
            if(schedule==null || schedule.Length!=7424)throw new ArgumentException("Scene8 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "5b50ecda133818ef5f08a50838bf5a885949f346e7984fc4d223aa4cf158574e")
                    throw new ArgumentException("Scene8 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB8001" || r.ReadInt32()!=132 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Scene8 schedule header.");
                for(int i=0;i<8;i++)slots[i]=r.ReadUInt16();
                events=new Event[132];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Scene8 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:
                        for(int group=0;group<3;group++)
                        {
                            int x=group==0?42:group==1?45:53,y=group==0?96:group==1?176:88;
                            bool visible=e.Arg>group*8-1 && e.Arg<25+group*8;
                            if(visible)Copy(raw,pictures[slots[e.Arg&7]],x,y,64,64,-1);
                            else OriginalOpeningReveal.EraseLowPlanes(raw,x,y,8,64);
                        }
                        break;
                    case 6:textReveal.Draw(raw,text,6,176,40,64);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:planeReveal.DrawPlane(raw,pictures[5],11,48,58,280,e.Arg);break;
                    case 9:Copy(raw,pictures[5],11,48,464,280,e.Arg);break;
                    case 10:Copy(raw,pictures[6+e.Arg],43,120,48,16,-1);break;
                    case 11:Copy(raw,pictures[9+e.Arg],46,192,48,24,-1);break;
                    case 12:Copy(raw,pictures[12+e.Arg],55,112,48,16,-1);break;
                    default:throw new InvalidDataException("Scene8 unknown operation.");
                }
            }
            return changed;
        }
        private static void Copy(byte[] raw,byte[] source,int xb,int y,int width,int height,int plane)
        {
            for(int row=0;row<height;row++)for(int x=0;x<width;x++)
            {
                int d=(y+40+row)*640+xb*8+x,s=source[row*width+x];
                raw[d]=plane<0?(byte)s:(byte)((raw[d] & ~(1<<plane))|(s & (1<<plane)));
            }
        }
    }
}
