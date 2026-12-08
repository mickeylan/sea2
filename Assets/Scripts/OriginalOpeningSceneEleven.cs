using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // cb11 file8404..8680, followed by conditional cleanup/driver-internal stop.
    public sealed class OriginalOpeningSceneEleven
    {
        public const int Duration=7188;
        private readonly byte[] picture,shiftSource,text;
        private byte[] saved;
        private sealed class Event {public int Irq,Op,Arg;public byte[] Palette;}
        private readonly Event[] events;
        private int cursor;
        private OriginalOpeningReveal textReveal=new OriginalOpeningReveal(),restoreReveal=new OriginalOpeningReveal();
        public byte[] Palette {get;private set;}
        public bool InternalStopReached {get;private set;}
        public OriginalOpeningSceneEleven(OpeningPictureBank bank,OpeningTextBank fonts,byte[] schedule)
        {
            picture=bank.Get(11,0).CopyIndices();shiftSource=OpeningPlanarBuffer.Encode(picture,640,200);
            text=OpeningPlanarBuffer.Decode(fonts.Render(9,47,40),376,40);
            if(schedule==null || schedule.Length!=6736)throw new ArgumentException("Scene11 schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(schedule)).Replace("-", "").ToLowerInvariant()!=
                    "f6b86fbe65ade34ed1aa56b3f00c1fa31fbd6fc87056829dbec3cf6e1a6337bb")
                    throw new ArgumentException("Scene11 schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(schedule)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CBB001" || r.ReadInt32()!=120 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Scene11 schedule header.");
                events=new Event[120];for(int i=0;i<events.Length;i++)events[i]=new Event{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Scene11 bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                Event e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:Array.Clear(raw,0,raw.Length);break;
                    case 2:for(int row=0;row<200;row++)Buffer.BlockCopy(picture,row*640,raw,(140+row)*640,640);break;
                    case 3:
                        for(int row=0;row<480;row++)if(row<140 || row>=340)
                            for(int x=0;x<640;x++)raw[row*640+x]|=8;
                        break;
                    case 4:OriginalOpeningReveal.ShiftInsert(raw,shiftSource,(e.Arg&254)*2,128,0,100,80,200);break;
                    case 5:
                        // b1f mode2 writes value7 to ALL four planes, not low-plane-only.
                        for(int row=140;row<340;row++)for(int x=0;x<640;x++)raw[row*640+x]=7;
                        break;
                    case 6:
                        saved=new byte[576*40];
                        for(int row=0;row<40;row++)Buffer.BlockCopy(raw,(220+row)*640+32,saved,row*576,576);
                        break;
                    case 7:textReveal.Draw(raw,text,16,180,47,40);break;
                    case 8:restoreReveal.Draw(raw,saved,4,180,72,40);break;
                    case 9:InternalStopReached=true;break;
                    default:throw new InvalidDataException("Scene11 unknown operation.");
                }
            }
            return changed;
        }
    }
}
