using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Static selectors from MAIN. This is NOT an audio player/synthesizer and
    // never treats a logical ID as a D2.MML directory index.
    public sealed class OriginalSceneMusic
    {
        readonly byte[] mapping=new byte[24],culture=new byte[13];
        public OriginalSceneMusic(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="030526f417f0cd8f0c03f0786acba33361228f16009dfd79524d2dee9bda4e46")throw new InvalidDataException("Scene music selector identity");
            Array.Copy(bank,8,mapping,0,24);Array.Copy(bank,32,culture,0,13);
        }
        public int DriverResource(int logical)
        {if(logical<0||logical>=24)throw new ArgumentOutOfRangeException("logical");return mapping[logical];}
        public int TitleLogical { get { return 3; } }
        public int SeaLogical(int character)
        {if(character<0||character>5)throw new ArgumentOutOfRangeException("character");return 4+character;}
        public int CityLogical(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");
            int port=ds[0xcae];if(port>=100)return 15;
            int group=ds[0x6a80+37*port+0x21];
            if(group>=13)throw new NotSupportedException("Uncovered culture outside source13stacklocals");
            return 10+culture[group];
        }
        // -1 means NO request at this owner, not stop/silence and not a new song.
        public int FacilityLogical(int slot)
        {if(slot<0||slot>11)throw new ArgumentOutOfRangeException("slot");return slot==1?19:slot==5?18:-1;}
        public int FacilityReturnLogical(byte[] ds)
        {if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");return ds[0xcae]==255?-1:CityLogical(ds);}
        // Planning9670 only: host supplies actual driver-query result. Stop20
        // means command2 parameter14h, NOT logical track20. No invented playback.
        public MusicRequestPlan Plan(byte[] ds,int logical,bool driverPlaying)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");
            if(logical<0||logical>255)throw new ArgumentOutOfRangeException("logical");
            if((ds[0x3e4]|ds[0x3e5])==0)return new MusicRequestPlan(false,false,false,-1,0);
            // Disabled branch precedes logicalID bounds check in source9670.
            if((ds[0xca4]&4)==0)return new MusicRequestPlan(true,true,false,-1,0);
            if(logical>23)return new MusicRequestPlan(false,false,false,-1,0);
            if(driverPlaying&&ds[0x8c1e]==logical&&ds[0x8c1f]==0)return new MusicRequestPlan(false,false,false,-1,0);
            return new MusicRequestPlan(true,false,true,DriverResource(logical),driverPlaying?20:0);
        }
    }
    public sealed class MusicRequestPlan
    {
        public bool RecordsLogical { get; private set; }
        public bool Deferred { get; private set; }
        public bool Starts { get; private set; }
        public int DriverResource { get; private set; }
        public int StopParameter { get; private set; }
        internal MusicRequestPlan(bool records,bool deferred,bool starts,int resource,int stop)
        {RecordsLogical=records;Deferred=deferred;Starts=starts;DriverResource=resource;StopParameter=stop;}
    }
}
