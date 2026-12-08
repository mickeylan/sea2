using System;
namespace Sea2.Prototype
{
    // Indexed projection of796D's source strip order; snapshot heap/536 remains
    // the caller's adapter. Shared5998/F1 wait after EVERY pair, including last.
    public sealed class JohnWindowRestore
    {
        readonly byte[] target;
        readonly int left,top,width,height;
        readonly bool animate;
        readonly JohnDriverIrqClock clock;
        int pair;bool waiting;
        public bool Finished {get;private set;}
        public int Waits {get;private set;}
        public JohnWindowRestore(byte[] restored,int x,int y,int w,int h,bool animationBit,JohnDriverIrqClock sharedClock)
        {
            if(restored==null||restored.Length!=307200||x<0||y<0||w<1||h<1||x+w>640||y+h>480)throw new ArgumentException("Original indexed snapshot bounds");
            if(sharedClock==null||sharedClock.Busy)throw new InvalidOperationException("Global F1 owner unavailable");
            target=(byte[])restored.Clone();left=x;top=y;width=w;height=h;animate=animationBit&&h>16;clock=sharedClock;
        }
        void Rows(byte[] c,int y,int n){for(int i=0;i<n;i++)Array.Copy(target,(y+i)*640+left,c,(y+i)*640+left,width);}
        public bool Poll(byte[] c,long now)
        {
            if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");if(Finished)return false;
            if(!animate){Rows(c,top,height);Finished=true;return true;}
            if(waiting){if(!clock.CompleteWait(this,now))return false;waiting=false;Waits++;if(pair>height/16){Finished=true;return false;}}
            Rows(c,top+8*pair,8);Rows(c,top+height-8-8*pair,8);pair++;clock.BeginWait(this,1,now);waiting=true;return true;
        }
    }
}
