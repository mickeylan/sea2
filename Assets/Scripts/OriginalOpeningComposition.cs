using System;

namespace Sea2.Prototype
{
    // Static memory snapshots only. Does NOT establish BIOS mode, CRTC start,
    // visible screen Y/aspect, timing or asynchronous writers. Not a Player.
    // Source/call audit: tools/Trace-OriginalOpeningDisplay.py.
    public static class OriginalOpeningComposition
    {
        public const int RawWidth = 640, RawRows = 480, BytesPerPlane = 38400;
        public const int LogicalYBias = 40;
        public const int SignatureX = 216, SignatureY = 224;
        public const int SignatureWidth = 208, SignatureHeight = 24;
        public const int SignaturePlaneOffset = 21147;

        // Conditional A000 memory result, using ordinary planar VGA semantics,
        // DF=0, cleared38400-byte planes and successful resource preparation.
        // Index0 is copied opaquely. 52a2 completes BEFORE signature drawing;
        // this API deliberately does not consume IRQs or advance that model.
        public static byte[] CreateRawSnapshot(byte[] logo, byte[] signature, bool includeSignature)
        {
            Validate(logo, 208 * 112, "logo");
            Validate(signature, SignatureWidth * SignatureHeight, "signature");
            byte[] result = new byte[RawWidth * RawRows];
            Blit(result, logo, 208, 112, 216, 96);
            if (includeSignature)
                Blit(result, signature, SignatureWidth, SignatureHeight, SignatureX, SignatureY);
            return result;
        }

        private static void Validate(byte[] pixels, int length, string name)
        {
            if (pixels == null) throw new ArgumentNullException(name);
            if (pixels.Length != length) throw new ArgumentException("Unexpected source dimensions", name);
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i] > 15) throw new ArgumentException("Expected four-bit palette index", name);
        }

        private static void Blit(byte[] destination, byte[] source, int width, int height, int x, int y)
        {
            for (int row = 0; row < height; row++)
                Array.Copy(source, row * width, destination,
                    (row + y + LogicalYBias) * RawWidth + x, width);
        }
    }
}
