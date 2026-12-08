using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // cb3 source634e..67ae. Original Traditional text; conditional IRQ timeline.
    public sealed class OriginalOpeningCharacter
    {
        public const int Duration=2492;
        private readonly byte[][] pictures=new byte[11][];
        private readonly byte[] text;
        private readonly int[] live=new int[7],start=new int[7],baseY=new int[7],end=new int[7],endY=new int[7];
        private readonly int[] previousX=new int[7],previousY=new int[7],slots=new int[25];
        private sealed class Event { public int Irq,Op,Arg;public byte[] Palette; }
        private readonly Event[] events;
        private int cursor;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningCharacter(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<11;i++)pictures[i]=bank.Get(3,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(0,36,216),288,216);
            if(schedule==null || schedule.Length!=7192)throw new ArgumentException("Character schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "cb1d4a6552278653f4e3264c6d7dc736aa916293c3d12784b871a89a692753b1")
                    throw new ArgumentException("Character schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB3001" || r.ReadInt32()!=126 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Character schedule header.");
                foreach(int[] table in new[]{live,start,baseY,end,endY})for(int i=0;i<7;i++)table[i]=r.ReadInt16();
                for(int i=0;i<25;i++)slots[i]=r.ReadInt16();
                events=new Event[126];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Character bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:
                        Array.Clear(raw,0,raw.Length);
                        CopyPlane(raw,pictures[5],11,48,464,280,0,3);break;
                    case 2:
                        for(int i=0;i<7;i++)
                        {
                            OriginalOpeningReveal.EraseLowPlanes(raw,previousX[i],previousY[i],4,32);
                            if(live[i]>=start[i])
                            {
                                int y;
                                if(live[i]>=end[i]){live[i]=end[i];y=endY[i];}
                                else y=baseY[i]+(start[i]-live[i])*(baseY[i]-endY[i])/(end[i]-start[i]);
                                OriginalOpeningReveal.OrSprite(raw,pictures[slots[e.Arg]],live[i],y,32,32);
                                previousX[i]=live[i];previousY[i]=y;
                            }
                            live[i]+=2;
                        }
                        break;
                    case 3:
                        for(int i=0;i<7;i++)OriginalOpeningReveal.EraseLowPlanes(raw,previousX[i],previousY[i],4,32);
                        Copy(raw,pictures[5],11,48,464,280);break;
                    case 4:textReveal.Draw(raw,text,36,64,36,216);break;
                    case 5:Copy(raw,pictures[8+e.Arg],23,104,56,24);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:
                        int pic=e.Arg/4,plane=e.Arg%4;
                        // rec3pic6 at11,48; rec3pic7 at19,64.
                        planeReveal.DrawPlane(raw,pictures[pic],pic==6?11:19,pic==6?48:64,pic==6?58:12,pic==6?280:120,plane);break;
                    case 9:
                        int p=e.Arg/4,q=e.Arg%4;
                        CopyPlane(raw,pictures[p],p==6?11:19,p==6?48:64,p==6?464:96,p==6?280:120,q,q);break;
                    default:throw new InvalidDataException("Unknown character operation.");
                }
            }
            return changed;
        }
        private static void Copy(byte[] raw,byte[] source,int xb,int y,int width,int height)
        {
            for(int row=0;row<height;row++)Buffer.BlockCopy(source,row*width,raw,(y+40+row)*640+xb*8,width);
        }
        private static void CopyPlane(byte[] raw,byte[] source,int xb,int y,int width,int height,int sp,int dp)
        {
            int bit=1<<dp;
            for(int row=0;row<height;row++)for(int x=0;x<width;x++)
            {
                int d=(y+40+row)*640+xb*8+x;
                raw[d]=(byte)((raw[d]&~bit)|(((source[row*width+x]>>sp)&1)<<dp));
            }
        }
    }
}
