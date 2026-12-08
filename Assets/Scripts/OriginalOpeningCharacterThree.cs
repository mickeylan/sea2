using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb6 file700c..743f, record6 / original Traditional page3.
    public sealed class OriginalOpeningCharacterThree
    {
        public const int Duration=3744;
        private readonly byte[][] pictures=new byte[8][];
        private readonly byte[] text;
        private readonly int[] phases=new int[19],xs=new int[19],ys=new int[19];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor,oldX,oldY;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningCharacterThree(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<8;i++)pictures[i]=bank.Get(6,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(3,42,192),336,192);
            if(schedule==null || schedule.Length!=8530)throw new ArgumentException("Character3 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "58fc100abd7b1fcf67bb589352ff0b5dc21dce991900018aab732290a9bdc630")
                    throw new ArgumentException("Character3 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB6001" || r.ReadInt32()!=150 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Character3 schedule header.");
                foreach(int[] table in new[]{phases,xs,ys})for(int i=0;i<19;i++)table[i]=r.ReadInt16();
                events=new Event[150];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Character3 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:Animate(raw,xs[e.Arg],ys[e.Arg],phases[e.Arg]<4?1:2,phases[e.Arg]%4);break;
                    case 3:Animate(raw,58,176,1,e.Arg%4);break;
                    case 5:Erase(raw);Copy(raw,pictures[0],58,176,56,64,-1,-1);break;
                    case 6:textReveal.Draw(raw,text,6,64,42,192);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:
                        int p=e.Arg/4,q=e.Arg%4;
                        planeReveal.DrawPlane(raw,pictures[p],p==3?11:45,p==3?48:80,p==3?58:12,p==3?280:120,q);break;
                    case 9:
                        int pic=e.Arg/4,plane=e.Arg%4;
                        Copy(raw,pictures[pic],pic==3?11:45,pic==3?48:80,pic==3?464:96,pic==3?280:120,plane,plane);break;
                    case 10:Copy(raw,pictures[5+e.Arg],47,128,48,16,-1,-1);break;
                    default:throw new InvalidDataException("Character3 unknown operation.");
                }
            }
            return changed;
        }
        private void Animate(byte[] raw,int x,int y,int pic,int plane)
        {Erase(raw);Copy(raw,pictures[pic],x,y,56,64,plane,3);oldX=x;oldY=y;}
        private void Erase(byte[] raw)
        {for(int row=0;row<64;row++)for(int x=0;x<56;x++)raw[(oldY+40+row)*640+oldX*8+x]&=7;}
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
