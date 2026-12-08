using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Exact871B empty stored-list view. Not the inventory/transfer owner.
    // 7849 AX3C/DXA0/width13h/height88h ->physical480,200,152,136.
    public sealed class JohnPortStorageScreen
    {
        readonly byte[] ui;
        readonly JohnNativePortResources source;
        byte[] saved;
        public JohnPortStorageScreen(byte[] primitives,JohnNativePortResources resources)
        {
            if(primitives==null||resources==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Original storage UI primitives");
            ui=(byte[])primitives.Clone();source=resources;
        }
        void Tile(byte[] c,int at,int x,int y,int width,int height)
        {
            for(int row=0;row<height;row++)for(int col=0;col<width;col++)
            {int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(row%8)+p]>>(7-col%8))&1)<<p;c[(y+row)*640+x+col]=(byte)color;}
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        public void OpenEmpty(byte[] canvas)
        {
            Canvas(canvas);if(saved!=null)throw new InvalidOperationException("Storage view already owned");
            byte[] label=source.Label(0xb06f);var font=new byte[label.Length/2][];
            if(label.Length!=14)throw new InvalidDataException("Original sevenPAT storage header");
            for(int i=0;i<font.Length;i++)font[i]=source.Glyph(label[2*i]*256+label[2*i+1]);
            byte[] c=(byte[])canvas.Clone();
            Tile(c,0x2c20,480,200,8,8);Tile(c,0x2ca0,488,200,136,8);Tile(c,0x2c40,624,200,8,8);
            Tile(c,0x2cc0,480,208,8,120);Tile(c,0x2ce0,624,208,8,120);
            for(int y=208;y<328;y++)for(int x=488;x<624;x++)c[y*640+x]=7;
            Tile(c,0x2c60,480,328,8,8);Tile(c,0x2d00,488,328,136,8);Tile(c,0x2c80,624,328,8,8);
            for(int y=204;y<340;y++)for(int x=632;x<640;x++)c[y*640+x]=(byte)((((y%2==0?0xaf:0x5f)>>(7-x%8))&1)*15);
            for(int y=336;y<340;y++)for(int x=480;x<632;x++)c[y*640+x]=(byte)((((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))>>(7-x%8))&1)*15);
            for(int i=0;i<font.Length;i++)for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(216+y)*640+496+16*i+x]=(byte)(((font[i][2*y+x/8]>>(7-x%8))&1)!=0?0:7);
            // 8245 clears byteX3E/Y200,width10h,height50h, color7.
            for(int y=240;y<320;y++)for(int x=496;x<624;x++)c[y*640+x]=7;
            saved=(byte[])canvas.Clone();Array.Copy(c,canvas,c.Length);
        }
        // FEA:B5F6 paints ONLY this lower-left source pattern rectangle.
        public void RefreshFacilityBackground(byte[] canvas)
        {
            Canvas(canvas);
            for(int row=0;row<4;row++)for(int col=0;col<3;col++)
            {
                Pattern(canvas,0x3ca0,96+128*col,176+64*row,8,64);
                Pattern(canvas,0x3ca0,160+128*col,208+64*row,8,32);
                Pattern(canvas,0x3da0,160+128*col,176+64*row,8,32);
            }
        }
        void Pattern(byte[] c,int at,int x,int y,int width,int height)
        {
            for(int dy=0;dy<height;dy++)for(int dx=0;dx<8*width;dx++)c[(y+dy)*640+x+dx]=(byte)((ui[at+dy*width+dx/8]>>(7-dx%8))&1);
        }
        JohnDriverIrqClock restoreClock;
        int restorePair;
        bool restoreWaiting,restoring;
        public bool Restoring {get{return restoring;}}
        public int RestoreWaits {get;private set;}
        // Indexed-canvas projection of original796D strips. The caller owns
        // original snapshot-stack metadata/DS536; no planar heap claim here.
        public void BeginRestore(byte[] canvas,bool liveAnimationBit,JohnDriverIrqClock clock)
        {
            Canvas(canvas);if(saved==null||restoring)throw new InvalidOperationException("Storage restore owner");
            if(clock==null||clock.Busy)throw new InvalidOperationException("Global F1 unavailable");
            restoreClock=clock;restorePair=0;RestoreWaits=0;restoreWaiting=false;
            if(!liveAnimationBit){RestoreEndpoint(canvas);return;}
            restoring=true;
        }
        public bool PollRestore(byte[] canvas,long elapsedMicroseconds)
        {
            Canvas(canvas);if(!restoring)return false;
            if(restoreWaiting)
            {
                if(!restoreClock.CompleteWait(this,elapsedMicroseconds))return false;
                restoreWaiting=false;RestoreWaits++;
                if(restorePair==9){restoring=false;saved=null;return false;}
            }
            // Height140: i=0..floor(140/16)=8, INCLUDING final overlap.
            int top=200+8*restorePair,bottom=200+140-8-8*restorePair;
            for(int y=0;y<8;y++)Array.Copy(saved,(top+y)*640+480,canvas,(top+y)*640+480,160);
            for(int y=0;y<8;y++)Array.Copy(saved,(bottom+y)*640+480,canvas,(bottom+y)*640+480,160);
            restorePair++;restoreClock.BeginWait(this,1,elapsedMicroseconds);restoreWaiting=true;return true;
        }
        // Only endpoint restore here. Original796D animation belongs to its
        // timed snapshot owner; do not present this helper as timed parity.
        public void RestoreEndpoint(byte[] canvas)
        {
            Canvas(canvas);if(saved==null)throw new InvalidOperationException("No storage snapshot");
            for(int y=200;y<340;y++)Array.Copy(saved,y*640+480,canvas,y*640+480,160);saved=null;
        }
    }
}
