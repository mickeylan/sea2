using System;
namespace Sea2.Prototype
{
    // One shared original RNG owner. CRT clears DS[BAF2,C2F0), including BD88..8B.
    // Knowing the startup value is not knowing a later entry value when consumers
    // have been omitted. Never silently substitute startup0 at a city boundary.
    public sealed class JohnRandomTimeline
    {
        private readonly JohnSourceRandom random;
        public uint State { get { return random.State; } }
        public long DrawCount { get; private set; }
        public bool IsSynchronized { get; private set; }
        public string MissingConsumer { get; private set; }
        private JohnRandomTimeline(uint state)
        { random=new JohnSourceRandom(state);IsSynchronized=true; }
        public static JohnRandomTimeline AtPostCrt()
        { return new JohnRandomTimeline(0); }
        // Explicit source state for a bounded entry test, never a normal default.
        public static JohnRandomTimeline AtExplicitEntry(uint state)
        { return new JohnRandomTimeline(state); }
        public int Next(int bound)
        {
            if(!IsSynchronized)throw new InvalidOperationException("Original RNG timeline has an uncovered consumer: "+MissingConsumer);
            int result=random.Next(bound);if(bound!=0)DrawCount++;return result;
        }
        // 13D90: one outer menu-input iteration consumes rand100 before1320C.
        // The source result is discarded. Actual polling cadence/input dispatch is
        // the caller's responsibility; mouse-hold inner loops are not this method.
        public int PollMenuInput(Func<int> readInput)
        {
            if(readInput==null)throw new ArgumentNullException("readInput");
            Next(100);return readInput();
        }
        public void MarkUncovered(string source)
        {
            if(string.IsNullOrEmpty(source))throw new ArgumentException("Missing source boundary");
            if(IsSynchronized){MissingConsumer=source;IsSynchronized=false;}
        }
        // No reset/resync setter: city/facility/newgame components must retain this
        // owner. Resolving a gap requires replaying consumers from a proven boundary.
    }
}
