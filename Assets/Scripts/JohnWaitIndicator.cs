using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // FEA490B ->00005A1B(4)->59D7(24): alternate20B0 mode0402
    // and saved16x16 after each F1 count24 timeout. No invented blinkFPS.
    public sealed class JohnWaitIndicator
    {
        readonly byte[] ui,saved=new byte[256];
        readonly int x,y;
        readonly JohnDriverIrqClock clock;
        bool shown=true,waiting,finished;
        public int Toggles {get;private set;}
        public JohnWaitIndicator(byte[] primitives,byte[] canvas,int leftByte,int rightByte,int currentX,int currentY,JohnDriverIrqClock sharedClock)
        {
            if(canvas==null||canvas.Length!=307200||primitives==null||sharedClock==null)throw new ArgumentException("Original wait indicator inputs");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Wait source primitives");
            x=Math.Min(78,leftByte+(rightByte-leftByte)/2)*8;y=Math.Min(384,currentY+(currentX==leftByte?0:24))+40;
            if(x<0||y<0||x+16>640||y+16>480||sharedClock.Busy)throw new NotSupportedException("Wait rectangle/global F1 unavailable");
            ui=(byte[])primitives.Clone();clock=sharedClock;
            for(int row=0;row<16;row++)Array.Copy(canvas,(y+row)*640+x,saved,16*row,16);
            Paint(canvas);
        }
        void Paint(byte[] canvas)
        {
            for(int row=0;row<16;row++)for(int col=0;col<16;col++)canvas[(y+row)*640+x+col]=shown?(byte)(((ui[0x20b0+2*row+col/8]>>(7-col%8))&1)!=0?2:0):saved[16*row+col];
        }
        public bool Poll(byte[] canvas,long now)
        {
            if(finished)return false;
            if(!waiting){clock.BeginWait(this,24,now);waiting=true;return false;}
            if(!clock.CompleteWait(this,now))return false;
            waiting=false;shown=!shown;Toggles++;Paint(canvas);clock.BeginWait(this,24,now);waiting=true;return true;
        }
        public void Complete(byte[] canvas)
        {
            if(finished)throw new InvalidOperationException("Wait already acknowledged");
            if(waiting)clock.ReleaseOnInput(this);waiting=false;shown=false;Paint(canvas);finished=true;
        }
    }
}
