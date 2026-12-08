using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb7 file7440..7880, original page4. No Simplified replacement yet.
    public sealed class OriginalOpeningCharacterFour
    {
        public const int Duration=3413;
        private readonly byte[][] pictures=new byte[8][];
        private readonly byte[] text;
        private readonly int[] phases=new int[31],xs=new int[31],ys=new int[31];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor,oldX,oldY;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningCharacterFour(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<8;i++)pictures[i]=bank.Get(7,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(4,38,240),304,240);
            if(schedule==null || schedule.Length!=9274)throw new ArgumentException("Character4 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "7eeb834134dfad360337ee487bd1a8853af64ca86706cc092e32cac419cf9eb9")
                    throw new ArgumentException("Character4 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB7001" || r.ReadInt32()!=162 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Character4 schedule header.");
                foreach(int[] table in new[]{phases,xs,ys})for(int i=0;i<31;i++)table[i]=r.ReadInt16();
                events=new Event[162];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Character4 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:Animate(raw,48,16,(e.Arg&7)<4?1:2,e.Arg%4);break;
                    case 3:Animate(raw,xs[e.Arg],ys[e.Arg],phases[e.Arg]<4?1:2,phases[e.Arg]%4);break;
                    case 5:Erase(raw);Copy(raw,pictures[0],18,232,136,136,-1,-1);break;
                    case 6:textReveal.Draw(raw,text,36,64,38,240);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:
                        int p=e.Arg/4,q=e.Arg%4;
                        planeReveal.DrawPlane(raw,pictures[p],p==3?11:20,48,p==3?58:13,p==3?296:128,q);break;
                    case 9:
                        int pic=e.Arg/4,plane=e.Arg%4;
                        Copy(raw,pictures[pic],pic==3?11:20,48,pic==3?464:104,pic==3?296:128,plane,plane);break;
                    case 10:Copy(raw,pictures[5+e.Arg],25,88,48,16,-1,-1);break;
                    default:throw new InvalidDataException("Character4 unknown operation.");
                }
            }
            return changed;
        }
        private void Animate(byte[] raw,int x,int y,int pic,int plane)
        {Erase(raw);Copy(raw,pictures[pic],x,y,136,136,plane,3);oldX=x;oldY=y;}
        private void Erase(byte[] raw)
        {for(int row=0;row<136;row++)for(int x=0;x<136;x++)raw[(oldY+40+row)*640+oldX*8+x]&=7;}
        private static void Copy(byte[] raw,byte[] source,int xb,int y,int width,int height,int sp,int dp)
        {
            for(int row=0;row<height;row++)for(int x=0;x<width;x++)
            {
                int d=(y+40+row)*640+xb*8+x,s=source[row*width+x];
                raw[d]=sp<0?(byte)s:(byte)((raw[d] & ~(1<<dp))|(((s>>sp)&1)<<dp));
            }
        }
    }
}
