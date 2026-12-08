using System;
namespace Sea2.Prototype
{
    // Persistent FEA:B41A local[bp-1], starting at the first B332/BC67
    // suspension. The host must complete B332's visual/activity return before
    // ResumeActivity. This owner NEVER increments the calendar itself.
    public sealed class JohnPortDayCycle
    {
        public enum Phase { Activity, Catchup, Weather, ActivityEntry, DayEnd, Tail, Returned, Interrupted }
        byte[] state;
        readonly JohnPortDailyInputs inputs;
        readonly Func<int,int> random;
        // Enclosing 63BD local month length is captured once, not recomputed
        // from a later child. Monthly/yearly owners remain unsupported here.
        readonly byte calendarYear,calendarMonth;
        readonly int cachedMonthLength;
        byte calendarDay;
        public Phase Stage {get;private set;}
        public int Cursor {get;private set;}
        public int FleetCalls {get;private set;}
        // Host-only suspension identity; not an emulated DS field or RNG draw.
        public int ActivityGeneration {get;private set;}
        public byte[] State(){return (byte[])state.Clone();}
        public JohnPortDayCycle(byte[] firstActivity,JohnPortDailyInputs runtimeInputs,Func<int,int> sharedRandom)
        {
            Check(firstActivity);
            if(runtimeInputs==null||sharedRandom==null)throw new ArgumentNullException("daily inputs/random");
            // Deliberately no reconstruction of arbitrary existing sessions.
            if(firstActivity[0xcae]!=0||firstActivity[0xcad]!=24||firstActivity[0x535]!=24||firstActivity[0xa4aa]!=1||firstActivity[0x3ea]!=0)
                throw new NotSupportedException("First normal John B41A activity provenance required");
            calendarYear=firstActivity[0x532];calendarMonth=firstActivity[0x533];calendarDay=firstActivity[0x534];
            cachedMonthLength=OriginalGameTime.MonthLength(calendarYear,calendarMonth);
            state=(byte[])firstActivity.Clone();inputs=runtimeInputs;random=sharedRandom;Cursor=24;Stage=Phase.Activity;
        }
        static void Check(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("DS65536");}
        static bool Interrupted(byte[] s){return OriginalGameTime.HasInterruptSentinel(s[0x533],s[0x534],s[0x535]);}
        // B475..B47C: latest returned childDS, NEVER the entry snapshot.
        // B390, B303, palette selection and A4AA publication belong to B332.
        public void ResumeActivity(byte[] completedB332)
        {
            Check(completedB332);if(Stage!=Phase.Activity)throw new InvalidOperationException("B332 not suspended");
            if(completedB332[0xcae]!=0)throw new NotSupportedException("Port0 cycle only");
            // B49A unsigned comparison also admits a wrapped/lower535:
            // skip fleets, then B452 republishes the retained local cursor.
            state=(byte[])completedB332.Clone();Stage=Interrupted(state)?Phase.Interrupted:Phase.Catchup;
        }
        // One original AD79 call per poll. Slots70..71 still increment local,
        // but never select fictitious fleet records. C2EA is published first.
        void Fleet()
        {
            if(Cursor<70){byte[] next=(byte[])state.Clone();next[0xc2ea]=(byte)Cursor;next=inputs.StepFleet(next,random);state=next;FleetCalls++;}
            Cursor++;
        }
        public void Poll()
        {
            if(Stage==Phase.Catchup)
            {
                if(Cursor<state[0x535]){Fleet();return;}
                if(state[0x3ea]!=0){Stage=Phase.Interrupted;return;}
                state[0x535]=(byte)Cursor;
                if(Cursor>=72){Stage=Phase.DayEnd;return;}
                Stage=OriginalGameTime.WeatherDue(state[0xcad],(byte)Cursor)?Phase.Weather:Phase.ActivityEntry;return;
            }
            if(Stage==Phase.Weather){state=inputs.Weather().Apply(state,random);Stage=Phase.ActivityEntry;return;}
            if(Stage==Phase.DayEnd){if(state[0x3ea]!=0){Stage=Phase.Interrupted;return;}state=JohnPortDayEnd.Apply(state,random);Cursor=0;Stage=Phase.Tail;return;}
            if(Stage==Phase.Tail){if(Cursor<state[0xcad]){Fleet();return;}Stage=Phase.Returned;}
        }
        // Explicit enclosing 63DF -> 63CD -> 71F0(port no-op) -> B41A.
        // Never invoked by Poll: true B41A return still has no calendar write.
        // Reuse this object's mutable inputs, RNG and suspension generation.
        public void ContinueOrdinaryInMonth()
        {
            if(Stage!=Phase.Returned)throw new InvalidOperationException("No true B41A return");
            if(state[0xcae]!=0||state[0x3ea]!=0||Interrupted(state)||state[0x532]!=calendarYear||state[0x533]!=calendarMonth||state[0x534]!=calendarDay)
                throw new NotSupportedException("Ordinary unchanged enclosing port calendar required");
            int next=calendarDay+1;
            if(next>=cachedMonthLength)throw new NotSupportedException("Monthly9155 owner required before next B41A");
            if(state[0xcad]!=0&&state[0xcad]!=24)throw new NotSupportedException("Next port B41A CAD0-or24 required");
            // All preflight limits above are atomic. The supported branch writes
            // exactly the source day increment and new B41A clock publication.
            state=(byte[])state.Clone();calendarDay=(byte)next;state[0x534]=calendarDay;
            Cursor=state[0xcad];state[0x535]=(byte)Cursor;
            Stage=OriginalGameTime.WeatherDue(state[0xcad],(byte)Cursor)?Phase.Weather:Phase.ActivityEntry;
        }
        // Called only AFTER the host's B332 entry palette/IRQ work finishes.
        // Child activity may then begin. This does not rerun weather.
        public void CompleteActivityEntry(byte[] completedEntry)
        {
            Check(completedEntry);if(Stage!=Phase.ActivityEntry)throw new InvalidOperationException("No pending B332 entry");
            if(completedEntry[0xcae]!=0||completedEntry[0x535]!=Cursor)throw new InvalidOperationException("B332 entry changed cycle identity");
            state=(byte[])completedEntry.Clone();ActivityGeneration++;Stage=Phase.Activity;
        }
    }
}
