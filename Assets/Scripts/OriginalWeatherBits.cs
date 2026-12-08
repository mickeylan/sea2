using System;
namespace Sea2.Prototype
{
    // Bounded1A011 bit composition, not template loading or full weather events.
    public static class OriginalWeatherBits
    {
        public static byte Compose(byte previous,byte flags,byte template,Func<int,int> random)
        {
            if((flags&15)!=0)return (byte)((previous&63)|(template&192));
            if(random==null)throw new ArgumentNullException("random");
            int low=Math.Min((template&7)+Draw(random,2),7);
            int a=Draw(random,3),b=Draw(random,5);
            int delta=(a-1)*(b/4);
            return (byte)((((template&248)+((delta*8)&255))&56)+low);
        }
        static int Draw(Func<int,int> random,int bound)
        {int v=random(bound);if(v<0||v>=bound)throw new ArgumentOutOfRangeException("random","Bounded source random required");return v;}
        public static byte SecondTemplate(byte template){return template;}
        public static byte CommitState(byte flags,int state)
        {if(state<1||state>3)throw new ArgumentOutOfRangeException("state");return (byte)((flags&240)|state|64);}
        public static byte AfterFirstDisplay(byte flags){return (byte)((flags&191)|128);}
        public static byte ClearLowState(byte flags){return (byte)(flags&240);}
        public static byte EndDayFlags(byte flags){return (byte)(flags&127);}
        public static byte NextDayStart(byte cb0){return (byte)((cb0&128)!=0?24:0);}
        public static byte IncrementDayCounter(byte counter){return unchecked((byte)(counter+1));}
        // Restoration predicates only: NOT permission to skip state1 damage or
        // refresh/message side effects. A fresh state suppresses recovery draws.
        public static bool TryRecovery(int state,byte flags,byte cb1,byte template,Func<int,int> random)
        {
            if(state<1||state>3)throw new ArgumentOutOfRangeException("state");
            if((flags&128)!=0)return false;
            if(random==null)throw new ArgumentNullException("random");
            int r=Draw(random,state==1?8:state==2?20:30);
            if(state==2)return r==0&&(template&7)!=0;
            return r==0||(cb1&128)==0;
        }
    }
}
