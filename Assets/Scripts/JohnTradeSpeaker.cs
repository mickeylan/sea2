using System;
namespace Sea2.Prototype
{
    // MAIN9076 ->9010. No RNG, no DS writes, no invented default69.
    public static class JohnTradeSpeaker
    {
        public static int Select(byte[] state)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("Expected full DS64K", "state");
            int selected=255;
            foreach(int duty in new[]{4,3,5,2,6})
                for(int slot=0;slot<30;slot++)
                {
                    int person=state[0x2e1b+slot];if(person==255)continue;
                    selected=person;
                    // 5BF8 u8 index *50; no <120 admission in this selector.
                    if(state[0x12b6+50*person+0x2e]==duty)return selected;
                }
            return selected;
        }
    }
}
