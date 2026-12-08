using System;
using System.Collections.Generic;

namespace Sea2.Prototype
{
    // Explicit, already-accepted helper poll only. Not OS input or live audio.
    // Source: OPEN50e4,4f0d,8947; Python oracle tools/OpeningSkipTiming.py.
    // Opaque teardown calls have zero-time/success assumptions, not emulation.
    public sealed class OriginalOpeningSkipCleanup
    {
        public struct FadeRequest
        {
            public readonly int Irq, Site, Duration;
            public FadeRequest(int irq, int site) { Irq=irq; Site=site; Duration=20; }
        }
        private sealed class PaletteStep
        {
            public int Irq;
            public byte[] Palette;
        }
        private readonly List<PaletteStep> steps=new List<PaletteStep>();
        private readonly FadeRequest[] requests;
        private byte[] current;
        private int cursor, advanced;
        public int StartIrq { get; private set; }
        public int ForegroundEndIrq { get; private set; }
        public int FinalCountdown { get; private set; }
        public int FinalPhase { get; private set; }
        public bool ForegroundComplete { get { return advanced>=ForegroundEndIrq; } }
        // Deliberately no DriverStopped or RuntimeSkipComplete: this model emits
        // AH2 requests; only a separate driver/chip continuation can prove stop.
        public static bool Accepts(int helper, int normalizedAl)
        {
            if(normalizedAl<0 || normalizedAl>255) throw new ArgumentOutOfRangeException("normalizedAl");
            switch(helper)
            {
                case 0x510d: case 0x5131: case 0x516d: return normalizedAl==13 || normalizedAl==32;
                case 0x51b8: case 0x51d5: case 0x520a: return normalizedAl==27;
                default: throw new ArgumentOutOfRangeException("helper");
            }
        }
        public OriginalOpeningSkipCleanup(int helper, int normalizedAl, int irq,
            int countdown, int phase, byte[] palette)
        {
            if(!Accepts(helper,normalizedAl)) throw new ArgumentException("No accepted key at this helper poll");
            if(irq<0 || irq>int.MaxValue-400000) throw new ArgumentOutOfRangeException("irq");
            if(palette==null || palette.Length!=48) throw new ArgumentException("48 palette nibbles required");
            foreach(byte value in palette) if(value>15) throw new ArgumentException("Palette nibble");
            var timer=new OpeningCountdown(countdown,phase);
            current=(byte[])palette.Clone(); StartIrq=irq; advanced=irq-1;
            byte[] next=(byte[])palette.Clone();
            int at=irq;
            // 50f5 calls4f0d before testing changed; even final unchanged call T1.
            while(true)
            {
                bool changed=false;
                for(int i=0;i<48;i++) if(next[i]!=0) { next[i]--; changed=true; }
                if(changed) steps.Add(new PaletteStep { Irq=at, Palette=(byte[])next.Clone() });
                Wait(timer,1,ref at);
                if(!changed) break;
                Wait(timer,4,ref at);
            }
            // 8982 is a CB far-return stub;8949/4fe2 repeats unchanged black T1.
            Wait(timer,1,ref at);
            ForegroundEndIrq=at; FinalCountdown=timer.Value; FinalPhase=timer.Phase;
            requests=new[] { new FadeRequest(irq,0x50e8), new FadeRequest(at,0x896f) };
        }
        private static void Wait(OpeningCountdown timer,int amount,ref int irq)
        {
            timer.AddRequest(amount);
            int wait=timer.InterruptsUntilZero;
            timer.AdvanceInterrupts(wait); irq+=wait;
        }
        public byte[] CopyPalette() { return (byte[])current.Clone(); }
        public FadeRequest[] CopyFadeRequests() { return (FadeRequest[])requests.Clone(); }
        // Absolute IRQ, monotonic, replay each palette transition once. Caller
        // must separately deliver ordered AH2 controls; this method never plays,
        // stops, or fades an AudioSource and never advances another callback.
        public bool Advance(int irq)
        {
            if(irq<advanced) throw new ArgumentOutOfRangeException("irq","Cannot rewind cleanup");
            bool changed=false;
            while(cursor<steps.Count && steps[cursor].Irq<=irq)
            { current=(byte[])steps[cursor++].Palette.Clone(); changed=true; }
            advanced=irq;
            return changed;
        }
    }
}
