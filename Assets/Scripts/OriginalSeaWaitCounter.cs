namespace Sea2.Prototype
{
    // FMDRV INT66/F1 and IRQ0200. Pure register-state arithmetic, NOT a running
    // driver, realtime timer or permission to execute original interrupts.
    public sealed class OriginalSeaWaitCounter
    {
        public byte Phase { get; private set; }
        public ushort Remaining { get; private set; }
        public OriginalSeaWaitCounter(byte phase,ushort remaining)
        {Phase=phase;Remaining=remaining;}
        // AL!=0 sets BX and clears byte123. AL0 only reads word126.
        public ushort Request(byte al,ushort bx)
        {if(al!=0){Remaining=bx;Phase=0;}return Remaining;}
        public void Irq()
        {
            int next=Phase+0x35;Phase=(byte)(next&255);
            if(next>255&&Remaining!=0)Remaining--;
        }
    }
}
