using System;

namespace Sea2.Prototype
{
    // Conditional ordered trace interpreter. NOT OS acquisition, keyboard release,
    // visual-event mapping, or a runtime audio bridge. The caller implements the
    // source opaque drain/release records; no modern-key equivalence is implied.
    public sealed class OpeningPollCursor
    {
        private readonly OpeningPollSidecar trace;
        private OpeningPollSidecar.PollInterval active;
        private int nextOrder, nextIrq, nextPoll;
        public OpeningPollSidecar.PollSnapshot AcceptedPoll { get; private set; }
        public int? AcceptedAl { get; private set; }
        public int NextOrder { get { return nextOrder; } }
        public bool Complete { get { return nextOrder==trace.RecordCount; } }
        public OpeningPollCursor(OpeningPollSidecar trace)
        {
            if(trace==null) throw new ArgumentNullException("trace");
            this.trace=trace;
        }
        private bool Poll(int irq, Func<OpeningPollSidecar.PollSnapshot,int?> read)
        {
            var snapshot=trace.LocatePoll(active.Begin.Order,irq);
            int? al=read(snapshot);
            if(al.HasValue && (al.Value<0 || al.Value>255))
                throw new ArgumentOutOfRangeException("normalizedAl");
            if(!al.HasValue || !active.Begin.AcceptsNormalizedAl(al.Value)) return false;
            AcceptedPoll=snapshot; AcceptedAl=al; return true;
        }
        // Whole IRQ batches only. Each helper is polled once per inclusive IRQ,
        // in source order, including zero-F1 helpers. A rejected AL is consumed,
        // not carried into another helper. Once accepted, no later record runs.
        // Delegate failure is fatal: discard this cursor rather than replay input.
        public void AdvanceTo(int irq, Action<OpeningPollSidecar.Record> visit,
            Func<OpeningPollSidecar.PollSnapshot,int?> read)
        {
            if(irq<nextIrq-1) throw new ArgumentOutOfRangeException("irq");
            if(visit==null || read==null) throw new ArgumentNullException();
            if(AcceptedPoll!=null || Complete) return;
            int end=Math.Min(irq,trace.ForegroundEndIrq);
            for(;nextIrq<=end;nextIrq++)
            {
                // A continuing interval polls before its END/F1-zero test and
                // before any following records at this same IRQ.
                if(active!=null && Poll(nextIrq,read)) return;
                while(nextOrder<trace.RecordCount && trace.GetRecord(nextOrder).Irq==nextIrq)
                {
                    var record=trace.GetRecord(nextOrder++);
                    visit(record);
                    if(record.Kind=="poll-interval-end") active=null;
                    if(record.Kind=="poll-interval-begin")
                    {
                        active=trace.GetPoll(nextPoll++);
                        if(active.Begin.Order!=record.Order)
                            throw new InvalidOperationException("Poll cursor identity.");
                        if(Poll(nextIrq,read)) return;
                    }
                }
            }
        }
    }
}
