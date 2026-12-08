using System;
using System.Globalization;
namespace Sea2.Prototype
{
    // MONEY SUBSET of869F (8787..87C3), not its whole info/date/status refresh.
    // Original DS8BC8 is "%5d\n%5u": signed DWORD division, then only
    // remainder AX (signed) and quotient AX (unsigned) reach the formatter.
    // Caller supplies8byte glyphs: originalROM or explicitly user-authorized
    // Windows compatibility raster. Never erase the gap between the two rows.
    public static class JohnMoneyDisplay
    {
        public static string[] Rows(uint money)
        {
            // 3722/37EE truncate signed division toward zero. 87A5/87B9
            // push AX only; renderer bounds must not invent an economic cap.
            int signedMoney=unchecked((int)money);
            short remainder=unchecked((short)(signedMoney%10000));
            ushort quotient=unchecked((ushort)(signedMoney/10000));
            return new[]{remainder.ToString(CultureInfo.InvariantCulture).PadLeft(5,' '),
                quotient.ToString(CultureInfo.InvariantCulture).PadLeft(5,' ')};
        }
        public static void Draw(byte[] canvas,uint money,Func<byte,byte[]> verifiedRomGlyph)
        {
            if(canvas==null || canvas.Length!=307200)throw new ArgumentException("Money canvas.");
            if(verifiedRomGlyph==null)throw new ArgumentNullException("verifiedRomGlyph");
            string[] rows=Rows(money);
            // Resolve and validate every glyph first: missing evidence must not partially paint.
            var glyphs=new byte[10][];
            for(int row=0;row<2;row++)for(int column=0;column<5;column++)
            {
                byte[] g=verifiedRomGlyph((byte)rows[row][column]);
                if(g==null || g.Length!=8)throw new ArgumentException("Expected eight original ROM bytes per ASCII glyph.");
                glyphs[row*5+column]=(byte[])g.Clone();
            }
            for(int row=0;row<2;row++)for(int column=0;column<5;column++)
                for(int y=0;y<16;y++)for(int x=0;x<8;x++)
                    canvas[(360+row*40+y)*640+40+column*8+x]=(byte)(((glyphs[row*5+column][y/2]>>(7-x))&1)!=0?0:7);
        }
    }
}
