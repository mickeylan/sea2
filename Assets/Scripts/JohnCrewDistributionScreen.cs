using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Source9010 actor69/face31 domain, MSG359/35A only. No substitute portrait.
    public sealed class JohnCrewDistributionScreen
    {
        readonly byte[] ui,face;readonly JohnCrewResources text;readonly Func<int,byte[]> namePat;readonly Func<byte,byte[]> ascii;
        byte[] saved;
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnCrewDistributionScreen(byte[] primitives,byte[] slot7,JohnCrewResources source,Func<int,byte[]> names,Func<byte,byte[]> font)
        {
            if(source==null||font==null)throw new ArgumentNullException();
            Hash(primitives,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");
            Hash(slot7,"f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9");
            ui=(byte[])primitives.Clone();face=new byte[5120];Array.Copy(slot7,56+136*112+2*5120,face,0,5120);text=source;namePat=names;ascii=font;
        }
        static void Hash(byte[] b,string expected){using(var h=SHA256.Create())if(b==null||BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Crew panel resource identity");}
        void Tile(byte[] c,int at,int x,int y,int w,int h){for(int yy=0;yy<h;yy++)for(int xx=0;xx<8*w;xx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;c[(y+yy)*640+x+xx]=(byte)color;}}
        byte[] Format(int id,byte[] name,int number)
        {
            byte[] raw=text.Message(id);var b=new List<byte>();int strings=0,numbers=0;
            for(int i=0;i<raw.Length;i++){
                byte a=raw[i];if(a>=0x81&&a<=0xd8){if(i+1==raw.Length)throw new InvalidDataException("Crew message trail");b.Add(a);b.Add(raw[++i]);}
                else if(a==37){if(++i==raw.Length)throw new InvalidDataException("Crew message conversion");if(raw[i]==115&&name!=null){b.AddRange(name);strings++;}else if(raw[i]==100){b.AddRange(Encoding.ASCII.GetBytes(number.ToString(System.Globalization.CultureInfo.InvariantCulture)));numbers++;}else throw new NotSupportedException("Unclosed crew message conversion");}
                else b.Add(a);
            }
            if(numbers!=1||strings!=(id==0x359?1:0))throw new InvalidDataException("Crew message argument count");return b.ToArray();
        }
        JohnPostedQuoteCursor Print(byte[] c,int id,byte[] name,int number,int step)
        {
            var cursor=new JohnPostedQuoteCursor(Format(id,name,number),step,31,56,31,208);
            foreach(var cell in cursor.Cells){
                if(cell.XByte<31||cell.XByte+cell.WidthBytes>58||cell.Y<208||cell.Y+16>328)throw new NotSupportedException("Crew panel text bounds");
                if(cell.WidthBytes==2){byte[] g;try{g=text.Glyph(cell.Code);}catch(NotSupportedException){if(namePat==null)throw;g=namePat(cell.Code);}if(g==null||g.Length!=28)throw new NotSupportedException("Crew panel name PAT");for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)==0?7:0);}
                else {byte[] g=ascii((byte)cell.Code);if(g==null||g.Length!=8)throw new NotSupportedException("Crew panel ASCII");for(int y=0;y<16;y++)for(int x=0;x<8;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((g[y/2]>>(7-x))&1)==0?7:0);}
            }return cursor;
        }
        public void Open(byte[] canvas,byte[] ds,byte[] descriptorName,int current,int step)
        {
            if(canvas==null||canvas.Length!=307200||ds==null||ds.Length!=65536)throw new ArgumentException("Crew panel canvas/DS");if(saved!=null)throw new InvalidOperationException("Crew panel snapshot owned");
            int selected=255;bool found=false;foreach(int job in new[]{3,4,5,2,6}){for(int i=0;i<30;i++){int actor=ds[0x2e1b+i];if(actor==255)continue;if(actor>=120)throw new NotSupportedException("Crew actor domain");selected=actor;if(ds[0x12b6+50*actor+46]==job){found=true;break;}}if(found)break;}
            int p=0x12b6+50*69;if(selected!=69||(ds[p+26]|ds[p+27]<<8)!=31)throw new NotSupportedException("Only source selected actor69/face31 recovered");
            byte[] c=(byte[])canvas.Clone();Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);for(int y=0;y<80;y++)Array.Copy(face,64*y,c,(248+y)*640+176,64);
            var cursor=Print(c,0x359,descriptorName,current,step);saved=(byte[])canvas.Clone();Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public void Reduction(byte[] c,int difference,int step)
        {
            if(saved==null)throw new InvalidOperationException("Crew panel not owned");byte[] next=(byte[])c.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)next[y*640+x]=7;var cursor=Print(next,0x35a,null,difference,step);Cursor=cursor;Array.Copy(next,c,c.Length);
        }
        public byte[] RestoredTarget(byte[] c){if(saved==null)throw new InvalidOperationException("Crew panel not owned");byte[] target=(byte[])c.Clone();for(int y=0;y<144;y++)Array.Copy(saved,(232+y)*640+160,target,(232+y)*640+160,312);return target;}
        public void CompleteRestore(){if(saved==null)throw new InvalidOperationException("Crew panel not owned");saved=null;}
    }
}
