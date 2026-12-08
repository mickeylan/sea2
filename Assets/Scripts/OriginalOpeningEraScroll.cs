using System;

namespace Sea2.Prototype
{
    // Bounded cb1 source operations through5a3c; later callbacks not invented. Raw640x480 VRAM coordinates, NOT visible origin.
    // Timing/palette supplied separately by authenticated OpeningSceneTiming model.
    public sealed class OriginalOpeningEraScroll
    {
        public const int Width = 536, ScrollHeight = 120, FrameCount = 106;
        private readonly byte[] background, strip, secondTitle, sidePicture;
        private readonly byte[][] icons = new byte[5][];
        public OriginalOpeningEraScroll(OpeningPictureBank bank)
        {
            if (bank == null) throw new ArgumentNullException("bank");
            OpeningPictureBank.Picture first = bank.Get(0, 4), second = bank.Get(0, 5);
            if (first.Width != Width || first.Height != 128 || second.Width != Width || second.Height != ScrollHeight)
                throw new ArgumentException("Era source dimensions mismatch.");
            background = first.CopyIndices(); strip = second.CopyIndices();
            OpeningPictureBank.Picture title = bank.Get(0, 6), side = bank.Get(0, 8);
            if (title.Width != 552 || title.Height != 128 || side.Width != 112 || side.Height != 152)
                throw new ArgumentException("Tail source dimensions mismatch.");
            secondTitle = title.CopyIndices(); sidePicture = side.CopyIndices();
            for (int i = 0; i < 5; i++)
            {
                OpeningPictureBank.Picture icon = bank.Get(0, 10 + i);
                if (icon.Width != 32 || icon.Height != 32) throw new ArgumentException("Icon dimensions.");
                icons[i] = icon.CopyIndices();
            }
        }
        // Mode0 opaque write: zeros overwrite too. Clear-entry is an explicit fixture condition.
        // Callers can instead preserve their existing VRAM outside the source rectangles.
        public void DrawInitial(byte[] raw)
        {
            Validate(raw);
            for (int row = 0; row < 128; row++)
                Buffer.BlockCopy(background, row * Width, raw, (160 + row) * 640 + 40, Width);
        }
        public void DrawFrame(byte[] raw, int frame)
        {
            Validate(raw);
            if (frame < 0 || frame >= FrameCount) throw new ArgumentOutOfRangeException("frame");
            // 2cec consumes268 source bytes per row, but BH=3 at2d1d writes
            // planes0..2 ONLY. Preserve destination plane3, unlike initial mode0.
            for (int row = 0; row < ScrollHeight; row++)
            {
                int source = ((frame + row) % ScrollHeight) * Width;
                int destination = (164 + row) * 640 + 40;
                for (int x = 0; x < Width; x++)
                    raw[destination + x] = (byte)((raw[destination + x] & 8) | (strip[source + x] & 7));
            }
        }
        // 5914 decodepic6,5936 mode0. Later59e7 copies SAME picture6 at x0,
        // before5a18 replaces [52] withpic8; source lifetime must not be reversed.
        public void DrawSecondTitle(byte[] raw, bool atLeft)
        {
            Validate(raw);
            for (int row = 0; row < 128; row++)
                Buffer.BlockCopy(secondTitle, row * 552, raw, (160 + row) * 640 + (atLeft ? 0 : 40), 552);
        }
        // 59ac->2d5e, source segment0 selects2de8; copy73 bytes of74,
        // i.e.584px left by8. Preserve fourth plane and final8px of each row.
        public void ShiftTitleLeft(byte[] raw)
        {
            Validate(raw);
            for (int row = 0; row < 128; row++)
                for (int x = 0; x < 584; x++)
                {
                    int destination = (160 + row) * 640 + x;
                    raw[destination] = (byte)((raw[destination] & 8) | (raw[destination + 8] & 7));
                }
        }
        // 5a18 decodepic8,5a3c mode0,x66bytes/y112/w14bytes/h152.
        public void DrawSidePicture(byte[] raw)
        {
            Validate(raw);
            for (int row = 0; row < 152; row++)
                Buffer.BlockCopy(sidePicture, row * 112, raw, (152 + row) * 640 + 528, 112);
        }
        // 5a93..5b23: sidepic8 restore then paired mode4 icons, five frames.
        // 5b29..5bb6:13 more frames, si1..13, fixed positions, slot si&3.
        public void DrawIconFrame(byte[] raw, int frame)
        {
            Validate(raw);
            if (frame < 0 || frame >= 18) throw new ArgumentOutOfRangeException("frame");
            DrawSidePicture(raw);
            int si = frame < 5 ? frame : frame - 4;
            int slot = frame < 5 ? si : si & 3;
            int topX = frame < 5 ? (si + 33) * 16 : 76 * 8;
            int bottomX = frame < 5 ? (38 - si) * 16 : 66 * 8;
            DrawIcon(raw, icons[slot], topX, 152);
            DrawIcon(raw, icons[slot], bottomX, 272);
        }
        private static void DrawIcon(byte[] raw, byte[] pixels, int x, int y)
        {
            // mode4 at582 ORs four source planes to GC bitmask: index0
            // preserves all destination planes, every nonzero source replaces all.
            for (int row = 0; row < 32; row++)
                for (int col = 0; col < 32; col++)
                {
                    byte pixel = pixels[row * 32 + col];
                    if (pixel != 0) raw[(y + row) * 640 + x + col] = pixel;
                }
        }
        public void FillOuterPlaneThree(byte[] raw)
        {
            Validate(raw);
            // 5c03/5c1b->2e15; rows0..139 and340..479 only.
            for (int row = 0; row < 480; row++)
                if (row < 140 || row >= 340)
                    for (int x = 0; x < 640; x++) raw[row * 640 + x] |= 8;
        }
        // 5c7d->1713 then5c9d->75e:640x128 low-three-plane copy at(0,160).
        public void DrawEnding(byte[] raw, byte[] asset)
        {
            Validate(raw);
            if (asset == null || asset.Length != 81932) throw new ArgumentException("Ending length.");
            using (System.Security.Cryptography.SHA256 hash = System.Security.Cryptography.SHA256.Create())
                if (BitConverter.ToString(hash.ComputeHash(asset)).Replace("-", "").ToLowerInvariant() !=
                    "1487d207a0f3c385a73428c6e9b578a14a76ef0edfa17f51550fd8dc987ce8e2")
                    throw new ArgumentException("Ending source identity.");
            for (int i = 0; i < 81920; i++)
                raw[160 * 640 + i] = (byte)((raw[160 * 640 + i] & 8) | asset[12 + i]);
        }
        private static void Validate(byte[] raw)
        {
            if (raw == null) throw new ArgumentNullException("raw");
            if (raw.Length != 640 * 480) throw new ArgumentException("Expected raw640x480 VRAM buffer.");
        }
    }
}
