using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Bounded model of SNR1 subgroup 32, file [07F9,08B9).  It deliberately
    // exposes source identifiers; no unproved translation or facility meaning is added.
    public sealed class JohnWildcardEntrance
    {
        const string SourceSha256 = "207307b23c6f381142c17089a476990c3c3142473cd7892dfa393cccfd374b22";
        static readonly byte[] Code = new byte[] {
            0x0c,0x3f,0x00,0x01,0xac,0x00,0x08,0x07,0xeb,0x00,0x00,0x03,0x8c,0x00,0x00,0x07,
            0xe4,0xc0,0x00,0xc8,0x00,0xb3,0xc7,0xc0,0x00,0xc8,0x00,0xb4,0xc7,0x8c,0x00,0x01,
            0x07,0xf5,0xc0,0x00,0xc8,0x00,0xb5,0xc7,0xc0,0x00,0xc8,0x00,0xb6,0xc7,0x8c,0x00,
            0x02,0x08,0x06,0xc0,0x00,0xc8,0x00,0xb7,0xc7,0xc0,0x00,0xc8,0x00,0xb8,0xc7,0xf8,
            0xad,0x00,0x08,0x39,0xeb,0x00,0x00,0x03,0x8c,0x00,0x00,0x08,0x23,0xc0,0x00,0xc8,
            0x00,0xb9,0xc7,0xc0,0x02,0xcc,0x00,0x00,0xc8,0x00,0xba,0xc7,0x8c,0x00,0x01,0x08,
            0x2e,0xc0,0x00,0xc8,0x00,0xbb,0xc7,0x8c,0x00,0x02,0x08,0x39,0xc0,0x00,0xc8,0x00,
            0xbc,0xc7,0xf2,0xf0,0xf2,0xa0,0x03,0x00,0x0c,0x00,0x07,0x00,0xa9,0xff,0xff,0xff,
            0xff,0xc0,0x02,0xcc,0x00,0x1f,0xc8,0x00,0xbd,0xc7,0xc0,0x01,0xcc,0x00,0x00,0xc8,
            0x00,0xbe,0xc7,0xc0,0x02,0xcc,0x00,0x1f,0xc8,0x00,0xbf,0xc7,0xc0,0x02,0xcc,0x00,
            0x21,0xc8,0x00,0xc0,0xc7,0xc0,0x02,0xcc,0x00,0x1f,0xc8,0x00,0xc1,0xc7,0xc0,0x01,
            0xcc,0x00,0x00,0xc8,0x00,0xc2,0xc7,0xc0,0x02,0xcc,0x00,0x21,0xc8,0x00,0xc3,0xc7
        };

        readonly byte[] state;
        readonly int[] messages;
        readonly int[] slots;
        readonly int[] portraits;
        int page;

        public int Slot { get { return Finished ? -1 : slots[page]; } }
        public int Portrait { get { return Finished ? -1 : portraits[page]; } }
        public int Message { get { return Finished ? -1 : messages[page]; } }
        public bool Finished { get; private set; }
        public int ScriptReturn { get; private set; }
        public byte[] State() { return (byte[])state.Clone(); }
        public static byte[] ScriptBytes() { return (byte[])Code.Clone(); }

        static int W(byte[] s, int p) { return s[p] | s[p + 1] << 8; }
        static void P(byte[] s, int p, int v) { s[p] = (byte)v; s[p + 1] = (byte)(v >> 8); }
        static void VerifySource()
        {
            using (var h = SHA256.Create())
                if (BitConverter.ToString(h.ComputeHash(Code)).Replace("-", "").ToLowerInvariant() != SourceSha256)
                    throw new InvalidDataException("SNR1 wildcard entrance identity");
        }

        public JohnWildcardEntrance(byte[] retained, byte time)
        {
            if (retained == null || retained.Length != 65536) throw new ArgumentException("Retained DS64K");
            VerifySource();
            state = (byte[])retained.Clone();
            state[0x535] = time;
            P(state, 0xde6, 1); // opcode 0C, word variable 003F = 0001

            long actorFactor = (short)W(state, 0x12dc) + (long)state[0x12da];
            uint seed = unchecked((uint)((state[0x532] * (long)state[0x533] * actorFactor + state[0x534] + time) << 8));
            seed = unchecked(seed * 0x5d588b65u + 1u); // EB, original script RNG (not career RNG)
            for (int i = 0; i < 4; i++) state[0xb890 + i] = (byte)(seed >> (8 * i));
            int draw = ((int)(seed >> 8) & 0x7fff) % 3;
            P(state, 0xd68, draw); // EB destination variable 00

            bool set = (state[0xcd6] & 1) != 0; // SNR1 John AC/AD flag 0000, distinct from public flags at D60
            if (!set)
            {
                messages = draw == 0 ? new[] { 0xb3, 0xb4 } : draw == 1 ? new[] { 0xb5, 0xb6 } : new[] { 0xb7, 0xb8 };
                slots = new[] { 0, 0 }; portraits = new[] { -1, -1 }; ScriptReturn = 0; // F8
            }
            else if (draw == 0)
            {
                messages = new[] { 0xb9, 0xba }; slots = new[] { 0, 2 }; portraits = new[] { -1, 0 }; ScriptReturn = 1; // CC 0000; F2
            }
            else
            {
                messages = new[] { draw == 1 ? 0xbb : 0xbc }; slots = new[] { 0 }; portraits = new[] { -1 }; ScriptReturn = 1;
            }
            state[0xb87a] = 0xc7;
        }

        public void CompleteWait()
        {
            if (Finished) throw new InvalidOperationException("Wildcard entrance already finished");
            page++;
            if (page == messages.Length)
            {
                Finished = true;
                state[0xb87a] = (byte)(ScriptReturn == 0 ? 0xf8 : 0xf2);
            }
            else state[0xb87a] = 0xc7;
        }
    }
}
