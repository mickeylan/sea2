using System;
namespace Sea2.Prototype
{
    // Field arithmetic from19056/19109/19016, NOT complete195B6 daily supply.
    // Resource words deliberately unnamed: source ownership != destination crew.
    public static class OriginalSupplyArithmetic
    {
        public static int Divisor(byte mode1005)
        {return (mode1005&0x18)==0?100:200;}
        public static int Demand(byte ration,ushort destinationCrew,byte mode1005)
        {return ((ration*destinationCrew)&65535)/Divisor(mode1005)+1;}
        public static ushort RemainingResource(ushort sourceResource,byte ration,ushort destinationCrew,byte mode1005)
        {return (ushort)(sourceResource-Math.Min((int)sourceResource,Demand(ration,destinationCrew,mode1005)));}
        public static byte SourceState(byte oldState,byte sourcePerson1c,byte ration)
        {
            int a=100-sourcePerson1c/5-ration;
            int q=a/(a>0?5:10); // C# signed division truncates toward zero.
            return (byte)Math.Max(0,Math.Min(100,oldState-q));
        }
        public static byte NoSourceState(byte oldState)
        {return (byte)(oldState-Math.Min((int)oldState,16));}
        public static ushort CrewAfterLowState(ushort crew,byte state)
        {
            if(state>=20)return crew;
            // IMUL lowAX followed by CWD then signedDIV100, +1 interpreted
            // as unsigned WORD for min. Do not widen away the original wrap.
            short product=unchecked((short)((20-state)*crew));
            ushort loss=unchecked((ushort)(product/100+1));
            return (ushort)(crew-Math.Min((int)crew,(int)loss));
        }
    }
}
