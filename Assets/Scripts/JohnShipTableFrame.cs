using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Source type4 TABLE frame only; title/name/ROM renderer separate. Fixed singlecandidate geometry.
    public sealed class JohnShipTableFrame
    {
        readonly byte[] ui;byte[] saved;
        public JohnShipTableFrame(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("TABLE UI identity");
            ui=(byte[])bank.Clone();
        }
        void Tile(byte[] c,int at,int xb,int ly,int width,int height)
        {
            for(int y=0;y<height;y++)for(int x=0;x<width*8;x++)
            {int col=0;for(int p=0;p<4;p++)col|=((ui[at+y*width*4+(x/8)*4+p]>>(7-x%8))&1)<<p;c[(ly+40+y)*640+8*xb+x]=(byte)col;}
        }
        public void Open(byte[] canvas)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");if(saved!=null)throw new InvalidOperationException("TABLE already open");
            saved=new byte[224*200];for(int y=0;y<200;y++)Array.Copy(canvas,(152+y)*640+416,saved,y*224,224);
            for(int y=152;y<352;y++)for(int x=416;x<640;x++)canvas[y*640+x]=7;
            Tile(canvas,0x39a0,52,112,1,8);for(int k=0;k<26;k++)Tile(canvas,0x39c0,53+k,112,1,8);Tile(canvas,0x39e0,79,112,1,8);
            for(int k=0;k<23;k++)Tile(canvas,0x3a00,52,120+8*k,1,8);Tile(canvas,0x3a20,79,120,1,8);
            Tile(canvas,0x3a40,52,128,1,8);for(int k=0;k<26;k++)Tile(canvas,0x3a60,53+k,128,1,8);Tile(canvas,0x3a80,79,128,1,8);
            Tile(canvas,0x3aa0,52,136,1,8);for(int k=0;k<24;k++)Tile(canvas,0x3ac0,53+k,136,1,8);Tile(canvas,0x3ae0,77,136,1,8);
            for(int k=0;k<20;k++)Tile(canvas,0x3b00,77,144+8*k,1,8);
            //15203/1526D CX=8 (NOT widthDX=1), then SUB CX:112+200-8=304.
            Tile(canvas,0x3b20,52,304,1,8);for(int k=0;k<24;k++)Tile(canvas,0x3a60,53+k,304,1,8);Tile(canvas,0x3b40,77,304,1,8);
            for(int k=0;k<18;k++)Tile(canvas,0x3b60,78,152+8*k,1,8);for(int k=0;k<18;k++)Tile(canvas,0x3b80,79,152+8*k,1,8);
            Tile(canvas,0x3ba0,78,136,2,16);Tile(canvas,0x3c20,78,296,2,16);
            // Source21E90 masks rightmost bit inclusively and loops endY-startY+1 rows.
            for(int y=193;y<=334;y++)for(int x=629;x<=634;x++)canvas[y*640+x]=7;
        }
        public void Restore(byte[] canvas)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");if(saved==null)throw new InvalidOperationException("TABLE not open");
            for(int y=0;y<200;y++)Array.Copy(saved,y*224,canvas,(152+y)*640+416,224);saved=null;
        }
    }
}
