using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Indexed C96 projection of original DATA1 entry4. Every session gets
    // private MUTABLE route storage: source1046 can set node bit8000 later.
    // This is not generic heap7CB4 identity and does not advance the day.
    public sealed class JohnPortDailyInputs
    {
        readonly byte[] routes,masks,season,fixedMap;
        public int Count {get;private set;}
        public byte[] Routes {get{return routes;}}
        public byte[] Masks {get{return (byte[])masks.Clone();}}
        public JohnPortDailyWeather Weather(){return new JohnPortDailyWeather(season,fixedMap);}
        public JohnPortDailyInputs(byte[] bank)
        {
            if(bank==null||bank.Length!=13210)throw new InvalidDataException("Daily inputs length");
            using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="f1eacc2f0230a7f1f22964dba45ae83a2c2a9e1a50e814c0f69292de6824d14f")throw new InvalidDataException("Daily inputs identity");
            if(bank[0]!=74||bank[1]!=80||bank[2]!=68||bank[3]!=49)throw new InvalidDataException("Daily inputs magic");
            routes=new byte[12288];Buffer.BlockCopy(bank,4,routes,0,12288);Count=bank[12292]|bank[12293]<<8;
            masks=new byte[16];Buffer.BlockCopy(bank,12294,masks,0,16);
            season=new byte[450];Buffer.BlockCopy(bank,12310,season,0,450);
            fixedMap=new byte[450];Buffer.BlockCopy(bank,12760,fixedMap,0,450);
        }
        // Source67F7→7399 publishes BD7E from archive entry5. Call once in
        // initialization, not before each day (never reset mutated route bits).
        public byte[] InitializeCount(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Daily init DS65536");
            byte[] state=(byte[])ds.Clone();state[0xbd7e]=(byte)Count;state[0xbd7f]=(byte)(Count>>8);return state;
        }
        public byte[] StepFleet(byte[] ds,Func<int,int> random)
        {
            if(ds==null||ds.Length!=65536||((ds[0xbd7e]|ds[0xbd7f]<<8)!=Count))throw new InvalidDataException("Daily runtime BD7E count differs from admitted entry5");
            return JohnDailyFleetRoutes.PortFleetStep(ds,routes,Count,masks,random);
        }
    }
}
