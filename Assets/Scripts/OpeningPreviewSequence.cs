using System;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    public enum OpeningPreviewSegment { LogoSignature, ProductionCredit, SeriesCredit, Complete }

    // Explicit engineering preview of three SUCCESSFUL, CONDITIONAL fragments.
    // Zero decode/I/O/input/audio/async costs; excludes callback0 entry preparation.
    // This is NOT a complete callback0/intro, game title, or original runtime proof.
    public sealed class OpeningPreviewSequence
    {
        public const int TotalInterrupts = 4225;
        public const int TotalRequestedCounts = 863;
        public const string BundleSha256 = "a3a4b1d2726f3878454d21edc30386c91645b0880c0bed3fd217ded69c81fcd3";
        private readonly OriginalOpeningPresentation presentation;
        private readonly byte[] creditIndices, creditTarget, firstSeries, secondSeries;
        private OriginalOpeningCredit credit;
        private OriginalOpeningSeries series;
        public OpeningPreviewSegment Segment { get; private set; }
        public int ElapsedInterrupts { get; private set; }
        public int RequestedCounts
        {
            get { return presentation.RequestedCounts + (credit == null ? 0 : credit.RequestedCounts)
                + (series == null ? 0 : series.RequestedCounts); }
        }

        public OpeningPreviewSequence(byte[] bundle)
        {
            // Fixed source-verified export ABI, not original malformed-file handling.
            if (bundle == null) throw new ArgumentNullException("bundle");
            if (bundle.Length != 61368) throw new ArgumentException("Unexpected preview bundle length.");
            using (SHA256 hash = SHA256.Create())
            {
                string digest = BitConverter.ToString(hash.ComputeHash(bundle)).Replace("-", "").ToLowerInvariant();
                if (digest != BundleSha256) throw new ArgumentException("Preview bundle source identity mismatch.");
            }
            int offset = 8; // S2OPV001, protected by entire-file SHA.
            byte[] logo = Take(bundle, ref offset, 208 * 112);
            byte[] signature = Take(bundle, ref offset, 208 * 24);
            creditIndices = Take(bundle, ref offset, 400 * 24);
            firstSeries = Take(bundle, ref offset, 144 * 56);
            secondSeries = Take(bundle, ref offset, 384 * 40);
            creditTarget = Take(bundle, ref offset, 48);
            presentation = new OriginalOpeningPresentation(logo, signature);
            Segment = OpeningPreviewSegment.LogoSignature;
        }

        private static byte[] Take(byte[] source, ref int offset, int size)
        {
            byte[] result = new byte[size];
            Buffer.BlockCopy(source, offset, result, 0, size);
            offset += size;
            return result;
        }

        public byte[] CopyRawIndices()
        {
            if (Segment == OpeningPreviewSegment.LogoSignature) return presentation.CopyRawIndices();
            if (Segment == OpeningPreviewSegment.ProductionCredit) return credit.CopyRawIndices();
            return series.CopyRawIndices();
        }

        public byte[] CopyPalette()
        {
            if (Segment == OpeningPreviewSegment.LogoSignature) return presentation.CopyPalette();
            if (Segment == OpeningPreviewSegment.ProductionCredit) return credit.CopyPalette();
            return series.CopyPalette();
        }

        public int AdvanceInterrupts(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            int consumed = 0;
            while (count > 0 && Segment != OpeningPreviewSegment.Complete)
            {
                int part;
                if (Segment == OpeningPreviewSegment.LogoSignature)
                {
                    part = presentation.AdvanceInterrupts(count);
                    if (presentation.Phase == OpeningPresentationPhase.Cleared)
                    {
                        credit = new OriginalOpeningCredit(creditIndices, creditTarget);
                        Segment = OpeningPreviewSegment.ProductionCredit;
                    }
                }
                else if (Segment == OpeningPreviewSegment.ProductionCredit)
                {
                    part = credit.AdvanceInterrupts(count);
                    if (credit.Phase == OpeningCreditPhase.Cleared)
                    {
                        series = new OriginalOpeningSeries(firstSeries, secondSeries);
                        Segment = OpeningPreviewSegment.SeriesCredit;
                    }
                }
                else
                {
                    part = series.AdvanceInterrupts(count);
                    if (series.Phase == OpeningSeriesPhase.Complete) Segment = OpeningPreviewSegment.Complete;
                }
                consumed += part;
                ElapsedInterrupts += part;
                count -= part;
            }
            return consumed;
        }
    }

    // Diagnostic wall-clock bridge ONLY. Nominal PIT1193182Hz/4096, rounded input.
    // Original oscillator/hardware and processing costs are NOT claimed authentic.
    // Absolute elapsed time avoids frame-count-based speed or per-frame lost fractions.
    public sealed class OpeningPreviewClock
    {
        public const int NominalPitInput = 1193182;
        private int delivered;
        private double previousSeconds;
        public int AdvanceTo(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < previousSeconds)
                throw new ArgumentOutOfRangeException("seconds");
            previousSeconds = seconds;
            double target = Math.Floor(seconds * (NominalPitInput / 4096.0));
            int bounded = (int)Math.Min(OpeningPreviewSequence.TotalInterrupts, target);
            int delta = bounded - delivered;
            delivered = bounded;
            return delta;
        }
    }
}
