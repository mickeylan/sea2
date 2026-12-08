using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // 7E15 lower generated portrait; caller owns RNG, formatting,490B and796D.
    public sealed class JohnDrinkDialogue
    {
        readonly byte[] ui;readonly JohnGeneratedPortraits faces;readonly JohnDrinkResources text;readonly Func<byte,byte[]> ascii;readonly Func<int,byte[]> additionalPat;
        byte[] saved;
        public bool IsOpen {get{return saved!=null;}}
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnDrinkDialogue(byte[] primitives,JohnGeneratedPortraits portraits,JohnDrinkResources resources,Func<byte,byte[]> font,Func<int,byte[]> extraPat=null)
        {
            if(primitives==null||portraits==null||resources==null||font==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Drink frame source identity");
            ui=(byte[])primitives.Clone();faces=portraits;text=resources;ascii=font;additionalPat=extraPat;
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int width,int height)
        {
            for(int yy=0;yy<height;yy++)for(int xx=0;xx<width*8;xx++){
                int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;
                c[(y+yy)*640+x+xx]=(byte)color;
            }
        }
        byte[] Glyph(int code){try{return text.Glyph(code);}catch(NotSupportedException){if(additionalPat==null)throw;return additionalPat(code);}}
        JohnPostedQuoteCursor Print(byte[] canvas,byte[] raw,int step)
        {
            if(raw==null)throw new ArgumentNullException("raw");
            var cursor=new JohnPostedQuoteCursor(raw,step,31,56,31,208);
            foreach(var cell in cursor.Cells)
            {
                int height=cell.WidthBytes==2?14:16;
                if(cell.XByte<31||cell.XByte+cell.WidthBytes>58||cell.Y<208||cell.Y+height>320)throw new NotSupportedException("Drink lower text bounds");
                byte[] glyph=cell.WidthBytes==2?Glyph(cell.Code):ascii((byte)cell.Code);
                if(glyph==null||glyph.Length!=(cell.WidthBytes==2?28:8))throw new NotSupportedException("Drink lower glyph unavailable");
                for(int y=0;y<height;y++)for(int x=0;x<8*cell.WidthBytes;x++)canvas[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((glyph[cell.WidthBytes==2?2*y+x/8:y/2]>>(7-x%8))&1)==0?7:0);
            }
            return cursor;
        }
        public void Open(byte[] canvas,ushort face,int style,byte[] formatted,int lineStep)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Drink panel snapshot owned");
            byte[] portrait=faces.Portrait(face,style),c=(byte[])canvas.Clone();
            Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);
            Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);
            for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;
            Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);
            for(int y=0;y<80;y++)Array.Copy(portrait,64*y,c,(248+y)*640+176,64);
            var cursor=Print(c,formatted,lineStep);
            byte[] before=new byte[312*144];for(int y=0;y<144;y++)Array.Copy(canvas,(232+y)*640+160,before,312*y,312);
            saved=before;Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public void Replace(byte[] canvas,byte[] formatted,int lineStep)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Drink panel not owned");
            byte[] c=(byte[])canvas.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)c[y*640+x]=7;
            var cursor=Print(c,formatted,lineStep);Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public byte[] RestoredTarget(byte[] canvas)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Drink panel not owned");
            byte[] c=(byte[])canvas.Clone();for(int y=0;y<144;y++)Array.Copy(saved,312*y,c,(232+y)*640+160,312);return c;
        }
        public void CompleteRestore(){if(!IsOpen)throw new InvalidOperationException("Drink panel not owned");saved=null;}
    }
}
