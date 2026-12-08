using System;
namespace Sea2.Prototype
{
    // 25F16 after signed32 remainder helper37EE was identified. Arithmetic only;
    // positive results still require source AEE8/payment/event/UI ownership.
    public static class JohnFacility1Quantity
    {
        public static int Maximum(int signedMoney,byte unitPrice)
        {
            if(unitPrice==0)throw new DivideByZeroException("Source unit-price IDIV has no local zero guard");
            int si=unchecked((ushort)(signedMoney%10000));
            if(signedMoney>=10000)si=unchecked((ushort)(si+10000));
            int quotient=unchecked((short)si)/unitPrice;
            return Math.Min(50,(int)unchecked((ushort)quotient));
        }
        public static ushort Scale(ushort quantity,ushort portScale)
        {
            if(portScale==0)throw new DivideByZeroException("Source port-scale DIV has no local zero guard");
            return (ushort)(unchecked((ushort)(quantity*200))/portScale);
        }
        public static byte EntryFactor(byte previous,ushort scale,byte currentCharacter22)
        {
            int delta=unchecked((short)(scale*currentCharacter22))/10;
            return (byte)Math.Min(100,(int)unchecked((ushort)(previous+delta)));
        }
        public static short Cost(ushort quantity,byte unitPrice)
        {return unchecked((short)(quantity*unitPrice));}
    }
}
