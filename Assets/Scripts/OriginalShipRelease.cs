using System;
namespace Sea2.Prototype
{
    // 5DEB exact record writes. Does NOT implement sinking dialogue, roster
    // unlink/temporary hiding or descriptor/slot lookup from liveDS.
    public sealed class OriginalShipRelease
    {
        readonly byte[] slot,detail,descriptor;
        public byte[] Slot { get { return (byte[])slot.Clone(); } }
        public byte[] Detail { get { return (byte[])detail.Clone(); } }
        public byte[] Descriptor { get { return (byte[])descriptor.Clone(); } }
        public byte PreviousCaptain { get; private set; }
        public bool RequiresCaptainDuty6 { get; private set; }
        OriginalShipRelease(byte[] s,byte[] d,byte[] desc)
        {slot=(byte[])s.Clone();detail=(byte[])d.Clone();descriptor=(byte[])desc.Clone();}
        public static OriginalShipRelease Prepare(byte[] slot,byte[] detail,byte[] descriptor,byte protagonist)
        {
            if(slot==null||slot.Length!=9||detail==null||detail.Length!=30||descriptor==null||descriptor.Length!=22)
                throw new ArgumentException("Expected slot9/detail30/descriptor22");
            // Null captain dereference has no proven source contract; explicitly
            // refuse instead of promising release of an already released slot.
            if(detail[0x1b]==255)throw new NotSupportedException("No proven captain identity for release");
            var r=new OriginalShipRelease(slot,detail,descriptor);
            r.PreviousCaptain=detail[0x1b];r.RequiresCaptainDuty6=r.PreviousCaptain!=protagonist;
            r.descriptor[0x0f]=255;r.descriptor[0x11]=0;r.descriptor[0x10]=0;
            ZeroWord(r.descriptor,0x14);ZeroWord(r.descriptor,0x12);
            for(int i=2;i<=6;i++)r.slot[i]=255;
            ZeroWord(r.slot,0);r.slot[8]=0; // slot7 preserved, not whole-record zero.
            for(int at=0;at<=6;at+=2)ZeroWord(r.detail,at);
            for(int j=0;j<5;j++){r.detail[0x16+j]=255;ZeroWord(r.detail,0x0c+2*j);}
            ZeroWord(r.detail,0x0a);r.detail[0x1b]=255;r.detail[0x1c]=0;r.detail[0x1d]=0;
            r.detail[8]=0x19;r.detail[8]=0x32; // two source writes, NOT byte9=32.
            return r;
        }
        static void ZeroWord(byte[] a,int at){a[at]=0;a[at+1]=0;}
    }
}
