using System;

namespace Sea2.Prototype
{
    public enum OpeningPresentationPhase { Logo, SignatureHold, FadeOut, Cleared }

    // OPEN5548 prefix through5654 only: logo -> retained-logo+signature -> fade -> clear.
    // Indexed RAW address-space buffer, NOT chosen video mode, CRTC origin or visible crop.
    // No input, audio, CPU/I/O/async cost; explicit ideal IRQs, not Unity frames/seconds.
    // Source/fixture audit: tools/Trace-OriginalOpeningDisplay.py.
    public sealed class OriginalOpeningPresentation
    {
        public const int RawWidth = 640, RawRows = 480, LogicalYBias = 40;
        public const int SignatureX = 216, SignatureLogicalY = 224;
        public const int SignatureWidth = 208, SignatureHeight = 24;
        public const int SignaturePlaneByteOffset = 21147;
        private readonly byte[] raw = new byte[RawWidth * RawRows];
        private readonly byte[] signature;
        private readonly OriginalOpeningLogo logo = new OriginalOpeningLogo();
        private readonly OpeningCountdown timer = new OpeningCountdown();
        private byte[] colors;
        private bool changed, waitingBetweenFadeSteps;
        private int postLogoRequests;
        public OpeningPresentationPhase Phase { get; private set; }
        public int ElapsedInterrupts { get; private set; }
        public int FadeCalls { get; private set; }
        public int FadeChangedSteps { get; private set; }
        public int RequestedCounts { get { return logo.RequestedCounts + postLogoRequests; } }

        public OriginalOpeningPresentation(byte[] logoIndices, byte[] signatureIndices)
        {
            // Engineering safety contracts, not assertions about original invalid input.
            byte[] first = CopyResource(logoIndices, OriginalOpeningLogo.Width * OriginalOpeningLogo.Height);
            signature = CopyResource(signatureIndices, SignatureWidth * SignatureHeight);
            colors = logo.CopyPalette();
            Phase = OpeningPresentationPhase.Logo;
            Blit(first, OriginalOpeningLogo.Width, OriginalOpeningLogo.Height,
                OriginalOpeningLogo.LogicalX, OriginalOpeningLogo.LogicalY);
        }

        private static byte[] CopyResource(byte[] source, int length)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (source.Length != length) throw new ArgumentException("Resource dimensions do not match.");
            byte[] copy = (byte[])source.Clone();
            for (int i = 0; i < copy.Length; i++)
                if (copy[i] > 15) throw new ArgumentException("Expected four-bit palette indices.");
            return copy;
        }

        private void Blit(byte[] source, int width, int height, int x, int logicalY)
        {
            // Mode0 copies all four planes; zero is opaque, not a transparency key.
            for (int y = 0; y < height; y++)
                Buffer.BlockCopy(source, y * width, raw, (logicalY + LogicalYBias + y) * RawWidth + x, width);
        }

        public byte[] CopyRawIndices() { return (byte[])raw.Clone(); }
        public byte[] CopyPalette()
        {
            return Phase == OpeningPresentationPhase.Logo ? logo.CopyPalette() : (byte[])colors.Clone();
        }

        private void Wait(int count)
        {
            postLogoRequests += count;
            timer.AddRequest(count);
        }

        private void BeginSignature()
        {
            colors = logo.CopyPalette();
            Blit(signature, SignatureWidth, SignatureHeight, SignatureX, SignatureLogicalY);
            Phase = OpeningPresentationPhase.SignatureHold;
            Wait(120); //564b51d5; original input flush/release/Escape path is NOT simulated.
        }

        private void FadeStep()
        {
            changed = false;
            for (int i = 0; i < colors.Length; i++)
            {
                if (colors[i] == 0) continue;
                colors[i]--;
                changed = true; //4f0d returns PRE-step difference.
            }
            FadeCalls++;
            if (changed) FadeChangedSteps++;
            waitingBetweenFadeSteps = false;
            Wait(1); //Always, including the final no-change call.
        }

        private void FinishWait()
        {
            if (Phase == OpeningPresentationPhase.SignatureHold)
            {
                Phase = OpeningPresentationPhase.FadeOut;
                FadeStep();
            }
            else if (waitingBetweenFadeSteps) FadeStep();
            else if (changed)
            {
                waitingBetweenFadeSteps = true;
                Wait(4); //52cd: even the last changing step has this extra wait.
            }
            else
            {
                Array.Clear(raw, 0, raw.Length); //5654a10 only after fade's final wait.
                Phase = OpeningPresentationPhase.Cleared;
            }
        }

        // Returns consumed ideal IRQs, leaves overshoot unconsumed at this slice's end.
        public int AdvanceInterrupts(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            int consumed = 0;
            while (count > 0 && Phase != OpeningPresentationPhase.Cleared)
            {
                int part;
                if (Phase == OpeningPresentationPhase.Logo)
                {
                    part = logo.AdvanceInterrupts(count);
                    if (logo.Phase == OpeningLogoPhase.Complete) BeginSignature();
                }
                else
                {
                    part = Math.Min(count, timer.InterruptsUntilZero);
                    timer.AdvanceInterrupts(part);
                    if (timer.Value == 0) FinishWait();
                }
                count -= part;
                consumed += part;
                ElapsedInterrupts += part;
            }
            return consumed;
        }
    }
}
