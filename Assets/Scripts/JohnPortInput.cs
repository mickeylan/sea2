namespace Sea2.Prototype
{
    // MAIN 0000:3FC5 -> 1FD9:1361 -> 0FEA:BA28.
    // Pure byte/rectangle translation, not BIOS typematic or poll-RNG emulation.
    public static class JohnPortInput
    {
        private static readonly int[,] Rectangles = {
            {528,304,576,344,56}, {552,336,600,376,54},
            {528,368,576,408,50}, {504,336,552,376,52},
            {528,304,576,344,30}, {552,336,600,376,28},
            {528,368,576,408,31}, {504,336,552,376,29},
            {618,72,639,152,47}, {618,152,639,232,42},
            {618,232,639,312,43}, {618,312,639,392,61}
        };

        public static int Translate(int gameByte)
        {
            if(gameByte==32)gameByte=13;
            switch(gameByte)
            {
                case 0x16: return '/';
                case 0x14: return '*';
                case 0x02: case '-': return '+';
                case 0x19: case '+': return '=';
                default: return gameByte;
            }
        }

        public static int Hit(int gameByte,int x,int y)
        {
            if(gameByte==0)return -1;
            int key=Translate(gameByte);
            for(int i=0;i<12;i++)
                if(key==Rectangles[i,4] ||
                    (x>=Rectangles[i,0] && x<=Rectangles[i,2] &&
                     y>=Rectangles[i,1] && y<=Rectangles[i,3]))return i;
            return -1;
        }
    }
}
