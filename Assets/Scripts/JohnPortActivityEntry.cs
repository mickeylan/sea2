using System;
namespace Sea2.Prototype
{
    // FEA B332..B38B, port branch. One99C5 pass is NOT99E8 convergence:
    // its final5998(1) must return BEFORE B34E publishes A4AA and B36B
    // replaces the target. The same application-global F1 owns both waits.
    public sealed class JohnPortActivityEntry
    {
        enum Phase { Prefix, SingleWait, PrefixConverge, CityConverge, Done }
        byte[] state;
        readonly JohnPortPaletteState palettes;
        readonly JohnDriverIrqClock clock;
        JohnPaletteTransition transition;
        Phase phase;
        public bool Finished {get{return phase==Phase.Done;}}
        public int SinglePassWaits {get;private set;}
        public int ConvergenceWaits {get;private set;}
        public ushort[] LastHardwareWords {get;private set;}
        public byte[] State(){return (byte[])state.Clone();}
        public JohnPortActivityEntry(byte[] retained,JohnPortPaletteState sourcePalettes,JohnDriverIrqClock sharedClock)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("DS64K");
            if(sourcePalettes==null||sharedClock==null)throw new ArgumentNullException("palettes/clock");
            if(retained[0xcae]>=100)throw new NotSupportedException("Port B332 entry only");
            if(sharedClock.Busy)throw new InvalidOperationException("Global F1 already owned");
            // Validate selectors before any clock ownership or mutable publication.
            if(retained[0xc2d6]==0)sourcePalettes.CityTarget(retained[0x535]);
            for(int i=0;i<48;i++)if(retained[0x8c36+i]>15||retained[0xbcd6+i]>15)throw new NotSupportedException("Initialized nibble palettes required");
            state=(byte[])retained.Clone();palettes=sourcePalettes;clock=sharedClock;LastHardwareWords=new ushort[0];
        }
        byte[] Target(){byte[] target=new byte[48];Array.Copy(state,0x8c36,target,0,48);return target;}
        void City()
        {
            if(state[0xc2d6]==0)Array.Copy(palettes.CityTarget(state[0x535]),0,state,0x8c36,48);
            transition=new JohnPaletteTransition(state,Target(),clock);phase=Phase.CityConverge;
        }
        // Poll exclusively before normal input, including the final frame.
        public void Poll(long now)
        {
            if(Finished)return;
            LastHardwareWords=new ushort[0];
            if(phase==Phase.SingleWait)
            {
                if(!clock.CompleteWait(this,now))return;
                SinglePassWaits++;state[0xa4aa]=1;City();
            }
            if(phase==Phase.Prefix)
            {
                int flag=state[0xa4aa];
                if(flag==1)
                {
                    bool changed;ushort[] words;state=JohnPortPaletteState.StepCurrent(state,Target(),out changed,out words);LastHardwareWords=words;
                    if(changed){clock.BeginWait(this,1,now);phase=Phase.SingleWait;return;}
                    state[0xa4aa]=0;City();
                }
                else if(flag==2)
                {
                    state[0xa4aa]=0;transition=new JohnPaletteTransition(state,Target(),clock);phase=Phase.PrefixConverge;
                }
                else
                {
                    if(flag==0&&(state[0xcb3]&15)==0)
                    {
                        // FEA9914 returns0 without target write when inverted or
                        // not exactly one of its four clock boundaries.
                        int tick=state[0x535];bool load=state[0xc2d6]==0&&(tick==12||tick==24||tick==48||tick==60);
                        if(load)Array.Copy(palettes.CityTarget(tick),0,state,0x8c36,48);
                        state[0xa4aa]=(byte)(load?1:0);
                    }
                    City();
                }
            }
            if(phase==Phase.PrefixConverge||phase==Phase.CityConverge)
            {
                int before=transition.WaitsCompleted;transition.Poll(now);ConvergenceWaits+=transition.WaitsCompleted-before;
                state=transition.State();LastHardwareWords=transition.LastHardwareWords;
                if(!transition.Finished)return;
                if(phase==Phase.PrefixConverge){City();return;}
                phase=Phase.Done;
            }
        }
    }
}
