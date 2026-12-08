using System;
using System.Collections.Generic;

namespace Sea2.Prototype
{
    // Input-atomic visual fences for cb1 tail only. A helper-entry fence denotes
    // all drawing immediately before that call, not its instruction address.
    // No input occurs between those draws and that helper's first poll.
    public sealed class OpeningCb1TailOrder
    {
        public enum Operation { SecondTitle, ShiftTitle, LeftTitleAndSide, Icon, Ending, Palette }
        public sealed class Step
        {
            public readonly OpeningPollSidecar.Record Fence;
            public readonly Operation Kind;
            public readonly int Frame;
            internal Step(OpeningPollSidecar.Record fence,Operation kind,int frame)
            { Fence=fence; Kind=kind; Frame=frame; }
            public bool Precedes(OpeningPollSidecar.PollSnapshot accepted)
            {
                if(accepted==null) throw new ArgumentNullException("accepted");
                return Fence.Irq<accepted.Irq || (Fence.Irq==accepted.Irq && Fence.Order<accepted.BeginOrder);
            }
            public void Draw(OriginalOpeningEraScroll model,byte[] raw,byte[] ending)
            {
                if(model==null) throw new ArgumentNullException("model");
                switch(Kind)
                {
                    case Operation.SecondTitle: model.DrawSecondTitle(raw,false); break;
                    case Operation.ShiftTitle: model.ShiftTitleLeft(raw); break;
                    case Operation.LeftTitleAndSide: model.DrawSecondTitle(raw,true);model.DrawSidePicture(raw);break;
                    case Operation.Icon: model.DrawIconFrame(raw,Frame);break;
                    case Operation.Ending: model.DrawSidePicture(raw);model.FillOuterPlaneThree(raw);model.DrawEnding(raw,ending);break;
                    // Caller applies Fence.CopyPalette(); never AudioSource gain.
                    case Operation.Palette: break;
                }
            }
        }
        private readonly Step[] steps;
        public int Count { get { return steps.Length; } }
        public Step GetStep(int index)
        {
            if(index<0 || index>=steps.Length) throw new ArgumentOutOfRangeException("index");
            return steps[index];
        }
        public OpeningCb1TailOrder(OpeningPollSidecar trace)
        {
            if(trace==null) throw new ArgumentNullException("trace");
            var list=new List<Step>();int shifts=0,icons=0,titles=0,left=0,end=0,palettes=0;
            for(int i=0;i<trace.RecordCount;i++)
            {
                var r=trace.GetRecord(i);
                if(r.Kind=="helper-entry")
                {
                    if(r.Site==0x593d) {list.Add(new Step(r,Operation.SecondTitle,-1));titles++;}
                    else if(r.Site==0x59b3) list.Add(new Step(r,Operation.ShiftTitle,shifts++));
                    else if(r.Site==0x5a81) {list.Add(new Step(r,Operation.LeftTitleAndSide,-1));left++;}
                    else if(r.Site==0x5b1a || r.Site==0x5bad) list.Add(new Step(r,Operation.Icon,icons++));
                    else if(r.Site==0x5ce2) {list.Add(new Step(r,Operation.Ending,-1));end++;}
                }
                if(r.Kind=="palette-step" && (r.Site==0x5946 || r.Site==0x5a8a || (r.Site==0x51ad && r.RootCallSite==0x5ced)))
                {list.Add(new Step(r,Operation.Palette,-1));palettes++;}
            }
            if(titles!=1 || shifts!=5 || left!=1 || icons!=18 || end!=1 || palettes!=33 || list.Count!=59)
                throw new ArgumentException("cb1 tail source fence scope.");
            steps=list.ToArray();
        }
    }
}
