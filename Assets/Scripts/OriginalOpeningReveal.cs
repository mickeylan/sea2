using System;

namespace Sea2.Prototype
{
    // OPEN file2975..2a3f, successful in-bounds four-plane path only.
    // Source indices abstract the original interleaved four bytes per eight pixels.
    public sealed class OriginalOpeningReveal
    {
        public byte Mask { get; private set; }
        public OriginalOpeningReveal() { Mask = 0x80; }
        public void Draw(byte[] raw, byte[] source, int xByte, int y, int widthBytes, int height)
        {
            if(raw==null || raw.Length!=640*480 || source==null || widthBytes<=0 || height<=0 ||
                xByte<0 || xByte+widthBytes>80 || y<0 || y+height>400 || source.Length!=widthBytes*8*height)
                throw new ArgumentException("Reveal bounds.");
            foreach(byte pixel in source)if(pixel>15)throw new ArgumentException("Reveal source index.");
            int width=widthBytes*8;
            for(int row=0;row<height;row++)
            {
                for(int col=0;col<width;col++)
                {
                    byte pixel=source[row*width+col];
                    // 29bc..29df: OR all source planes, AND rotating mask;
                    // clear selected nonzero source pixels then OR each plane.
                    if(pixel!=0 && (Mask & (0x80>>(col&7)))!=0)
                        raw[(y+40+row)*640+xByte*8+col]=pixel;
                }
                Mask=Rotate(Mask,((height-row)&3)+1);
            }
            Mask=(byte)(Mask|Rotate(Mask,5));
        }
        // 2a43 single selected-plane masked replacement. Unlike2975 this also
        // clears selected zero-source bits; remaining three planes stay untouched.
        public void DrawPlane(byte[] raw,byte[] source,int xByte,int y,int widthBytes,int height,int plane)
        {
            if(raw==null || raw.Length!=307200 || source==null || widthBytes<=0 || height<=0 ||
                xByte<0 || xByte+widthBytes>80 || y<0 || y+height>400 ||
                source.Length!=widthBytes*8*height || plane<0 || plane>3)
                throw new ArgumentException("Plane reveal bounds.");
            foreach(byte pixel in source)if(pixel>15)throw new ArgumentException("Plane reveal index.");
            int width=widthBytes*8,bit=1<<plane;
            for(int row=0;row<height;row++)
            {
                for(int col=0;col<width;col++)
                    if((Mask&(128>>(col&7)))!=0)
                    {
                        int d=(y+40+row)*640+xByte*8+col;
                        raw[d]=(byte)((raw[d]&~bit)|(source[row*width+col]&bit));
                    }
                Mask=Rotate(Mask,((height-row)&3)+1);
            }
            Mask=(byte)(Mask|Rotate(Mask,5));
        }
        // 2d5e nonzero-source-segment branch. This consumes three raw bytes per
        // source row; rowStep is NOT an image width. Plane3 never shifts or inserts.
        public static void ShiftInsert(byte[] raw,byte[] planeBytes,int offset,int rowStep,
            int xByte,int y,int widthBytes,int height)
        {
            if(raw==null || raw.Length!=640*480 || planeBytes==null || offset<0 || rowStep<0 ||
                widthBytes<2 || xByte<0 || xByte+widthBytes>80 || y<0 || height<=0 || y+height>400 ||
                (long)offset+(long)(height-1)*rowStep+3>planeBytes.Length)
                throw new ArgumentException("Shift insertion bounds.");
            for(int row=0;row<height;row++)
            {
                int dest=(y+40+row)*640+xByte*8;
                for(int x=0;x<(widthBytes-1)*8;x++)
                    raw[dest+x]=(byte)((raw[dest+x]&8)|(raw[dest+x+8]&7));
                int src=offset+row*rowStep;
                for(int bit=0;bit<8;bit++)
                {
                    int pixel=0;
                    for(int p=0;p<3;p++)if((planeBytes[src+p]&(128>>bit))!=0)pixel|=1<<p;
                    int last=dest+(widthBytes-1)*8+bit;
                    raw[last]=(byte)((raw[last]&8)|pixel);
                }
            }
        }
        // 2c5e->a37 selects planes0/1/2 and writes zero, never touches plane3.
        // Only successful in-bounds path; original32e clipping is not inferred.
        public static void EraseLowPlanes(byte[] raw,int xByte,int y,int widthBytes,int height)
        {
            if(raw==null || raw.Length!=307200 || xByte<0 || widthBytes<=0 || xByte+widthBytes>80 ||
                y<0 || height<=0 || y+height>400)throw new ArgumentException("Erase bounds.");
            for(int row=0;row<height;row++)
                for(int col=0;col<widthBytes*8;col++)
                    raw[(y+40+row)*640+xByte*8+col]&=8;
        }
        // 5ce mode3 dispatch54d: GC[3]=0x10 logical OR, read destination
        // latches then write each source plane. Successful bounded mode0 VGA path.
        public static void OrSprite(byte[] raw,byte[] source,int xByte,int y,int width,int height)
        {
            if(raw==null || raw.Length!=307200 || source==null || width<=0 || (width&7)!=0 ||
                height<=0 || source.Length!=width*height || xByte<0 || xByte*8+width>640 || y<0 || y+height>400)
                throw new ArgumentException("OR sprite bounds.");
            foreach(byte pixel in source)if(pixel>15)throw new ArgumentException("OR sprite index.");
            for(int row=0;row<height;row++)
                for(int x=0;x<width;x++)raw[(y+40+row)*640+xByte*8+x]|=source[row*width+x];
        }
        private static byte Rotate(byte value,int amount)
        {
            amount&=7;
            return (byte)((value>>amount)|(value<<(8-amount)));
        }
    }
}
