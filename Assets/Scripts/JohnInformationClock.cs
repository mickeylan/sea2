using System;
using System.Globalization;
namespace Sea2.Prototype
{
    // MAIN 869F/86xx: byte DS0535, text cursor (1,144); glyph writer adds40 once.
    // Reads the adapter's retained source time. No date, stats or runtime DS invented.
    public static class JohnInformationClock
    {
        public static string Text(byte time)
        {
            int hour=((time/3+11)%12)+1;
            return hour.ToString(CultureInfo.InvariantCulture).PadLeft(2)+":"+
                ((time%3)*20).ToString("D2",CultureInfo.InvariantCulture)+" "+(time<36?"A":"P")+".M";
        }
        public static void Draw(byte[] canvas,byte time,Func<int,byte[]> glyph)
        {
            if(canvas==null || canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(glyph==null)throw new ArgumentNullException("glyph");
            string text=Text(time);var rows=new byte[text.Length][];
            for(int i=0;i<text.Length;i++)
            {
                rows[i]=glyph(text[i]);
                if(rows[i]==null || rows[i].Length!=8)throw new ArgumentException("ASCII8x8 source glyph");
            }
            // Resolve all glyphs before touching VRAM; unsupported input cannot half-paint.
            for(int i=0;i<text.Length;i++)for(int y=0;y<16;y++)for(int x=0;x<8;x++)
                canvas[(184+y)*640+8+8*i+x]=(byte)((rows[i][y/2]&(128>>x))==0?7:0);
        }
    }
}
