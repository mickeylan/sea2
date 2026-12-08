using System;
using System.Globalization;
namespace Sea2.Prototype
{
    // Closed numeric calls of MAIN869F only. Labels/month names are not fabricated.
    // Coordinates are logical original pixels plus the glyph writer's single Y40.
    public static class JohnInformationNumbers
    {
        static int W(byte[] s,int p){return s[p]|s[p+1]<<8;}
        static string F(int v,int width){return v.ToString(CultureInfo.InvariantCulture).PadLeft(width);}
        public static string[] Text(byte[] s)
        {
            if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");
            int row=0x125a+14*s[0x12b5];
            string year="15"+F(s[0x532]+1,2),maximum=F(Math.Max(W(s,row),Math.Max(W(s,row+2),W(s,row+4))),5);
            if(s[0xcae]>=100)return new[]{year,maximum};
            int p=0x6a80+37*s[0xcae],sum=0;for(int i=0;i<10;i++)sum+=s[p+0xe+i];
            return new[]{year,maximum,F((short)W(s,p),5),F(W(s,p+2),5),F((short)W(s,p+4),5),F(W(s,p+6),5),F(sum/10+50,4)};
        }
        // MAIN86C7..86EE: DS8AF0 selects the twelve padded numeric month
        // strings at8AC0..8AEC; DS8BAF="%s.%2d". No localized month invention.
        public static string CalendarText(byte[] state)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("DS64K");
            if(state[0x533]>=12)throw new ArgumentException("Unclosed month table index");
            return F(state[0x533]+1,3)+"."+F(state[0x534]+1,2);
        }
        public static void DrawCalendar(byte[] canvas,byte[] state,Func<int,byte[]> glyph)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(glyph==null)throw new ArgumentNullException("glyph");
            string text=CalendarText(state);var resolved=new byte[text.Length][];
            for(int i=0;i<text.Length;i++){var g=glyph(text[i]);if(g==null||g.Length!=8)throw new ArgumentException("ASCII8x8 glyph");resolved[i]=g;}
            // AX3 byte columns, DX40 logical scanlines, writer Y40 exactly once.
            for(int i=0;i<text.Length;i++)for(int y=0;y<16;y++)for(int x=0;x<8;x++)
                canvas[(80+y)*640+24+8*i+x]=(byte)((resolved[i][y/2]&(128>>x))==0?7:0);
        }
        public static void Draw(byte[] canvas,byte[] state,Func<int,byte[]> glyph)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(glyph==null)throw new ArgumentNullException("glyph");
            string[] values=Text(state);var resolved=new byte[values.Length][][];
            for(int j=0;j<values.Length;j++)
            {
                resolved[j]=new byte[values[j].Length][];
                for(int i=0;i<values[j].Length;i++){var g=glyph(values[j][i]);if(g==null||g.Length!=8)throw new ArgumentException("ASCII8x8 glyph");resolved[j][i]=g;}
            }
            for(int j=0;j<values.Length;j++)
            {
                int left=j==0?48:j==1?48:560,top=j==0?56:j==1?288:136+32*(j-2);
                for(int i=0;i<values[j].Length;i++)for(int y=0;y<16;y++)for(int x=0;x<8;x++)
                    canvas[(top+y)*640+left+8*i+x]=(byte)((resolved[j][i][y/2]&(128>>x))==0?7:0);
            }
        }
    }
}
