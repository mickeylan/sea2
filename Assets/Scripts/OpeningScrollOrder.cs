using System;

namespace Sea2.Prototype
{
    // cb1's 106 composite scroll frame/palette events only, not entry image or
    // tail. No input exists between drawing58af and the final palette operation.
    // The final palette record is therefore an atomic input-interruption fence,
    // NOT a claim that the drawing instruction itself has that record order.
    public sealed class OpeningScrollOrder
    {
        private readonly OpeningPollSidecar.Record[] fences=new OpeningPollSidecar.Record[106];
        public OpeningScrollOrder(OpeningPollSidecar trace)
        {
            if(trace==null) throw new ArgumentNullException("trace");
            int frame=-1,found=0;
            for(int i=0;i<trace.RecordCount;i++)
            {
                var r=trace.GetRecord(i);
                if(r.Kind=="request" && r.Site==0x5875)
                {
                    if(r.Frame!=frame+1 || r.Frame>=106) throw new ArgumentException("Scroll frame order.");
                    frame=r.Frame;
                }
                if(frame>=0 && ((frame<90 && r.Kind=="palette-366-step" && r.Site==0x58c9) ||
                    (frame>=90 && r.Kind=="palette-step" && r.Site==0x58d4)))
                {
                    if(fences[frame]!=null) throw new ArgumentException("Duplicate scroll fence.");
                    fences[frame]=r;found++;
                }
                if(frame==105 && found==106) break;
            }
            if(found!=106) throw new ArgumentException("Missing scroll fences.");
        }
        public OpeningPollSidecar.Record GetFence(int frame)
        {
            if(frame<0 || frame>=106) throw new ArgumentOutOfRangeException("frame");
            return fences[frame];
        }
        // Both absolute IRQ and source order matter. For a continuing interval,
        // its BeginOrder still precedes every subsequent visual operation.
        public bool PrecedesAcceptedPoll(int frame,OpeningPollSidecar.PollSnapshot accepted)
        {
            if(accepted==null) throw new ArgumentNullException("accepted");
            var fence=GetFence(frame);
            return fence.Irq<accepted.Irq || (fence.Irq==accepted.Irq && fence.Order<accepted.BeginOrder);
        }
    }
}
