using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb5 file6c58..700b, record5 / original Traditional page2.
    public sealed class OriginalOpeningCharacterTwo
    {
        public const int Duration=3373;
        private readonly byte[][] pictures=new byte[8][];
        private readonly byte[] text;
        private readonly int[] phases=new int[26],xs=new int[26],ys=new int[26];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor,oldX,oldY;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningCharacterTwo(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<8;i++)pictures[i]=bank.Get(5,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(2,42,176),336,176);
            if(schedule==null || schedule.Length!=7564)throw new ArgumentException("Character2 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "45febcd49bc97d17aa8b3b2d216174aecf88c9643d83c6eab8369d7a685d0077")
                    throw new ArgumentException("Character2 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB5001" || r.ReadInt32()!=132 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Character2 schedule header.");
                foreach(int[] table in new[]{phases,xs,ys})for(int i=0;i<26;i++)table[i]=r.ReadInt16();
                events=new Event[132];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Character2 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:
                        Erase(raw);Copy(raw,pictures[phases[e.Arg]<4?1:2],xs[e.Arg],ys[e.Arg],96,96,phases[e.Arg]%4,3);
                        oldX=xs[e.Arg];oldY=ys[e.Arg];break;
                    case 5:Erase(raw);Copy(raw,pictures[0],7,232,96,96,-1,-1);break;
                    case 6:textReveal.Draw(raw,text,36,64,42,176);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:
                        int p=e.Arg/4,q=e.Arg%4;
                        planeReveal.DrawPlane(raw,pictures[p],p==3?11:23,p==3?48:64,p==3?58:15,p==3?280:120,q);break;
                    case 9:
                        int pic=e.Arg/4,plane=e.Arg%4;
                        Copy(raw,pictures[pic],pic==3?11:23,pic==3?48:64,pic==3?464:120,pic==3?280:120,plane,plane);break;
                    case 10:Copy(raw,pictures[5+e.Arg],26,112,48,16,-1,-1);break;
                    default:throw new InvalidDataException("Character2 unknown operation.");
                }
            }
            return changed;
        }
        private void Erase(byte[] raw)
        {for(int row=0;row<96;row++)for(int x=0;x<96;x++)raw[(oldY+40+row)*640+oldX*8+x]&=7;}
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
