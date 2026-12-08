using System;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Source 64FB/7358/7779 geometry. Indexed VRAM snapshot, not a city redraw.
    public sealed class JohnCityDialogue
    {
        private readonly byte[] ui;
        private readonly JohnCityMessages messages;
        private byte[] saved;
        public bool IsOpen { get { return saved!=null; } }
        public JohnCityDialogue(byte[] resource,JohnCityMessages text)
        {
            if(resource==null || resource.Length!=0x3ea0)throw new ArgumentException("Dialogue UI length.");
            if(text==null)throw new ArgumentNullException("text");
            ui=(byte[])resource.Clone();messages=text;
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(ui)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new ArgumentException("Dialogue UI identity.");
        }
        private static void Tile(byte[] canvas,byte[] source,int at,int x,int y,int width,int height,int rows)
        {
            for(int row=0;row<height;row++)for(int col=0;col<width;col++)for(int bit=0;bit<8;bit++)
            {
                int value=0;
                for(int p=0;p<4;p++)value|=((source[at+(row%rows)*4+p]>>(7-bit))&1)<<p;
                canvas[(y+row)*640+x+8*col+bit]=(byte)value;
            }
        }
        public void Open(byte[] canvas,int id)
        {
            Open(canvas,delegate(byte[] target){messages.Draw(target,id,144,216,16,24,0);});
        }
        public void Open(byte[] canvas,Action<byte[]> drawText)
        {
            if(drawText==null)throw new ArgumentNullException("drawText");
            if(IsOpen)throw new InvalidOperationException("One shared NPC frame per conversation.");
            if(canvas==null || canvas.Length!=307200)throw new ArgumentException("Canvas size.");
            saved=new byte[296*132];
            for(int y=0;y<132;y++)Array.Copy(canvas,(200+y)*640+128,saved,y*296,296);
            Tile(canvas,ui,0x2c20,128,200,1,8,8);
            Tile(canvas,ui,0x2ca0,136,200,34,8,8);
            Tile(canvas,ui,0x2c40,408,200,1,8,8);
            Tile(canvas,ui,0x2cc0,128,208,1,112,8);
            for(int y=208;y<320;y++)for(int x=136;x<408;x++)canvas[y*640+x]=7;
            Tile(canvas,ui,0x2ce0,408,208,1,112,8);
            Tile(canvas,ui,0x2c60,128,320,1,8,8);
            Tile(canvas,ui,0x2d00,136,320,34,8,8);
            Tile(canvas,ui,0x2c80,408,320,1,8,8);
            Tile(canvas,new byte[]{175,175,175,175,95,95,95,95},0,416,204,1,128,2);
            Tile(canvas,new byte[]{250,250,250,250,245,245,245,245},0,128,328,1,4,2);
            Tile(canvas,new byte[]{170,170,170,170,85,85,85,85},0,136,328,35,4,2);
            // NPC uses C0/B7: opaque foreground0/background7; source letters16x14,
            // xByte18..48 (16 fullwidth glyphs), line step24, post-draw wrap.
            drawText(canvas);
        }
        public bool Close(byte[] canvas,int ascii)
        {
            // MAIN3FC5 maps Space to Enter before 4054 -> 59D7 tests 13/27/48.
            if(ascii==32)ascii=13;
            if(!IsOpen || (ascii!=13 && ascii!=27 && ascii!=48))return false;
            for(int y=0;y<132;y++)Array.Copy(saved,y*296,canvas,(200+y)*640+128,296);
            saved=null;return true;
        }
    }
}
