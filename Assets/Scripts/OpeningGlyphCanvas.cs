using System;

namespace Sea2.Prototype
{
    // OPEN 5df1..5f46 successful buffer write. 1.PAT16x14 is padded to16x16,
    // expanded twice horizontally5e18..5e51 and vertically5e5c..5e9a.
    public static class OpeningGlyphCanvas
    {
        // 5cf3 era-page8/9 body: inverse bits in lowplanes, plane3=FF.
        // 5d6f other body: ordinary bits in lowplanes, plane3=00.
        public static void DrawBody(byte[] canvas,int columns,int rows,int xByte,int y,byte[] glyph,bool era)
        {
            if(canvas==null || columns<2 || columns>80 || rows<16 || rows>480 || canvas.Length!=columns*rows*4 ||
                xByte<0 || xByte+2>columns || y<0 || y+16>rows || glyph==null || glyph.Length!=28)
                throw new ArgumentException("Opening body glyph bounds.");
            for(int row=0;row<16;row++)
                for(int col=0;col<2;col++)
                {
                    byte value=row<14?glyph[row*2+col]:(byte)0;
                    if(era)value=(byte)~value;
                    int dest=((y+row)*columns+xByte+col)*4;
                    canvas[dest]=value;canvas[dest+1]=value;canvas[dest+2]=value;
                    canvas[dest+3]=era?(byte)255:(byte)0;
                }
        }
        public static void Draw(byte[] canvas,int columns,int rows,int xByte,int y,byte[] glyph)
        {
            if(canvas==null || columns<4 || columns>80 || rows<32 || rows>480 || canvas.Length!=columns*rows*4 ||
                xByte<0 || xByte+4>columns || y<0 || y+32>rows || glyph==null || glyph.Length!=28)
                throw new ArgumentException("Opening glyph bounds.");
            for(int row=0;row<32;row++)
                for(int column=0;column<4;column++)
                {
                    byte value=0;
                    for(int bit=0;bit<8;bit++)
                    {
                        int sx=(column*8+bit)/2,sy=row/2;
                        if(sy<14 && (glyph[sy*2+sx/8]&(128>>(sx&7)))!=0)value|=(byte)(128>>bit);
                    }
                    int dest=((y+row)*columns+xByte+column)*4;
                    // 5efe..5f20 opaque write: lowplanes identical, plane3 cleared.
                    canvas[dest]=value;canvas[dest+1]=value;canvas[dest+2]=value;canvas[dest+3]=0;
                }
        }
    }
}
