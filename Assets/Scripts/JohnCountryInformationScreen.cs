using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace Sea2.Prototype
{
    // D18E display ONLY. No payment, diplomacy mutation, RNG, or modal owner.
    // Fixed caller positions are logical; MAIN0164 maps them to physical Y+40.
    public sealed class JohnCountryInformationScreen
    {
        readonly JohnCountryInformationResources source;
        public JohnCountryInformationScreen(JohnCountryInformationResources resources)
        {if(resources==null)throw new ArgumentNullException("resources");source=resources;}
        sealed class Run { public int X,Y;public byte[] Raw;public Run(int x,int y,byte[] raw){X=x;Y=y;Raw=raw;} }
        static byte[] Join(params byte[][] parts){var b=new List<byte>();foreach(var p in parts)b.AddRange(p);return b.ToArray();}
        static byte[] Number(int value,int width){return Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture).PadLeft(width));}
        byte[] CountryField(int index){byte[] name=source.Country(index);var b=new List<byte>(name);for(int i=name.Length;i<14;i++)b.Add(32);return b.ToArray();}
        List<Run> Layout(byte[] ds,int country)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(country<0||country>=6)throw new ArgumentOutOfRangeException("country");
            int at=0x117a+32*country,actor=ds[0x12b5],affinity=ds[0x125a+14*actor+6+country];
            int strength=ds[at]|ds[at+1]<<8;
            var list=new List<Run>();
            // B437 ESC C0/B7 is applied as initial state below. B43E has one %5d.
            byte[] format=source.Label(0xb43e);var header=new List<byte>();
            for(int i=0;i<format.Length;i++){if(format[i]==37){if(i+2>=format.Length||format[i+1]!=53||format[i+2]!=100)throw new NotSupportedException("D18E header format");header.AddRange(Number(unchecked((short)strength),5));i+=2;}else header.Add(format[i]);}
            list.Add(new Run(0x15*8,0x90,Join(header.ToArray(),affinity<100?source.Label(0xb455):new byte[0],Number(Math.Abs(100-affinity),4),new byte[]{27,67,48})));
            list.Add(new Run(0x15*8,0xa0,source.Label(0xb460)));
            list.Add(new Run(0x28*8,0xb0,source.Label(0xb469)));
            int row=0;for(int other=0;other<6;other++)
            {
                if(other==country)continue;
                int rel=ds[at+0xb+other],flags=ds[at+0x12+other],y=(12+row)*16;
                list.Add(new Run(0x15*8,y,Join(CountryField(other),rel<30?source.Label(0xb479):new byte[0],Number(Math.Abs(30-rel),4),new byte[]{27,67,48})));
                if((flags&0x20)!=0)list.Add(new Run(0x29*8,y,source.Label(0xb484)));
                if((flags&0x10)!=0)list.Add(new Run(0x2e*8,y,source.Label(0xb487)));
                row++;
            }
            return list;
        }
        public void Draw(byte[] canvas,byte[] ds,int country,Func<byte,byte[]> ascii)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(ascii==null)throw new ArgumentNullException("ascii");
            var runs=Layout(ds,country);var pat=new Dictionary<int,byte[]>();var rom=new Dictionary<byte,byte[]>();
            // Resolve every required glyph before touching VRAM. ASCII is the
            // user's Windows-default compatibility provider, not original ROM.
            foreach(var run in runs)for(int i=0;i<run.Raw.Length;i++)
            {
                byte a=run.Raw[i];if(a==27){if(i+2>=run.Raw.Length||(run.Raw[i+1]!=67&&run.Raw[i+1]!=66)||run.Raw[i+2]<48||run.Raw[i+2]>55)throw new NotSupportedException("D18E ESC");i+=2;continue;}
                if(a>=128){if(i+1>=run.Raw.Length)throw new NotSupportedException("D18E PAT pair");int code=a*256+run.Raw[++i];byte[] g=source.Glyph(code);if(g.Length!=28)throw new ArgumentException("PAT28");pat[code]=g;}
                else if(!rom.ContainsKey(a)){byte[] g=ascii(a);if(g==null||g.Length!=8)throw new NotSupportedException("Missing compatibility ASCII "+a);rom[a]=(byte[])g.Clone();}
            }
            byte[] c=(byte[])canvas.Clone();int fg=0,bg=7;
            foreach(var run in runs)
            {
                int x=run.X,y=run.Y+40;
                for(int i=0;i<run.Raw.Length;i++)
                {
                    byte a=run.Raw[i];if(a==27){int kind=run.Raw[++i],color=run.Raw[++i]-48;if(kind==67)fg=color;else bg=color;continue;}
                    int width=a>=128?16:8,height=a>=128?14:16;byte[] g=a>=128?pat[a*256+run.Raw[++i]]:rom[a];
                    if(x<0||x+width>640||y<40||y+height>440)throw new NotSupportedException("D18E canvas bounds");
                    for(int yy=0;yy<height;yy++)for(int xx=0;xx<width;xx++){int p=width==16?2*yy+xx/8:yy/2;c[(y+yy)*640+x+xx]=(byte)((g[p]&(128>>(xx%8)))!=0?fg:bg);}
                    x+=width;
                }
            }
            Array.Copy(c,canvas,c.Length);
        }
    }
}
