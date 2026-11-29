using System;

namespace Sea2.Prototype
{
    public enum OpeningSeriesPhase { FadeIn, BetweenTargets, Reveal, Hold, FadeOut, ClearHold, Complete }

    // Isolated OPEN56bf..57ce, "from its / REKOEITION SERIES", NOT game title/player.
    // Cleared black entry, successful raw-tail decode, FILE DS2a6/2d6, DS5c=0.
    // RAW addressing only; no BIOS calls, visible-origin/seconds/audio/input claim.
    public sealed class OriginalOpeningSeries
    {
        public const int RawWidth = 640, RawRows = 480;
        public const int FirstWidth = 144, FirstHeight = 56, FirstX = 248, FirstY = 132;
        public const int SecondWidth = 384, SecondHeight = 40, SecondX = 128, SecondY = 188;
        public const int FirstPlaneByteOffset = 13791, SecondPlaneByteOffset = 18256;
        private readonly byte[] raw = new byte[RawWidth * RawRows];
        private readonly OriginalOpeningLogo palette = new OriginalOpeningLogo();
        private readonly OpeningCountdown timer = new OpeningCountdown();
        private byte[] colors;
        private bool changed;
        private int postRequests;
        public OpeningSeriesPhase Phase { get; private set; }
        public int ElapsedInterrupts { get; private set; }
        public int RequestedCounts { get { return palette.RequestedCounts + postRequests; } }
        public int PaletteCalls { get { return palette.PaletteCalls + FadeCalls; } }
        public int ChangedCalls { get { return palette.ChangedSteps + FadeChangedCalls; } }
        public int FadeCalls { get; private set; }
        public int FadeChangedCalls { get; private set; }

        public OriginalOpeningSeries(byte[] first, byte[] second)
        {
            Validate(first, FirstWidth * FirstHeight, "first");
            Validate(second, SecondWidth * SecondHeight, "second");
            Draw(first, FirstWidth, FirstHeight, FirstX, FirstY);
            Draw(second, SecondWidth, SecondHeight, SecondX, SecondY);
            colors = palette.CopyPalette();
            Phase = OpeningSeriesPhase.FadeIn;
        }

        private static void Validate(byte[] source, int size, string name)
        {
            // Engineering guards, not original malformed-resource behavior.
            if (source == null) throw new ArgumentNullException(name);
            if (source.Length != size) throw new ArgumentException("Unexpected dimensions", name);
            for (int i = 0; i < source.Length; i++)
                if (source[i] > 7) throw new ArgumentException("Expected three-plane indices", name);
        }

        private void Draw(byte[] source, int width, int height, int x, int y)
        {
            // 75e->649 mode0 writes planes1/2/4 only, including zero bits.
            // Plane8 is retained (zero in this cleared-entry slice).
            for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                {
                    int dest = (y + 40 + row) * RawWidth + x + col;
                    raw[dest] = (byte)((raw[dest] & 8) | source[row * width + col]);
                }
        }

        public byte[] CopyRawIndices() { return (byte[])raw.Clone(); }
        public byte[] CopyPalette() { return (byte[])colors.Clone(); }

        private void Wait(int count)
        {
            postRequests += count;
            timer.AddRequest(count);
        }

        private void StepFade()
        {
            changed = false;
            for (int i = 0; i < colors.Length; i++)
                if (colors[i] != 0) { colors[i]--; changed = true; }
            FadeCalls++;
            if (changed) FadeChangedCalls++;
            Wait(1); //52e4: internal only, NO52cd extra4. Final no-change still waits1.
        }

        private void FinishWait()
        {
            if (Phase == OpeningSeriesPhase.Hold)
            {
                Phase = OpeningSeriesPhase.FadeOut;
                StepFade();
            }
            else if (Phase == OpeningSeriesPhase.FadeOut)
            {
                if (changed) StepFade();
                else
                {
                    Array.Clear(raw, 0, raw.Length); //57c2 a10 after final no-change wait.
                    Phase = OpeningSeriesPhase.ClearHold;
                    Wait(60); //57c9 51d5 BEFORE callback0 returns, not callback1 time.
                }
            }
            else Phase = OpeningSeriesPhase.Complete;
        }

        // Returns consumed IRQs; overshoot belongs to unmodeled continuation.
        public int AdvanceInterrupts(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            int consumed = 0;
            while (count > 0 && Phase != OpeningSeriesPhase.Complete)
            {
                int part;
                if (palette.Phase != OpeningLogoPhase.Complete)
                {
                    part = palette.AdvanceInterrupts(count);
                    colors = palette.CopyPalette();
                    if (palette.Phase == OpeningLogoPhase.Complete)
                    {
                        Phase = OpeningSeriesPhase.Hold;
                        Wait(120);
                    }
                    else if (palette.Phase == OpeningLogoPhase.Hold) Phase = OpeningSeriesPhase.BetweenTargets;
                    else if (palette.Phase == OpeningLogoPhase.Reveal) Phase = OpeningSeriesPhase.Reveal;
                }
                else
                {
                    part = Math.Min(count, timer.InterruptsUntilZero);
                    timer.AdvanceInterrupts(part);
                    if (timer.Value == 0) FinishWait();
                }
                consumed += part;
                ElapsedInterrupts += part;
                count -= part;
            }
            return consumed;
        }
    }
}
