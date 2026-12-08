using System;
namespace Sea2.Prototype
{
    // MAIN16003/1603C and532..535. NOT a realtime clock or a full day simulator.
    // Calendar advancement must wait for1627B's day simulation to finish; this
    // value object deliberately cannot silently run fleets, weather or aging.
    public sealed class OriginalGameTime
    {
        static readonly int[] Days={31,28,31,30,31,30,31,31,30,31,30,31};
        public byte YearIndex { get; private set; }
        public byte MonthIndex { get; private set; }
        public byte DayIndex { get; private set; }
        public byte Tick { get; private set; }
        public int DisplayYear { get { return 1501+YearIndex; } }
        public int DisplayMonth { get { return MonthIndex+1; } }
        public int DisplayDay { get { return DayIndex+1; } }
        public bool YearLimitExceeded { get { return YearIndex>0x34; } }
        public bool DaySimulationFinished { get { return Tick>=72; } }
        public int LinearMinutes { get { if(Tick>=72)throw new InvalidOperationException("Not an intraday tick");return Tick*20; } }
        public OriginalGameTime(byte year,byte month,byte day,byte tick)
        {
            if(month>=12)throw new ArgumentOutOfRangeException("month");
            if(day>=MonthLength(year,month))throw new ArgumentOutOfRangeException("day");
            YearIndex=year;MonthIndex=month;DayIndex=day;Tick=tick;
        }
        // 16030 CMP DX,1; SBB AX,AX; INC AX: remainder0 returns0,
        // remainder>=1 returns1. Earlier packet's zero=>1 summary was inverted.
        // Preserve the source1500 offset and non-Gregorian conditions literally.
        public static bool SourceLeapYear(byte year)
        {int y=1500+year;return y%4==0&&y%100==0&&y%400!=0;}
        public static int MonthLength(byte year,int month)
        {if(month<0||month>=12)throw new ArgumentOutOfRangeException("month");return Days[month]+(month==1&&SourceLeapYear(year)?1:0);}
        // B4FA's interrupt sentinel is not a date validator; do not inspect year.
        public static bool HasInterruptSentinel(byte month,byte day,byte tick)
        {return month>=0xf0||day>=0xf0||tick>=0xf0;}
        public static OriginalGameTime Read(byte[] ds)
        {Check(ds);return new OriginalGameTime(ds[0x532],ds[0x533],ds[0x534],ds[0x535]);}
        public static byte AddCityDuration(byte tick,byte duration)
        {return unchecked((byte)(tick+duration));}
        // B458 guards the activity range; B45C CAD!=0 jumps straight to
        // B46D A171. CAD0 alone checks tick modulo12 at B463..B46B.
        public static bool WeatherDue(byte savedStartTick,byte tick)
        {return tick<72&&(savedStartTick!=0||tick%12==0);}
        public static byte[] SaveClockFields(byte[] ds)
        {
            Check(ds);var copy=(byte[])ds.Clone();
            for(int i=0;i<4;i++)copy[0xcaa+i]=ds[0x532+i];return copy;
        }
        public static byte[] RestoreClockFields(byte[] ds)
        {
            Check(ds);var copy=(byte[])ds.Clone();
            for(int i=0;i<4;i++)copy[0x532+i]=ds[0xcaa+i];return copy;
        }
        static void Check(byte[] ds)
        {if(ds==null||ds.Length!=65536)throw new ArgumentException("DS65536 required");}
    }
}
