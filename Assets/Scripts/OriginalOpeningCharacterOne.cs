using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // cb4 source67af..6c57, original page1 Traditional glyphs.
    public sealed class OriginalOpeningCharacterOne
    {
        public const int Duration=3230;
        private readonly byte[][] pictures=new byte[8][];
        private readonly byte[] text;
        private readonly int[] xTable=new int[12],yTable=new int[12];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor,oldX,oldY;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningCharacterOne(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<8;i++)pictures[i]=bank.Get(4,i).CopyIndices();
            text=OpeningPlanarBuffer.Decode(fonts.Render(1,36,176),288,176);
            if(schedule==null || schedule.Length!=8296)throw new ArgumentException("Character1 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "e6688ab156ec4bf1994d07f38a871bad5a3f0fbf1aeee74ed315afa31d3e11d2")
                    throw new ArgumentException("Character1 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB4001" || r.ReadInt32()!=147 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Character1 schedule header.");
                foreach(int[] table in new[]{xTable,yTable})for(int i=0;i<12;i++)table[i]=r.ReadInt16();
                events=new Event[147];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Character1 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:Animate(raw,38,32,(e.Arg&7)<4?1:2,e.Arg&3);break;
                    case 3:Animate(raw,xTable[e.Arg],yTable[e.Arg],((e.Arg+1)&7)<4?1:2,(e.Arg+1)&3);break;
                    case 4:Animate(raw,21,56,((e.Arg-3)&7)<4?1:2,(e.Arg+1)&3);break;
                    case 5:Erase(raw);Copy(raw,pictures[0],21,56,168,168,-1,-1);break;
                    case 6:textReveal.Draw(raw,text,6,64,36,176);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:
                        int p=e.Arg/4,q=e.Arg%4;
                        planeReveal.DrawPlane(raw,pictures[p],p==3?11:24,48,p==3?58:42,p==3?280:232,q);break;
                    case 9:
                        int pic=e.Arg/4,plane=e.Arg%4;
                        Copy(raw,pictures[pic],pic==3?11:24,48,pic==3?464:336,pic==3?280:232,plane,plane);break;
                    case 10:Copy(raw,pictures[5+e.Arg],54,120,48,24,-1,-1);break;
                    default:throw new InvalidDataException("Character1 unknown operation.");
                }
            }
            return changed;
        }
        private void Animate(byte[] raw,int x,int y,int pic,int plane)
        {Erase(raw);Copy(raw,pictures[pic],x,y,168,168,plane,3);oldX=x;oldY=y;}
        private void Erase(byte[] raw)
        {for(int row=0;row<168;row++)for(int x=0;x<168;x++)raw[(oldY+40+row)*640+oldX*8+x]&=7;}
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
