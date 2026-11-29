using System;

namespace Sea2.Prototype
{
    // FMDRV INT66 F1 countdown subset. No music/CPU emulation or wall-clock conversion.
    // COM129b sets PIT divisor4096; IRQ1ee/200 adds53 to an 8-bit phase.
    public sealed class OpeningCountdown
    {
        public const int PitDivisor = 4096;
        public const int PhaseIncrement = 53;
        public int Value { get; private set; }
        public int Phase { get; private set; }

        public OpeningCountdown(int value = 0, int phase = 0)
        {
            if (value < 0 || value > 65535) throw new ArgumentOutOfRangeException("value");
            if (phase < 0 || phase > 255) throw new ArgumentOutOfRangeException("phase");
            Value = value;
            Phase = phase;
        }

        // OPEN4a46 read/add/write wraps a WORD; FMDRV177 resets phase on EVERY write.
        public void AddRequest(int count)
        {
            if (count < 0 || count > 65535) throw new ArgumentOutOfRangeException("count");
            Value = (Value + count) & 65535;
            Phase = 0;
        }

        public int InterruptsUntilZero
        {
            get { return Value == 0 ? 0 : (256 * Value - Phase + 52) / PhaseIncrement; }
        }

        public void AdvanceInterrupts(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            long sum = Phase + (long)PhaseIncrement * count;
            Value = (int)Math.Max(0L, Value - sum / 256);
            Phase = (int)(sum % 256);
        }
    }

    public enum OpeningLogoPhase { FadeIn, Hold, Reveal, Complete }

    // Bounded OPEN52a2 recipe only, assuming entry at black, no input or host cost.
    // Not the whole callback5548, not an intro player, not original runtime evidence.
    // Source audit/independent event fixture: tools/Trace-OriginalOpeningLogo.py.
    public sealed class OriginalOpeningLogo
    {
        public const int LogicalX = 216, LogicalY = 96, Width = 208, Height = 112;
        // OPEN32e adds40 before multiplying80; display start/CRT origin NOT established.
        public const int VramPlaneOffset = 10907;
        private readonly byte[] current = new byte[48];
        private readonly OpeningCountdown timer = new OpeningCountdown();
        private enum WaitKind { Palette, BetweenSteps, BetweenTargets }
        private WaitKind waitKind;
        private bool changed;
        public OpeningLogoPhase Phase { get; private set; }
        public int ElapsedInterrupts { get; private set; }
        public int RequestedCounts { get; private set; }
        public int PaletteCalls { get; private set; }
        public int ChangedSteps { get; private set; }

        public OriginalOpeningLogo()
        {
            Phase = OpeningLogoPhase.FadeIn;
            Step(); //52a2 jumps directly to the first palette call, not an initial wait4.
        }

        // B,R,G triples in OPEN DS2a6 / DS2d6, before optional DS5c inversion.
        public static byte[] Target(bool second)
        {
            byte[] result = new byte[48];
            result[7] = 11;
            result[18] = result[19] = result[20] = 15;
            if (second) result[21] = result[22] = result[23] = 15;
            return result;
        }

        public byte[] CopyPalette() { return (byte[])current.Clone(); }

        private void Wait(int count, WaitKind kind)
        {
            waitKind = kind;
            RequestedCounts += count;
            timer.AddRequest(count);
        }

        private void Step()
        {
            byte[] target = Target(Phase == OpeningLogoPhase.Reveal);
            changed = false;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] == target[i]) continue;
                changed = true; //4f0d returns PRE-step difference, including reaching target.
                if (current[i] < target[i]) current[i]++;
                else current[i]--;
            }
            PaletteCalls++;
            if (changed) ChangedSteps++;
            Wait(1, WaitKind.Palette); //Even a no-change palette call waits1 at4fab.
        }

        private void FinishWait()
        {
            if (waitKind == WaitKind.BetweenTargets)
            {
                Phase = OpeningLogoPhase.Reveal;
                Step();
            }
            else if (waitKind == WaitKind.BetweenSteps) Step();
            else if (changed)
            {
                if (Phase == OpeningLogoPhase.FadeIn) Wait(4, WaitKind.BetweenSteps);
                else Step(); //Second target loop has no explicit wait4.
            }
            else if (Phase == OpeningLogoPhase.FadeIn)
            {
                Phase = OpeningLogoPhase.Hold;
                Wait(60, WaitKind.BetweenTargets);
            }
            else Phase = OpeningLogoPhase.Complete;
        }

        // Returns IRQs consumed until completion; any overshoot is left unconsumed.
        // IRQ count is explicit: not Update frames, not assumed60Hz, not elapsed seconds.
        public int AdvanceInterrupts(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            int consumed = 0;
            while (count > 0 && Phase != OpeningLogoPhase.Complete)
            {
                int part = Math.Min(count, timer.InterruptsUntilZero);
                timer.AdvanceInterrupts(part);
                count -= part;
                consumed += part;
                ElapsedInterrupts += part;
                if (timer.Value == 0) FinishWait();
            }
            return consumed;
        }
    }
}
