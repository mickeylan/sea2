using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb10: preserves screen region before page7 and restores it before final portrait.
    public sealed class OriginalOpeningSceneTen
    {
        public const int Duration=5219;
        private readonly byte[][] pictures=new byte[5][],sprites=new byte[5][];
        private readonly byte[] text;
        private byte[] saved;
        private readonly int[] slots=new int[8],xs=new int[8],ys=new int[8];
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor,oldX,oldY;
        private OriginalOpeningReveal planeReveal=new OriginalOpeningReveal(),textReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public OriginalOpeningSceneTen(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            for(int i=0;i<5;i++){pictures[i]=bank.Get(10,i).CopyIndices();sprites[i]=bank.Get(3,i).CopyIndices();}
            text=OpeningPlanarBuffer.Decode(fonts.Render(7,38,200),304,200);
            if(schedule==null || schedule.Length!=8464)throw new ArgumentException("Scene10 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "83d6978c6e1130c546cbb26618c97ed5940b295c1a921b9f403fcd3fcbaab75c")
                    throw new ArgumentException("Scene10 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CBA001" || r.ReadInt32()!=150 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Scene10 schedule header.");
                foreach(int[] table in new[]{slots,xs,ys})for(int i=0;i<8;i++)table[i]=r.ReadInt16();
                events=new Event[150];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Scene10 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:Move(raw,slots[e.Arg],xs[e.Arg],ys[e.Arg]);break;
                    case 3:Move(raw,slots[e.Arg&7],42,136);break;
                    case 4:OriginalOpeningReveal.EraseLowPlanes(raw,42,136,4,32);break;
                    case 5:
                        saved=new byte[304*200];
                        for(int row=0;row<200;row++)Buffer.BlockCopy(raw,(64+40+row)*640+48,saved,row*304,304);
                        break;
                    case 6:textReveal.Draw(raw,text,6,64,38,200);break;
                    case 7:planeReveal=new OriginalOpeningReveal();break;
                    case 8:case 9:
                        int group=e.Arg/4,plane=e.Arg%4;
                        byte[] src=group==0?pictures[0]:group==1?saved:pictures[4];
                        int x=group==0?11:group==1?6:38,y=group==0?48:group==1?64:72;
                        int w=group==0?464:group==1?304:160,h=group==0?280:group==1?200:144;
                        if(e.Op==8)planeReveal.DrawPlane(raw,src,x,y,w/8,h,plane);
                        else Copy(raw,src,x,y,w,h,plane);
                        break;
                    case 10:Copy(raw,pictures[1+e.Arg],46,120,48,16,-1);break;
                    default:throw new InvalidDataException("Scene10 unknown operation.");
                }
            }
            return changed;
        }
        private void Move(byte[] raw,int slot,int x,int y)
        {
            OriginalOpeningReveal.EraseLowPlanes(raw,oldX,oldY,4,32);
            OriginalOpeningReveal.OrSprite(raw,sprites[slot],x,y,32,32);oldX=x;oldY=y;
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
