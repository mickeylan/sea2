using System;
namespace Sea2.Prototype
{
    // Original99CE/9918/5998 state machine. The shared clock's epoch is a
    // documented host compatibility choice, not a captured DOS IRQ phase.
    public sealed class JohnPaletteTransition
    {
        byte[] state;
        readonly byte[] target;
        readonly JohnDriverIrqClock clock;
        bool waiting;
        public bool Finished {get;private set;}
        public int ChangedPasses {get;private set;}
        public int WaitsCompleted {get;private set;}
        public ushort[] LastHardwareWords {get;private set;}
        public JohnPaletteTransition(byte[] retained,byte[] goal,JohnDriverIrqClock sharedClock)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("DS64K");
            if(goal==null||goal.Length!=48)throw new ArgumentException("48palette components");
            if(sharedClock==null)throw new ArgumentNullException("sharedClock");
            if(sharedClock.Busy)throw new InvalidOperationException("Global F1 already owned");
            for(int i=0;i<48;i++)if(goal[i]>15||retained[0xbcd6+i]>15)throw new NotSupportedException("Initialized nibble palette required");
            state=(byte[])retained.Clone();target=(byte[])goal.Clone();clock=sharedClock;LastHardwareWords=new ushort[0];
            // Original99CE reads03EA ONCE on entry, not at every iteration.
            Finished=state[0x3ea]!=0;
        }
        public byte[] State(){return (byte[])state.Clone();}
        public bool Poll(long elapsedMicroseconds)
        {
            if(Finished)return false;
            if(waiting)
            {
                if(!clock.CompleteWait(this,elapsedMicroseconds))return false;
                waiting=false;WaitsCompleted++;
            }
            else clock.Synchronize(elapsedMicroseconds);
            bool changed;ushort[] words;byte[] next=JohnPortPaletteState.StepCurrent(state,target,out changed,out words);
            state=next;LastHardwareWords=words;
            if(!changed){Finished=true;return false;}
            ChangedPasses++;clock.BeginWait(this,1,elapsedMicroseconds);waiting=true;return true;
        }
    }
}
