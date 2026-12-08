using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Port-only A171 using exact32C4 WINDCUR inputs. Pending daily-owner
    // integration; no calendar advancement or sea event/damage substitution.
    public sealed class JohnPortDailyWeather
    {
        readonly byte[] first,second;
        static byte[] Bank(byte[] b,string expected)
        {
            if(b==null||b.Length!=450)throw new InvalidDataException("Weather template length");
            using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Weather template identity");
            return (byte[])b.Clone();
        }
        public JohnPortDailyWeather(byte[] season03to08,byte[] fixedMap)
        {
            first=Bank(season03to08,"0abb0a47218564d209a0e341343c59b177525035b64bc94f54ba7378b0b07880");
            second=Bank(fixedMap,"3ecad010f59f3909c4e52a053af4682a3dde0f2d2438f9a70c57f20c5f72653f");
        }
        static int W(byte[] b,int p){return b[p]|b[p+1]<<8;}
        public byte[] Apply(byte[] ds,Func<int,int> random)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Weather DS65536");
            if(ds[0xcae]==255)throw new NotSupportedException("Port daily weather cannot replace sea events");
            if(ds[0x533]<3||ds[0x533]>=9)throw new NotSupportedException("Other seasonal weather bank not yet admitted");
            int f=W(ds,0xc2d4);if(f<0x2e76||(f-0x2e76)%133!=0||(f-0x2e76)/133>=70)throw new NotSupportedException("Weather current fleet pointer");
            int x=unchecked((short)W(ds,f)),y=unchecked((short)W(ds,f+2));
            int index=unchecked((short)((y/24/3)*30+x/24/3));
            if(index<0||index>=450)throw new NotSupportedException("Weather source coordinate outside retained maps");
            byte[] state=(byte[])ds.Clone();
            state[0xcb1]=OriginalWeatherBits.Compose(ds[0xcb1],ds[0xcb3],first[index],random);
            state[0xcb2]=second[index];
            // 9D01 computes/discards pure5D8B for ten slots; no DS/RNG effect.
            // A220 is AFTER composition, not an early port no-op.
            state[0xcb3]&=240;return state;
        }
    }
}
