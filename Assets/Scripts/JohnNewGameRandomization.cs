using System;
namespace Sea2.Prototype
{
    // Source1695C and16854 only, not the full16949 initialization pipeline.
    // Entry RNG must be synchronized by its owner; never restarted here.
    public static class JohnNewGameRandomization
    {
        public static int Apply(byte[] state,JohnRandomTimeline random)
        {
            if(state==null || state.Length!=65536)throw new ArgumentException("DS64K");
            if(random==null)throw new ArgumentNullException("random");
            if(!random.IsSynchronized)throw new InvalidOperationException("Unknown source entry RNG");
            long before=random.DrawCount;
            state[0x12b6+0x23]=(byte)random.Next(101);
            for(int i=0;i<98;i++)state[0x7f8c+7*i+6]|=0x80;
            int cleared=0;
            while(cleared<50)
            {
                int record=0x7f8c+7*random.Next(98);
                if((state[record+6]&0x80)!=0){state[record+6]&=0x7f;cleared++;}
            }
            int chosen=0;
            while(chosen<10)
            {
                int index=random.Next(98),record=0x7f8c+7*index;
                if((state[record+6]&0x80)==0 || state[record+4]>=90)continue;
                state[record+4]=(byte)(90+chosen);
                // 5CDE AL50h ->8248+80*20; write+12h then DI+=14h.
                state[0x8248+80*20+chosen*20+0x12]=(byte)index;chosen++;
            }
            return checked((int)(random.DrawCount-before));
        }
    }
}
