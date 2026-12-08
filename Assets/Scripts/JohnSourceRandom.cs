using System;
namespace Sea2.Prototype
{
    // MAIN 4D92. Explicit recovered DS:BD88 dword required; no invented startup seed.
    // 4DC4 bounded wrapper: zero does not advance state; otherwise unsigned remainder.
    public sealed class JohnSourceRandom
    {
        public uint State { get; private set; }
        public JohnSourceRandom(uint recoveredState){State=recoveredState;}
        public int Next(int bound)
        {
            if(bound<0 || bound>65535)throw new ArgumentOutOfRangeException("bound");
            return bound==0?0:Next15()%bound;
        }
        public int Next15()
        {
            State=unchecked(State*0x41c64e6du+0x3039u);
            return (int)((State>>16)&0x7fff);
        }
    }
}
