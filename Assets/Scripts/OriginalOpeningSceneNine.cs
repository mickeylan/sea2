using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb9 file7c7e..7eaf: two nibble-selected sprite groups, then record9/page6.
    public sealed class OriginalOpeningSceneNine
    {
        public const int Duration=2403;
        private readonly byte[][] pictures=new byte[11][];
        private readonly byte[] text;
        private readonly int[] motion=new int[16];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningSceneNine(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<11;i++)pictures[i]=bank.Get(9,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(6,40,104),320,104);
            if(schedule==null || schedule.Length!=4304)throw new ArgumentException("Scene9 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "2d269c1981e5ef1788e21e4a85097923df322cc7384e38def600dc79e31ed789")
                    throw new ArgumentException("Scene9 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB9001" || r.ReadInt32()!=76 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Scene9 schedule header.");
                for(int i=0;i<16;i++)motion[i]=r.ReadUInt16();
                events=new Event[76];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Scene9 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:
                        int low=motion[e.Arg]&15,high=(motion[e.Arg]>>4)&15;
                        if(low!=15)Copy(raw,pictures[low],27,72,72,40,-1);
                        if(high!=15)Copy(raw,pictures[5+high],17,200,80,48,-1);
                        break;
                    case 6:textReveal.Draw(raw,text,36,128,40,104);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:planeReveal.DrawPlane(raw,pictures[10],11,48,58,280,e.Arg);break;
                    case 9:Copy(raw,pictures[10],11,48,464,280,e.Arg);break;
                    default:throw new InvalidDataException("Scene9 unknown operation.");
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
