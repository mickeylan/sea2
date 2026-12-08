using System;
namespace Sea2.Prototype
{
    // Single-ship state1 field arithmetic only. effectiveShip and immune1005
    // are caller-decoded predicates: no unverified slot/1005 masks are inferred.
    // No sinking/removal, indirect messages, DS publication or recovery owner.
    public static class OriginalWeatherDamage
    {
        public struct Fields
        {
            public readonly byte Slot2,Slot3,Slot4,Slot5;
            public Fields(byte slot2,byte slot3,byte slot4,byte slot5)
            {Slot2=slot2;Slot3=slot3;Slot4=slot4;Slot5=slot5;}
        }
        public sealed class Result
        {
            public readonly Fields Fields;
            public readonly int Damage,HalfDamage;
            public readonly bool RandomDrawn,Applied;
            internal Result(Fields fields,int damage,bool drawn,bool applied)
            {Fields=fields;Damage=damage;HalfDamage=damage/2;RandomDrawn=drawn;Applied=applied;}
        }
        public static int Damage(byte captain1D,byte captain24,byte descriptor10,int rand2)
        {
            if(rand2<0||rand2>=2)throw new ArgumentOutOfRangeException("rand2");
            // IDIV truncates toward zero. +1 is then an UNSIGNED word for min.
            ushort candidate=unchecked((ushort)((100-captain1D)/(captain24/5+3)+1));
            int d=Math.Min(10,(int)candidate)+rand2;
            return (descriptor10&0x40)==0?d*5:d;
        }
        public static Result Apply(Fields old,bool effectiveShip,bool immune1005,
            byte captain1D,byte captain24,byte descriptor10,byte type1,Func<int,int> random)
        {
            if(!effectiveShip)return new Result(old,0,false,false);
            if(random==null)throw new ArgumentNullException("random");
            // One rand(2) per effective ship, including a caller-marked immune ship.
            int d=Damage(captain1D,captain24,descriptor10,random(2));
            if(immune1005)return new Result(old,d,true,false);
            byte slot2=Subtract(old.Slot2,d);
            int half=d/2; // signed half truncating toward zero (D is 0..55).
            byte slot5=Subtract(old.Slot5,half);
            byte slot4=Subtract(old.Slot4,half);
            // Word decrement and unsigned max BEFORE low-byte storage: 0 -> FFFF -> FF.
            ushort decremented=unchecked((ushort)(old.Slot3-1));
            byte slot3=unchecked((byte)Math.Max(type1>>2,(int)decremented));
            slot2=(byte)Math.Min((int)slot2,(int)slot3);
            return new Result(new Fields(slot2,slot3,slot4,slot5),d,true,true);
        }
        static byte Subtract(byte old,int amount)
        {return (byte)(old-Math.Min((int)old,amount));}
    }
}
