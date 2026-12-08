using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // 7EAC followed by7FFC: no ACK, RNG, economic writes or implicit796D.
    public sealed class JohnServiceRecordScreen
    {
        readonly byte[] ui;readonly Func<int,byte[]> pat;readonly Func<byte,byte[]> ascii;
        byte[] saved;
        public bool IsOpen {get{return saved!=null;}}
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnServiceRecordScreen(byte[] primitives,Func<int,byte[]> glyph,Func<byte,byte[]> font)
        {
            if(primitives==null||glyph==null||font==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Service frame identity");
            ui=(byte[])primitives.Clone();pat=glyph;ascii=font;
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int width,int height){for(int yy=0;yy<height;yy++)for(int xx=0;xx<8*width;xx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;c[(y+yy)*640+x+xx]=(byte)color;}}
        JohnPostedQuoteCursor Print(byte[] c,byte[] raw,int logicalY,int bottom,int lineStep,int startX=31)
        {
            if(raw==null)throw new ArgumentNullException("raw");
            var cursor=new JohnPostedQuoteCursor(raw,lineStep,31,56,startX,logicalY);
            foreach(var cell in cursor.Cells)
            {
                int height=cell.WidthBytes==2?14:16;
                if(cell.XByte<31||cell.XByte+cell.WidthBytes>58||cell.Y<logicalY)throw new NotSupportedException("Service record text bounds");
                byte[] g=cell.WidthBytes==2?pat(cell.Code):ascii((byte)cell.Code);
                if(g==null||g.Length!=(cell.WidthBytes==2?28:8))throw new NotSupportedException("Service record glyph unavailable");
                // Initial0636/0653 writers call012E: reject the WHOLE rectangle,
                // but49BD still advances the cursor. 7FFC's clear height is not a clip.
                if(cell.Y>399||cell.Y+height>400)continue;
                for(int y=0;y<height;y++)for(int x=0;x<8*cell.WidthBytes;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((g[cell.WidthBytes==2?2*y+x/8:y/2]>>(7-x%8))&1)==0?7:0);
            }
            return cursor;
        }
        public void Open(byte[] canvas,byte[] portrait,byte[] header,int lineStep)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Service record snapshot owned");
            if(portrait==null||portrait.Length!=5120)throw new ArgumentException("Source portrait64x80");
            foreach(byte p in portrait)if(p>15)throw new ArgumentException("Portrait palette index");
            if(lineStep!=24)throw new NotSupportedException("Service inherited line pitch");
            byte[] c=(byte[])canvas.Clone();
            Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);
            Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);
            for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;
            Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);
            for(int y=0;y<80;y++)Array.Copy(portrait,64*y,c,(248+y)*640+176,64);
            var cursor=Print(c,header,208,232,lineStep);
            saved=new byte[312*144];for(int y=0;y<144;y++)Array.Copy(canvas,(232+y)*640+160,saved,312*y,312);
            Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public void Message(byte[] canvas,byte[] formatted)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Service record not owned");
            byte[] c=(byte[])canvas.Clone();var cursor=RenderMessage(c,formatted,false,Cursor);Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        JohnPostedQuoteCursor RenderMessage(byte[] c,byte[] formatted,bool append,JohnPostedQuoteCursor current)
        {
            if(append){if(current==null)throw new InvalidOperationException("Service append cursor");return Print(c,formatted,current.Y,320,24,current.XByte);}
            // 7FFC clears only x31..57,y232..319; retains record header and portrait.
            for(int y=272;y<360;y++)for(int x=248;x<464;x++)c[y*640+x]=7;
            return Print(c,formatted,232,320,24);
        }
        public void Append(byte[] canvas,byte[] formatted)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Service record not owned");
            byte[] c=(byte[])canvas.Clone();var cursor=RenderMessage(c,formatted,true,Cursor);Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public void PreflightMessages(byte[] canvas,byte[][] messages,bool[] append)
        {
            Canvas(canvas);if(!IsOpen||messages==null||append==null||messages.Length!=append.Length)throw new ArgumentException("Service sequence ownership");
            byte[] c=(byte[])canvas.Clone();var cursor=Cursor;for(int i=0;i<messages.Length;i++)cursor=RenderMessage(c,messages[i],append[i],cursor);
            // No live canvas, cursor, snapshot, clock or business publication.
        }
        public byte[] RestoredTarget(byte[] canvas)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Service record not owned");
            byte[] c=(byte[])canvas.Clone();for(int y=0;y<144;y++)Array.Copy(saved,312*y,c,(232+y)*640+160,312);return c;
        }
        public void CompleteRestore(){if(!IsOpen)throw new InvalidOperationException("Service record not owned");saved=null;}
    }
}
