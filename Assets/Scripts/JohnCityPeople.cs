using System;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Recovered baseline population. Conditional special placement and random walking remain pending.
    public sealed class JohnCityPeople
    {
        private readonly byte[] sprites;
        private readonly int[] idleVariants=new int[4];
        private readonly int[] xs={39,52,79,34,43,56,255,38};
        private readonly int[] ys={60,35,64,47,60,35,255,47};
        private readonly int[] states={2,2,2,2,0,1,2,3};
        public JohnCityPeople(byte[] bytes)
        {
            if(bytes==null || bytes.Length!=15360)throw new ArgumentException("NPC resource length.");
            sprites=(byte[])bytes.Clone();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(sprites)).Replace("-","").ToLowerInvariant()!="d90a27857e3d7f4fbd20b609613b8d0f95e027252a84d26ebbabf907525f0783")throw new ArgumentException("NPC resource identity.");
        }
        public int Contact(int x,int y,int time)
        {
            if(time<12 || time>=60)return 0;
            for(int i=0;i<8;i++)if(x>=xs[i]-1 && x<=xs[i]+1 && y>=ys[i]-1 && y<=ys[i]+1)
                return i>3 && states[i]==2?7:i+1;
            return 0;
        }
        // The 3x3 contact footprint includes diagonal overlap. Only a centre on
        // the requested cardinal ray is an intentional face-in-place target.
        public bool FacingContact(int x,int y,int dx,int dy,int time)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=1)throw new ArgumentException("Cardinal facing");
            if(time<12 || time>=60)return false;
            for(int i=0;i<8;i++)
            {
                int rx=xs[i]-x,ry=ys[i]-y;
                if(Math.Abs(x+dx-xs[i])<=1 && Math.Abs(y+dy-ys[i])<=1 &&
                    (dx!=0?ry==0 && rx*dx>0:rx==0 && ry*dy>0))return true;
            }
            return false;
        }
        // 0000:6269 calls 615D first: inactive -> 8B3B -> epilogue,
        // with no daytime sprite draw or walking RNG. This bounded city uses
        // the same entrance records as its recovered startup population.
        public void Advance(int time,int viewX,int viewY,int playerX,int playerY,
            Func<int,int> next,Func<int,int,bool> terrain)
        {
            if(time>=12 && time<60){AdvanceActive(time,viewX,viewY,playerX,playerY,next,terrain);return;}
            // 8B43..8BC0: entrance indices 0,1,2,4; first four face down,
            // back four retain states 0..3. Index2 uses exact entrance and FF.
            int[] ex={41,54,79,36},ey={59,34,64,46};
            for(int i=0;i<4;i++){
                xs[i]=(ex[i]-2)&255;ys[i]=(ey[i]+1)&255;states[i]=2;
                xs[i+4]=(ex[i]+2)&255;ys[i+4]=ys[i];states[i+4]=i;
            }
            xs[2]=ex[2];ys[2]=ey[2];xs[6]=ys[6]=255;
            // 8BD4/615D nonzero skips conditional daytime special placement.
            // idleVariants are renderer temporaries, not source population bytes.
        }
        // Active daytime6269 core. Explicit ordered RNG required; no default seed.
        // Caller must supply source6116 terrain and invoke only the ordinary solve tail.
        public void AdvanceActive(int time,int viewX,int viewY,int playerX,int playerY,
            Func<int,int> next,Func<int,int,bool> terrain)
        {
            if(time<12 || time>=60)throw new InvalidOperationException("Inactive time needs source8B3B population reset");
            if(next==null || terrain==null)throw new ArgumentNullException("source delegates");
            for(int i=4;i<8;i++)if(xs[i]>=viewX && xs[i]<viewX+23 && ys[i]>=viewY && ys[i]<viewY+23)
            {
                int n=next(2);if(n<0 || n>1)throw new InvalidOperationException("Source rand2 range");idleVariants[i-4]=n;
            }
            for(int i=0;i<4;i++)
            {
                int x=xs[i],y=ys[i],d=states[i];
                JohnNpcWalkingRule.TryCandidate(i,ref x,ref y,ref d,next,
                    delegate(int self,int cx,int cy)
                    {
                        for(int j=0;j<8;j++)if(j!=self && Math.Abs(cx-xs[j])<=1 && Math.Abs(cy-ys[j])<=1)return false;
                        return Math.Abs(cx-playerX)>1 || Math.Abs(cy-playerY)>1;
                    },terrain);
                xs[i]=x;ys[i]=y;states[i]=d;
            }
        }
        public int X(int i){return xs[i];}
        public int Y(int i){return ys[i];}
        public int State(int i){return states[i];}
        public int Source(int i)
        {
            // Before first update idleVariant is the original bounded baseline sample.
            return i<4?(4+4*(i&1)+states[i])*0x500+((xs[i]+ys[i])%2==0?0x280:0):((states[i]+12)*2+idleVariants[i-4])*0x280;
        }
        public void Paint(byte[] canvas,int viewX,int viewY)
        {
            for(int pass=0;pass<2;pass++)for(int j=0;j<4;j++)
            {
                int n=pass==0?j+4:j;
                if(xs[n]<viewX || xs[n]>=viewX+23 || ys[n]<viewY || ys[n]>=viewY+23)continue;
                int source=Source(n)-0x1400;
                for(int block=0;block<4;block++)
                {
                    int at=source+160*block;
                    if(at<0 || at+160>sprites.Length)throw new InvalidOperationException("NPC source bounds.");
                    int sx=96+16*(xs[n]-viewX+block%2),sy=48+16*(ys[n]-viewY+block/2);
                    for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                    {
                        int bit=7-x%8,pos=y*2+x/8;
                        int mask=(sprites[at+128+pos]>>bit)&1,color=0;
                        int old=canvas[(sy+y)*640+sx+x];
                        for(int p=0;p<4;p++)color|=((((old>>p)&1)&mask)|((sprites[at+p*32+pos]>>bit)&1))<<p;
                        canvas[(sy+y)*640+sx+x]=(byte)color;
                    }
                }
            }
        }
    }
}
