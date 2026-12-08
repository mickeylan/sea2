using System;

namespace Sea2.Prototype
{
    // Conditional cb1 -> cb2 source-order router. cb0 raw is supplied by caller;
    // cb3+ is deliberately unsupported. Not OS input or a Player/audio hook.
    public sealed class OpeningIntroVisuals
    {
        private readonly OpeningPollSidecar trace;
        private readonly OpeningPictureBank bank;
        private readonly OpeningTextBank fonts;
        private readonly OpeningCb1Visuals cb1;
        private OpeningCb2Visuals cb2;
        private readonly int cb1Start,cb2Start,cb2End;
        private int nextOrder;
        public bool EraStarted { get { return cb2!=null; } }
        public bool SupportedFlowComplete { get { return nextOrder>cb2End; } }
        public OpeningIntroVisuals(OpeningPollSidecar trace,OpeningPictureBank bank,
            OpeningTextBank fonts,byte[] cb0FinalRaw,byte[] ending)
        {
            if(trace==null || bank==null || fonts==null) throw new ArgumentNullException();
            this.trace=trace;this.bank=bank;this.fonts=fonts;
            cb1=new OpeningCb1Visuals(trace,bank,cb0FinalRaw,ending);
            int start=-1,middle=-1,end=-1;
            for(int i=0;i<trace.RecordCount;i++)
            {
                var r=trace.GetRecord(i);
                if(r.Kind=="timer-reset" && r.Site==0x57d2) start=i;
                if(r.Kind=="request" && r.Site==0x6081) middle=i;
                if(r.Kind=="callback-return" && r.Site==0x634d) end=i;
            }
            if(start<0 || middle<=start || end<=middle) throw new ArgumentException("Intro callback boundaries.");
            cb1Start=start;cb2Start=middle;cb2End=end;
        }
        public byte[] CopyRaw() { return cb2==null?cb1.CopyRaw():cb2.CopyRaw(); }
        public byte[] CopyPalette() { return cb2==null?cb1.CopyPalette():cb2.CopyPalette(); }
        // Require the exact owned trace in contiguous source order: missing or
        // substituted records must not silently skip a drawing/callback boundary.
        public void Visit(OpeningPollSidecar.Record record)
        {
            if(record==null) throw new ArgumentNullException("record");
            if(record.Order!=nextOrder || record.Order>=trace.RecordCount ||
                !Object.ReferenceEquals(record,trace.GetRecord(record.Order)))
                throw new ArgumentException("Expected next authenticated source record.");
            nextOrder++;
            if(record.Order<cb1Start || record.Order>cb2End) return;
            if(record.Order<cb2Start) cb1.Visit(record);
            else
            {
                if(cb2==null) cb2=new OpeningCb2Visuals(trace,bank,fonts,cb1.CopyRaw());
                cb2.Visit(record);
            }
        }
    }
}
