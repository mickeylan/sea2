using System;

namespace Sea2.Prototype
{
    // Conditional foreground coordinator, not OS input, a visual renderer, or
    // music synthesis. Opaque calls remain the visitor's explicit responsibility.
    public sealed class OpeningSkipSession
    {
        public struct MusicControl
        {
            public readonly int Irq, Site, Duration;
            public readonly bool RepeatDisable;
            public MusicControl(int irq,int site,int duration,bool repeatDisable)
            { Irq=irq; Site=site; Duration=duration; RepeatDisable=repeatDisable; }
        }
        private readonly OpeningPollCursor cursor;
        private OriginalOpeningSkipCleanup cleanup;
        private int advanced=-1, emitted;
        public OpeningPollSidecar.PollSnapshot AcceptedPoll { get { return cursor.AcceptedPoll; } }
        public int? AcceptedAl { get { return cursor.AcceptedAl; } }
        public bool Skipping { get { return cleanup!=null; } }
        public bool ForegroundComplete { get { return cleanup!=null?cleanup.ForegroundComplete:cursor.Complete; } }
        public int? SkipForegroundEndIrq { get { return cleanup==null?(int?)null:cleanup.ForegroundEndIrq; } }
        public OpeningSkipSession(OpeningPollSidecar trace) { cursor=new OpeningPollCursor(trace); }
        // Null until acceptance; never substitutes trace palette for live visuals.
        public byte[] CopyCleanupPalette() { return cleanup==null?null:cleanup.CopyPalette(); }
        // Controls delivered here are requests only, NOT evidence a driver consumed
        // them. Internal stop can precede the second foreground AH2 request.
        // Callbacks must not re-enter; on callback failure discard this session.
        public void AdvanceTo(int irq, Action<OpeningPollSidecar.Record> visit,
            Func<OpeningPollSidecar.PollSnapshot,int?> read, Action<MusicControl> music)
        {
            if(irq<0 || irq<advanced) throw new ArgumentOutOfRangeException("irq");
            if(visit==null || read==null || music==null) throw new ArgumentNullException();
            if(cleanup==null)
            {
                cursor.AdvanceTo(irq,r=>{
                    visit(r);
                    if(r.Kind=="music-repeat-disable") music(new MusicControl(r.Irq,r.Site,0,true));
                    else if(r.Kind=="music-fade-request") music(new MusicControl(r.Irq,r.Site,r.Duration,false));
                },read);
                if(cursor.AcceptedPoll!=null)
                {
                    var s=cursor.AcceptedPoll;
                    cleanup=new OriginalOpeningSkipCleanup(s.Helper,cursor.AcceptedAl.Value,
                        s.Irq,s.F1,s.Phase,s.CopyPalette());
                }
            }
            if(cleanup!=null)
            {
                var requests=cleanup.CopyFadeRequests();
                while(emitted<requests.Length && requests[emitted].Irq<=irq)
                {
                    var r=requests[emitted++];
                    music(new MusicControl(r.Irq,r.Site,r.Duration,false));
                }
                cleanup.Advance(irq);
            }
            advanced=irq;
        }
    }
}
