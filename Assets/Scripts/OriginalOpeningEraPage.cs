using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // cb2 actual era-page8 source path607a..634d, ideal IRQ/cleared-entry conditions.
    public sealed class OriginalOpeningEraPage
    {
        private readonly byte[] text,picture,edge;
        private OpeningRevealEvent[] events;
        private OriginalOpeningReveal reveal=new OriginalOpeningReveal();
        private int cursor;
        private sealed class OpeningRevealEvent { public int Irq,Op,Arg; public byte[] Palette; }
        public const int Duration=6653;
        public byte[] Palette { get; private set; }
        public OriginalOpeningEraPage(OpeningPictureBank bank,OpeningTextBank fonts,byte[] timeline)
        {
            text=OpeningPlanarBuffer.Decode(fonts.Render(8,72,40),576,40);
            picture=bank.Get(1,0).CopyIndices();
            if(bank.Get(1,0).Width!=640 || bank.Get(2,0).Width!=320)throw new ArgumentException("Era page source dimensions.");
            edge=OpeningPlanarBuffer.Encode(bank.Get(2,0).CopyIndices(),320,200);
            if(timeline==null || timeline.Length!=6120)throw new ArgumentException("Era page schedule length.");
            using(SHA256 h=SHA256.Create())
                if(BitConverter.ToString(h.ComputeHash(timeline)).Replace("-", "").ToLowerInvariant()!=
                    "15ff03c1c7d413414117381f87f72187d8b6a95090839c1e129a769ea56ed81f")
                    throw new ArgumentException("Era page schedule identity.");
            using(BinaryReader r=new BinaryReader(new MemoryStream(timeline)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CB2001" || r.ReadInt32()!=109 || r.ReadInt32()!=Duration)
                    throw new ArgumentException("Era page schedule header.");
                events=new OpeningRevealEvent[109];
                for(int i=0;i<events.Length;i++)events[i]=new OpeningRevealEvent{Irq=r.ReadInt32(),Op=r.ReadUInt16(),Arg=r.ReadUInt16(),Palette=r.ReadBytes(48)};
            }
        }
        public bool Advance(byte[] raw,int irq)
        {
            if(raw==null || raw.Length!=307200 || irq<0 || irq>Duration)throw new ArgumentException("Era page frame bounds.");
            bool changed=false;
            while(cursor<events.Length && events[cursor].Irq<=irq)
            {
                OpeningRevealEvent e=events[cursor++];Palette=(byte[])e.Palette.Clone();changed=true;
                switch(e.Op)
                {
                    case 0:break;
                    case 1:for(int i=140*640;i<340*640;i++)raw[i]=7;break;
                    case 2:reveal.Draw(raw,text,4,180,72,40);break;
                    case 3:reveal=new OriginalOpeningReveal();break;
                    case 4:
                        // Captured rectangle at60ff was solid index7; draw under mask
                        // restores that snapshot, not the original rec13 picture0.
                        byte[] saved=new byte[576*40];for(int i=0;i<saved.Length;i++)saved[i]=7;
                        reveal.Draw(raw,saved,4,180,72,40);break;
                    case 5:Buffer.BlockCopy(picture,0,raw,140*640,picture.Length);break;
                    case 6:OriginalOpeningReveal.ShiftInsert(raw,edge,e.Arg,160,0,100,80,200);break;
                    default:throw new InvalidDataException("Unknown era operation.");
                }
            }
            return changed;
        }
    }
}
