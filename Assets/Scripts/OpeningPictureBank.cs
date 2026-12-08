using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Resource identity only. No inferred scene order, palette, masks or placement.
    // Diagnostic exporter: tools/Export-OpeningPictureBank.py. Not normal startup.
    public sealed class OpeningPictureBank
    {
        public const string BankSha256 = "fa858eea624cd3a634b71686a342d720f105ff6132b50a1c03602eaa8bf7d016";
        public const int BankLength = 3226492;
        public const int PictureCount = 107;
        private readonly Dictionary<int, Picture> pictures = new Dictionary<int, Picture>();

        public sealed class Picture
        {
            public int Record { get; private set; }
            public int Index { get; private set; }
            public int Width { get; private set; }
            public int Height { get; private set; }
            public string Id { get { return "opening.picture." + Record.ToString("D2") + "." + Index.ToString("D2"); } }
            private readonly byte[] pixels;
            internal Picture(int record, int index, int width, int height, byte[] pixels)
            {
                Record = record; Index = index; Width = width; Height = height; this.pixels = pixels;
            }
            public byte[] CopyIndices() { return (byte[])pixels.Clone(); }
        }

        private static int Word(byte[] bytes, int offset)
        {
            return bytes[offset] | (bytes[offset + 1] << 8);
        }
        private static int Dword(byte[] bytes, int offset)
        {
            uint value = (uint)(bytes[offset] | (bytes[offset + 1] << 8) |
                (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24));
            if (value > int.MaxValue) throw new ArgumentException("Picture bank unsigned value exceeds bound.");
            return (int)value;
        }

        public OpeningPictureBank(byte[] bank)
        {
            if (bank == null) throw new ArgumentNullException("bank");
            if (bank.Length != BankLength) throw new ArgumentException("Unexpected picture bank length.");
            // Own bytes before validation; callers cannot mutate validated resources later.
            bank = (byte[])bank.Clone();
            using (SHA256 hash = SHA256.Create())
            {
                string digest = BitConverter.ToString(hash.ComputeHash(bank)).Replace("-", "").ToLowerInvariant();
                if (digest != BankSha256) throw new ArgumentException("Opening picture bank source identity mismatch.");
            }
            byte[] magic = { 83, 50, 79, 80, 66, 48, 48, 49 }; // S2OPB001
            for (int i = 0; i < magic.Length; i++)
                if (bank[i] != magic[i]) throw new ArgumentException("Picture bank magic mismatch.");
            if (Dword(bank, 8) != PictureCount) throw new ArgumentException("Picture bank count mismatch.");
            int end = 12 + PictureCount * 16;
            for (int i = 0; i < PictureCount; i++)
            {
                int entry = 12 + i * 16;
                int record = Word(bank, entry), index = Word(bank, entry + 2);
                int width = Word(bank, entry + 4), height = Word(bank, entry + 6);
                int offset = Dword(bank, entry + 8), length = Dword(bank, entry + 12);
                int key = record * 65536 + index;
                if (record >= 14 || pictures.ContainsKey(key) || width < 1 || width > 640 ||
                    height < 1 || height > 480 || length != width * height || offset != end ||
                    length > bank.Length - offset)
                    throw new ArgumentException("Picture bank entry bounds or identity mismatch.");
                byte[] pixels = new byte[length];
                Buffer.BlockCopy(bank, offset, pixels, 0, length);
                for (int pixel = 0; pixel < length; pixel++)
                    if (pixels[pixel] > 15) throw new ArgumentException("Picture palette index exceeds four bits.");
                pictures.Add(key, new Picture(record, index, width, height, pixels));
                end += length;
            }
            if (end != bank.Length) throw new ArgumentException("Picture bank trailing bytes.");
        }

        public Picture Get(int record, int index)
        {
            if (record < 0 || record >= 14 || index < 0 || index > 65535)
                throw new ArgumentOutOfRangeException("record/index");
            Picture result;
            if (!pictures.TryGetValue(record * 65536 + index, out result))
                throw new ArgumentException("No such opening resource record/subpicture.");
            return result;
        }
    }
}
