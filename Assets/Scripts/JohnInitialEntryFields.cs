using System;
namespace Sea2.Prototype
{
    // Bounded direct 0FEA:6444/6AA9/697A writes only; NOT full world initialization.
    // Call once for chosen John before randomization. No event flags or eligibility forced.
    public static class JohnInitialEntryFields
    {
        static int Word(byte[] s,int p){return s[p]|s[p+1]<<8;}
        static void Put(byte[] s,int p,int v){s[p]=(byte)v;s[p+1]=(byte)(v>>8);}
        public static void BeforeRandom(byte[] s)
        {
            if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");
            if(s[0x12b5]!=0)throw new NotSupportedException("Only chosen John entry is recovered");
            int character=0x12b6,fleet=0x2e76+133*s[character+0x2c];
            if(fleet+0x29>=0x5f54)throw new NotSupportedException("Fleet record outside recovered range");
            int port=s[fleet+0x26];
            if(port>=100)throw new NotSupportedException("John initial city not recovered");
            Put(s,0xc2ce,character);Put(s,0xc2d4,fleet);
            s[fleet+0x29]|=1;s[0xcae]=(byte)port;s[0x5f54+22*port+0x15]|=0x50;
        }
        public static void CopyClock(byte[] s)
        {
            if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");
            Array.Copy(s,0xcaa,s,0x532,4);
        }
        // 869F owns C2DC only when drawing city details; never reset it on re-entry.
        public static void PublishInitialCityDetails(byte[] s)
        {
            if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");
            if(s[0xcae]<100)Put(s,0xc2dc,0x6a80+37*s[0xcae]);
        }
    }
}
