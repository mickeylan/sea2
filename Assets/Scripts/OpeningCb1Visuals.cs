using System;

namespace Sea2.Prototype
{
    // Actual raw-buffer replay of cb1 via source-record visitation, not IRQ-only
    // batch application. Feed OpeningSkipSession's visitor here; after acceptance
    // the session stops visits, so no same-IRQ future image can be drawn.
    // This is NOT a MonoBehaviour or OS/audio hook and does not render cb0/cb2+.
    public sealed class OpeningCb1Visuals
    {
        private readonly OriginalOpeningEraScroll model;
        private readonly OpeningScrollOrder scroll;
        private readonly OpeningCb1TailOrder tail;
        private readonly byte[] raw,ending;
        private byte[] palette=new byte[48];
        private int lastOrder=-1,frame,tailIndex;
        private bool active;
        public OpeningCb1Visuals(OpeningPollSidecar trace,OpeningPictureBank bank,byte[] initialRaw,byte[] ending)
        {
            if(initialRaw==null || initialRaw.Length!=307200) throw new ArgumentException("Raw640x480 required.");
            if(ending==null) throw new ArgumentNullException("ending");
            model=new OriginalOpeningEraScroll(bank);scroll=new OpeningScrollOrder(trace);tail=new OpeningCb1TailOrder(trace);
            raw=(byte[])initialRaw.Clone();this.ending=(byte[])ending.Clone();
        }
        public byte[] CopyRaw() { return (byte[])raw.Clone(); }
        public byte[] CopyPalette() { return (byte[])palette.Clone(); }
        public void Visit(OpeningPollSidecar.Record record)
        {
            if(record==null) throw new ArgumentNullException("record");
            if(record.Order<=lastOrder) throw new ArgumentException("Cannot replay or rewind visual record.");
            lastOrder=record.Order;
            if(record.Kind=="timer-reset" && record.Site==0x57d2) active=true;
            if(!active) return;
            if(record.Kind=="callback-return" && record.Site==0x5cf2) active=false;
            if(record.Kind=="helper-entry" && record.Site==0x5861) model.DrawInitial(raw);
            if(frame<106 && record.Order==scroll.GetFence(frame).Order)
                model.DrawFrame(raw,frame++);
            if(tailIndex<tail.Count && record.Order==tail.GetStep(tailIndex).Fence.Order)
                tail.GetStep(tailIndex++).Draw(model,raw,ending);
            // Every visited record carries the authenticated state. In particular
            // palette steps apply before their internal non-input wait, not at
            // the next image event or after the accepted poll.
            palette=record.CopyPalette();
        }
    }
}
