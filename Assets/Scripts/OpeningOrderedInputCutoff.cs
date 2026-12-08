using System;

namespace Sea2.Prototype
{
    // Pure conditional source-order dispatcher, NOT OS input or a Player adapter.
    // One key is supplied BEFORE replay, at an explicit authenticated helper poll.
    // The sidecar omits drawing calls: callers must NOT feed its IRQ to existing
    // visual Advance methods (they would also apply later same-IRQ operations).
    public sealed class OpeningOrderedInputCutoff
    {
        private readonly OpeningPollSidecar source;
        private readonly OpeningPollSidecar.PollSnapshot selected;
        private readonly bool accepts;
        private int lastTarget = -1;
        private bool advancing;
        public int NextOrder { get; private set; }
        public int AdvancedIrq { get; private set; }
        public bool InputConsumed { get; private set; }
        public bool IsFaulted { get; private set; }
        public OpeningPollSidecar.PollSnapshot AcceptedPoll { get; private set; }
        public bool IsTruncated { get { return AcceptedPoll != null; } }
        public bool IsComplete { get { return NextOrder == source.RecordCount; } }

        public OpeningOrderedInputCutoff(OpeningPollSidecar source)
        {
            if (source == null) throw new ArgumentNullException("source");
            this.source = source;
            AdvancedIrq = -1;
        }

        public OpeningOrderedInputCutoff(OpeningPollSidecar source, int beginOrder, int irq, int normalizedAl)
            : this(source)
        {
            selected = source.LocatePoll(beginOrder, irq);
            // Other byte-valued ALs are valid rejected input, never queued for a
            // later helper. Acceptance comes from this interval, not a global key.
            accepts = selected.Interval.Begin.AcceptsNormalizedAl(normalizedAl);
        }

        // Replay each permitted record once. Callback must be non-null and must
        // not reenter. A callback failure permanently faults the dispatcher:
        // externally visible effects cannot safely be rolled back or retried.
        // Accepted position is AFTER Begin, BEFORE End, even at End IRQ/F1=0.
        // Returns delivered record count, NOT elapsed IRQs or visual frames.
        public int AdvanceTo(int irq, Action<OpeningPollSidecar.Record> dispatch)
        {
            if (advancing || IsFaulted) throw new InvalidOperationException("Replay is reentrant or faulted.");
            if (dispatch == null) throw new ArgumentNullException("dispatch");
            if (irq < 0 || irq < lastTarget || irq > source.ForegroundEndIrq)
                throw new ArgumentOutOfRangeException("irq", "Monotonic target inside authenticated foreground required.");
            lastTarget = irq;
            if (IsTruncated) return 0;
            advancing = true;
            int delivered = 0;
            try
            {
                while (NextOrder < source.RecordCount)
                {
                    if (selected != null && !InputConsumed && NextOrder > selected.BeginOrder && irq >= selected.Irq)
                    {
                        InputConsumed = true;
                        if (accepts)
                        {
                            AcceptedPoll = selected;
                            AdvancedIrq = selected.Irq;
                            return delivered;
                        }
                    }
                    OpeningPollSidecar.Record record = source.GetRecord(NextOrder);
                    if (record.Irq > irq) break;
                    NextOrder++;
                    dispatch(record);
                    delivered++;
                }
                AdvancedIrq = irq;
                return delivered;
            }
            catch
            {
                IsFaulted = true;
                throw;
            }
            finally { advancing = false; }
        }
    }
}
