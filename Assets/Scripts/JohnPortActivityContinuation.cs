using System;
namespace Sea2.Prototype
{
    // One completed OUTER BAC6 activity, never a nested business->parent return.
    // Owns BC67 post-input-drain -> B390 -> B41A -> next B332 entry.
    // Host retains responsibility for B516 city music/input drain and supplies
    // the real B303 repaint. A true B41A Returned is NOT a calendar increment.
    public sealed class JohnPortActivityContinuation
    {
        readonly JohnPortDayCycle cycle;
        readonly JohnPortPaletteState palettes;
        readonly JohnDriverIrqClock clock;
        readonly bool continueOrdinaryCalendar;
        public bool CalendarContinued {get;private set;}
        JohnPortActivityEntry entry;
        byte[] state;
        public bool Finished {get;private set;}
        public bool ReturnedDay {get;private set;}
        public bool Interrupted {get;private set;}
        public byte[] State(){return (byte[])state.Clone();}
        public JohnPortActivityContinuation(byte[] latestChild,byte duration,bool durationAlreadyPublished,JohnPortDayCycle persistentCycle,JohnPortPaletteState sourcePalettes,JohnDriverIrqClock sharedClock,Action<byte[]> redrawCity,int activityGeneration=0,bool continueInMonth=false)
        {
            if(latestChild==null||latestChild.Length!=65536)throw new ArgumentException("Latest child DS64K");
            if(persistentCycle==null||sourcePalettes==null||sharedClock==null||redrawCity==null)throw new ArgumentNullException("cycle/palettes/clock/B303");
            if(persistentCycle.Stage!=JohnPortDayCycle.Phase.Activity)throw new InvalidOperationException("No suspended outer activity");
            if(activityGeneration!=persistentCycle.ActivityGeneration)throw new InvalidOperationException("Stale outer activity generation");
            if(sharedClock.Busy)throw new InvalidOperationException("Global F1 already owned");
            // The host's ordinary in-month adapter must carry the live outer
            // calendar as well as generation: tick24 recurs after sleeping.
            // Preserve original interrupt-sentinel handling in the low-level
            // default continuation; this guard is only its bounded host mode.
            if(continueInMonth&&!OriginalGameTime.HasInterruptSentinel(latestChild[0x533],latestChild[0x534],latestChild[0x535])){
                byte[] live=persistentCycle.State();
                for(int field=0x532;field<=0x534;field++)if(latestChild[field]!=live[field])
                    throw new InvalidOperationException("Stale outer activity calendar");
            }
            if(latestChild[0xcae]!=0)throw new NotSupportedException("Persistent John port0 continuation only");
            if(duration<2||duration>4)throw new NotSupportedException("Retained source rand3+2 duration required");
            // Existing trade/port-block adapters already publish duration. Admit
            // them only when that value matches the SAME persistent activity.
            // Normalize ONLY private535 from that authenticated activity clock
            // so BA11 redraw precedes the sole source B390 publication. Never
            // restore an entire stale activity snapshot or subtract blindly.
            if(durationAlreadyPublished&&latestChild[0x535]!=unchecked((byte)(persistentCycle.State()[0x535]+duration)))
                throw new InvalidOperationException("Already-published duration lacks current activity provenance");
            if(!durationAlreadyPublished&&latestChild[0x535]!=persistentCycle.State()[0x535])
                throw new InvalidOperationException("Unpublished activity changed clock before B390");
            cycle=persistentCycle;palettes=sourcePalettes;clock=sharedClock;continueOrdinaryCalendar=continueInMonth;
            state=(byte[])latestChild.Clone();
            if(durationAlreadyPublished)state[0x535]=persistentCycle.State()[0x535];
            // B81A B516/B303 precedes returning BAC6's retained AL. B3A5
            // redraw is separate and observes the added535 before sleep72.
            redrawCity(state);
            state=palettes.PublishActivityReturn(state,duration,redrawCity);
            cycle.ResumeActivity(state);
        }
        public void Poll(long now)
        {
            if(Finished)return;
            if(entry!=null)
            {
                entry.Poll(now);state=entry.State();
                if(entry.Finished){cycle.CompleteActivityEntry(state);Finished=true;}
                return;
            }
            if(cycle.Stage==JohnPortDayCycle.Phase.ActivityEntry)
            {
                entry=new JohnPortActivityEntry(cycle.State(),palettes,clock);
                entry.Poll(now);state=entry.State();
                if(entry.Finished){cycle.CompleteActivityEntry(state);Finished=true;}
                return;
            }
            if(cycle.Stage==JohnPortDayCycle.Phase.Returned){
                if(continueOrdinaryCalendar){cycle.ContinueOrdinaryInMonth();CalendarContinued=true;state=cycle.State();return;}
                ReturnedDay=true;Finished=true;state=cycle.State();return;
            }
            if(cycle.Stage==JohnPortDayCycle.Phase.Interrupted){Interrupted=true;Finished=true;state=cycle.State();return;}
            cycle.Poll();state=cycle.State();
        }
    }
}
