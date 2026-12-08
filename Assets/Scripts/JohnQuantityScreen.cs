using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    public sealed class JohnQuantityScreen
    {
        readonly byte[] picture;
        public JohnQuantityScreen(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="38f5e9a7c77ceae424130c60459e68e703ccb9bdd80384c695232cf18600853d")throw new InvalidDataException("GRAPH1 identity");
            picture=new byte[136*152];Array.Copy(bank,8,picture,0,picture.Length);
        }
        public static int Hit(int x,int y)
        {
            // Physical coordinates, default persisted origin504/logical248. Half-open hit rectangles.
            for(int i=0;i<19;i++){int left=512+24*(i%5),top=336+24*(i/5);if(x>=left&&x<left+24&&y>=top&&y<top+24)return "789*?456/>123-,0=+\r"[i];}
            return -1;
        }
        public void Draw(byte[] canvas,JohnQuantityInput input,Func<int,byte[]> verifiedRomGlyph)
        {
            if(input==null)throw new ArgumentNullException("input");
            DrawValue(canvas,input.Value,input.Maximum,verifiedRomGlyph);
        }
        public void DrawValue(byte[] canvas,int value,int maximum,Func<int,byte[]> verifiedRomGlyph)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Quantity canvas");
            if(maximum<0)throw new ArgumentOutOfRangeException("maximum");
            if(verifiedRomGlyph==null)throw new NotSupportedException("Original ROM ASCII glyph owner required");
            string text=value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(9);
            var glyphs=new byte[text.Length][];
            for(int i=0;i<text.Length;i++){byte[] g=verifiedRomGlyph(text[i]);if(g==null||g.Length!=8)throw new InvalidDataException("Original8x8 ROM glyph required");glyphs[i]=(byte[])g.Clone();}
            byte[] c=(byte[])canvas.Clone();for(int y=0;y<152;y++)Array.Copy(picture,y*136,c,(288+y)*640+504,136);
            // Source227C fill includes BOTH endpoints. 54D2 ratio beyond range selects right endpoint.
            int slider=525;if(value>=0&&maximum!=0){long end=525+(long)value*100/maximum;slider=end<525||end>625?625:(int)end;}
            for(int y=296;y<=304;y++)for(int x=525;x<=625;x++)c[y*640+x]=(byte)(x<=slider?2:0);
            for(int i=0;i<text.Length;i++)for(int y=0;y<16;y++)for(int x=0;x<8;x++)c[(312+y)*640+552+8*i+x]=(byte)(((glyphs[i][y/2]>>(7-x))&1)!=0?0:7);
            Array.Copy(c,canvas,c.Length);
        }
    }
}
