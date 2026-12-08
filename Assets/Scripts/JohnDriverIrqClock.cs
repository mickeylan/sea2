using System;
namespace Sea2.Prototype
{
    // One application-lifetime nominal PIT4096 clock, NOT a captured DOS epoch
    // or audio playback cursor. Caller provides monotonic elapsed microseconds.
    // FMDRV F1 advances before BIOS/music gates and therefore survives BGM stop.
    public sealed class JohnDriverIrqClock
    {
        const long Divisor=4096000000L;
        readonly OriginalSeaWaitCounter f1=new OriginalSeaWaitCounter(0,0);
        object owner;
        long time,irq;
        public long Irqs {get{return irq;}}
        public bool Busy {get{return owner!=null;}}
        public ushort Remaining {get{return f1.Remaining;}}
        public void Synchronize(long elapsedMicroseconds)
        {
            if(elapsedMicroseconds<time||elapsedMicroseconds<0||elapsedMicroseconds>long.MaxValue/1193182L)throw new ArgumentOutOfRangeException("elapsedMicroseconds");
            long next=elapsedMicroseconds*1193182L/Divisor;
            // F1 read and writes are serialized by this main-thread owner.
            // Once zero, extra IRQs cannot affect completion. Request resets its
            // phase, so idle IRQs need not be replayed into an unknown phase.
            while(irq<next&&f1.Remaining!=0){irq++;f1.Irq();}
            irq=next;time=elapsedMicroseconds;
        }
        public void BeginWait(object requester,ushort count,long elapsedMicroseconds)
        {
            if(requester==null)throw new ArgumentNullException("requester");
            Synchronize(elapsedMicroseconds);
            if(owner!=null)throw new InvalidOperationException("Original global F1 wait already owned");
            owner=requester;f1.Request(1,count);
        }
        // 59D7 may return early on accepted input without clearing F1's word.
        // Release serialized caller ownership, leaving actual counter untouched.
        public void ReleaseOnInput(object requester)
        {
            if(requester==null||!Object.ReferenceEquals(owner,requester))throw new InvalidOperationException("Not the global F1 wait owner");
            owner=null;
        }
        public bool CompleteWait(object requester,long elapsedMicroseconds)
        {
            if(requester==null||!Object.ReferenceEquals(owner,requester))throw new InvalidOperationException("Not the global F1 wait owner");
            Synchronize(elapsedMicroseconds);if(f1.Request(0,0)!=0)return false;
            owner=null;return true;
        }
    }
}
