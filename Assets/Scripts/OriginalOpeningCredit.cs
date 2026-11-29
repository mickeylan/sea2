using System;

namespace Sea2.Prototype
{
    public enum OpeningCreditPhase { FadeIn, Hold, FadeOut, Cleared }

    // Isolated OPEN5657..56bf after the preceding clear. NOT whole callback0/player.
    // Caller supplies the conditional DSf6 target; runtime target writers are unclosed.
    // RAW address space only, DS5c=0 NORMAL; explicit ideal IRQs, no seconds/audio/input.
    public sealed class OriginalOpeningCredit
    {
        public const int Width = 400, Height = 24, LogicalX = 120, LogicalY = 174;
        public const int RawWidth = 640, RawRows = 480, RawY = 214, PlaneByteOffset = 17135;
        private readonly byte[] raw = new byte[RawWidth * RawRows];
        private readonly byte[] target;
        private readonly byte[] colors = new byte[48];
        private readonly OpeningCountdown timer = new OpeningCountdown();
        private bool changed, betweenCalls;
        public OpeningCreditPhase Phase { get; private set; }
        public int ElapsedInterrupts { get; private set; }
        public int RequestedCounts { get; private set; }
        public int FadeInCalls { get; private set; }
        public int FadeOutCalls { get; private set; }
        public int ChangedCalls { get; private set; }

        public OriginalOpeningCredit(byte[] indices, byte[] targetBrg)
        {
            Validate(indices, Width * Height, "indices");
            Validate(targetBrg, 48, "targetBrg");
            target = (byte[])targetBrg.Clone();
            for (int y = 0; y < Height; y++)
                Buffer.BlockCopy(indices, y * Width, raw, (RawY + y) * RawWidth + LogicalX, Width);
            Phase = OpeningCreditPhase.FadeIn;
            Step();
        }

        private static void Validate(byte[] source, int size, string name)
        {
            // Engineering safety contracts, not original invalid-input behavior.
            if (source == null) throw new ArgumentNullException(name);
            if (source.Length != size) throw new ArgumentException("Unexpected dimensions", name);
            for (int i = 0; i < source.Length; i++)
                if (source[i] > 15) throw new ArgumentException("Expected four-bit values", name);
        }

        public byte[] CopyRawIndices() { return (byte[])raw.Clone(); }
        public byte[] CopyPalette() { return (byte[])colors.Clone(); }

        private void Wait(int count)
        {
            RequestedCounts += count;
            timer.AddRequest(count);
        }

        private void Step()
        {
            changed = false;
            for (int i = 0; i < colors.Length; i++)
            {
                byte dest = Phase == OpeningCreditPhase.FadeIn ? target[i] : (byte)0;
                if (colors[i] == dest) continue;
                colors[i] = (byte)(colors[i] + (colors[i] < dest ? 1 : -1));
                changed = true; // PRE-step difference, including last changing step.
            }
            if (Phase == OpeningCreditPhase.FadeIn) FadeInCalls++; else FadeOutCalls++;
            if (changed) ChangedCalls++;
            betweenCalls = false;
            Wait(1); //4f0d internal, even the final no-change call.
        }

        private void FinishWait()
        {
            if (Phase == OpeningCreditPhase.Hold)
            {
                Phase = OpeningCreditPhase.FadeOut;
                Step();
            }
            else if (betweenCalls) Step();
            else if (changed)
            {
                if (Phase == OpeningCreditPhase.FadeIn)
                {
                    betweenCalls = true;
                    Wait(1); //4fbc extra1, NOT preceding logo's extra4.
                }
                else Step(); //52e4: NO extra wait between changed calls.
            }
            else if (Phase == OpeningCreditPhase.FadeIn)
            {
                Phase = OpeningCreditPhase.Hold;
                Wait(120); //51d5 input/Escape/host costs are not simulated.
            }
            else
            {
                Array.Clear(raw, 0, raw.Length); //56bc a10 after final no-change wait.
                Phase = OpeningCreditPhase.Cleared;
            }
        }

        // Returns consumed IRQs only; terminal overshoot belongs to unmodeled continuation.
        public int AdvanceInterrupts(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            int consumed = 0;
            while (count > 0 && Phase != OpeningCreditPhase.Cleared)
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
