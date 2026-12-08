using System;
namespace Sea2.Prototype
{
    // Single-slot19BD1 arithmetic only. Sinking requires caller-owned dialogue,
    // roster identity and5DEB cleanup. No cargo/crew mutation in this owner.
    public sealed class OriginalWeatherShipDamage
    {
        readonly byte[] slot;
        public byte[] Slot { get { return (byte[])slot.Clone(); } }
        public bool Applied { get; private set; }
        public bool RequiresSinkingHandling { get { return Applied&&slot[2]==0; } }
        public int Damage { get; private set; }
        OriginalWeatherShipDamage(byte[] input){slot=(byte[])input.Clone();}
        public static OriginalWeatherShipDamage Apply(byte[] input,byte mode1005,byte captain24,byte captain1d,byte descriptor10,byte type1,Func<int,int> random)
        {
            if(input==null||input.Length!=9)throw new ArgumentException("Fixed9byte ship slot required");
            var result=new OriginalWeatherShipDamage(input);
            if((mode1005&24)!=0||(input[8]&48)!=16)return result;
            if(random==null)throw new ArgumentNullException("random");
            int q=(100-captain1d)/(captain24/5+3)+1;
            int damage=Math.Min(10,(int)unchecked((ushort)q));
            int draw=random(2);if(draw<0||draw>=2)throw new ArgumentOutOfRangeException("random");
            damage+=draw;if((descriptor10&64)==0)damage*=5;
            byte[] s=result.slot;
            s[2]=(byte)(s[2]-Math.Min(s[2],damage));
            int half=unchecked((short)damage)/2;
            s[5]=(byte)(s[5]-Math.Min(s[5],half));
            s[4]=(byte)(s[4]-Math.Min(s[4],half));
            // DEC DX underflow is unsignedFFFF, max then lowbyte=>FF.
            s[3]=unchecked((byte)Math.Max(type1>>2,(int)unchecked((ushort)(s[3]-1))));
            s[2]=(byte)Math.Min(s[2],s[3]);
            result.Damage=damage;result.Applied=true;return result;
        }
    }
}
