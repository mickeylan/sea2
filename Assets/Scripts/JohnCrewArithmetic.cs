using System;
namespace Sea2.Prototype
{
    // Returned25568/2591F contract. Arithmetic only, not hiring admission/UI or
    // permission to write crew, CB0, or money into the normal career.
    public static class JohnCrewArithmetic
    {
        public static int UnitCost(ushort portScale){return portScale/20+5;}
        public static int Supply(byte entryFactor,ushort portScale,byte rank)
        {
            int scaled=unchecked((ushort)((uint)entryFactor*portScale/500));
            int ranked=unchecked((ushort)((rank+1)*entryFactor));
            return Math.Min(scaled,ranked);
        }
        public static int Maximum(byte entryFactor,ushort portScale,byte rank,uint money,ushort totalFree)
        {
            // Source division returns AX, so truncate BEFORE the unsigned minima.
            int affordable=unchecked((ushort)(money/(uint)UnitCost(portScale)));
            return Math.Min(totalFree,Math.Min(Supply(entryFactor,portScale,rank),affordable));
        }
        public static short CostWord(ushort portScale,ushort quantity)
        {return unchecked((short)(UnitCost(portScale)*quantity));}
        public static uint Refund(uint money,ushort initial,ushort remaining,ushort portScale)
        {
            short signed=CostWord(portScale,(ushort)Math.Min(initial,remaining));
            if(signed<0||money>600000000u)throw new NotSupportedException("Abnormal signed refund domain not closed");
            return Math.Min(money+(uint)signed,600000000u);
        }
        public static byte StateAfterHiring(byte oldState,ushort oldCrew,ushort newCrew)
        {
            // This projection supports the ordinary nonnegative crew domain only.
            // Source uses signed comparisons/IMUL; abnormal signed crew is not
            // silently normalized into a plausible personnel simulation.
            // Source skips weighting by SIGNED comparison. Equal/reduced signed
            // crew needs no division, even when the word has its high bit set.
            if(unchecked((short)oldCrew)>=unchecked((short)newCrew))return oldState;
            if(oldCrew>32767||newCrew>32767)throw new NotSupportedException("Unclosed signed crew domain");
            int numerator=oldState*oldCrew+60*(newCrew-oldCrew);
            return unchecked((byte)(numerator/newCrew));
        }
    }
}
