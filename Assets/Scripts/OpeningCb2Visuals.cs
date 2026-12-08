using System;
using System.Collections.Generic;

namespace Sea2.Prototype
{
    // cb2 raw-buffer visitor for OpeningSkipSession, NOT a Player/audio hook.
    // Helper-entry fences group preceding drawing with no intervening input;
    // they do not claim to be the drawing instruction's actual record order.
    public sealed class OpeningCb2Visuals
    {
        private enum Operation { Text, Restore, Picture, Shift }
        private sealed class Step
        {
            public int Order,Frame;
            public Operation Kind;
        }
        private readonly Step[] steps;
        private readonly int beginOrder,endOrder;
        private readonly byte[] raw,text,saved,picture,edge;
        private byte[] palette=new byte[48];
        private OriginalOpeningReveal reveal=new OriginalOpeningReveal();
        private int lastOrder=-1,cursor;

        public OpeningCb2Visuals(OpeningPollSidecar trace,OpeningPictureBank bank,OpeningTextBank fonts,byte[] initialRaw)
        {
            if(trace==null || bank==null || fonts==null) throw new ArgumentNullException();
            if(initialRaw==null || initialRaw.Length!=307200) throw new ArgumentException("Raw640x480 required.");
            raw=(byte[])initialRaw.Clone();
            text=OpeningPlanarBuffer.Decode(fonts.Render(8,72,40),576,40);
            var image=bank.Get(1,0);var side=bank.Get(2,0);
            if(image.Width!=640 || image.Height!=200 || side.Width!=320 || side.Height!=200)
                throw new ArgumentException("cb2 source dimensions.");
            picture=image.CopyIndices();edge=OpeningPlanarBuffer.Encode(side.CopyIndices(),320,200);
            // 60da fills the full640x200 rectangle;60ff captures its576x40 text area.
            saved=new byte[576*40];for(int i=0;i<saved.Length;i++) saved[i]=7;
            int begin=-1,end=-1,texts=0,restores=0,pictures=0,frames=0;
            var list=new List<Step>();
            for(int i=0;i<trace.RecordCount;i++)
            {
                var r=trace.GetRecord(i);
                if(r.Kind=="request" && r.Site==0x6081) begin=r.Order;
                if(begin<0) continue;
                if(r.Kind=="callback-return" && r.Site==0x634d) {end=r.Order;break;}
                if(r.Kind!="helper-entry") continue;
                if(r.Site==0x615c) list.Add(new Step{Order=r.Order,Kind=Operation.Text,Frame=texts++});
                else if(r.Site==0x620e) list.Add(new Step{Order=r.Order,Kind=Operation.Restore,Frame=restores++});
                else if(r.Site==0x6249) {list.Add(new Step{Order=r.Order,Kind=Operation.Picture});pictures++;}
                else if(r.Site==0x632b)
                {
                    if((frames&1)!=0) list.Add(new Step{Order=r.Order,Kind=Operation.Shift,Frame=frames});
                    frames++;
                }
            }
            if(begin<0 || end<begin || texts!=8 || restores!=8 || pictures!=1 || frames!=80 || list.Count!=57)
                throw new ArgumentException("cb2 source fence scope.");
            beginOrder=begin;endOrder=end;steps=list.ToArray();
        }
        public byte[] CopyRaw() { return (byte[])raw.Clone(); }
        public byte[] CopyPalette() { return (byte[])palette.Clone(); }
        public void Visit(OpeningPollSidecar.Record record)
        {
            if(record==null) throw new ArgumentNullException("record");
            if(record.Order<=lastOrder) throw new ArgumentException("Cannot replay or rewind visual record.");
            lastOrder=record.Order;
            if(record.Order<beginOrder || record.Order>endOrder) return;
            if(cursor<steps.Length && record.Order==steps[cursor].Order)
            {
                Step step=steps[cursor++];
                switch(step.Kind)
                {
                    case Operation.Text:
                        if(step.Frame==0)
                        {
                            for(int i=140*640;i<340*640;i++) raw[i]=7;
                            reveal=new OriginalOpeningReveal();
                        }
                        reveal.Draw(raw,text,4,180,72,40);break;
                    case Operation.Restore:
                        if(step.Frame==0) reveal=new OriginalOpeningReveal();
                        reveal.Draw(raw,saved,4,180,72,40);break;
                    case Operation.Picture: Buffer.BlockCopy(picture,0,raw,140*640,picture.Length);break;
                    case Operation.Shift:
                        OriginalOpeningReveal.ShiftInsert(raw,edge,(step.Frame&0xfe)<<1,160,0,100,80,200);break;
                }
            }
            // In particular6339 palette changes FOLLOW632b's poll. Acceptance
            // stops visits before that record, even when the IRQ is identical.
            palette=record.CopyPalette();
        }
    }
}
