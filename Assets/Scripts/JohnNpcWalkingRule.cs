using System;
namespace Sea2.Prototype
{
    // 6314 front-four candidate rule only. Caller supplies already ordered original
    // random draws and the source6116/6172 predicates; this is not the6269 scheduler.
    public static class JohnNpcWalkingRule
    {
        public static bool TryCandidate(int index,ref int x,ref int y,ref int direction,
            Func<int,int> next,Func<int,int,int,bool> canOccupy,Func<int,int,bool> terrain=null)
        {
            if(index<0 || index>3 || direction<0 || direction>3)throw new ArgumentOutOfRangeException("index/direction");
            if(next==null || canOccupy==null)throw new ArgumentNullException("source delegates");
            int candidate=direction;
            if(Draw(next,10)==0)candidate=Draw(next,4);
            bool attempt=Draw(next,3)==0;
            int nx=x,ny=y;
            if(attempt)switch(candidate){case 0:ny--;break;case 1:nx++;break;case 2:ny++;break;case 3:nx--;break;}
            // 6372 jumps to63B1, not the loop tail: even unchanged coordinates
            // are tested and the candidate facing is committed (or failure turns).
            // Unsigned16 bounds reject -1 asFFFF, exactly like63C1/63C7 JAE.
            bool valid=canOccupy(index,nx,ny) && (uint)nx<94 && (uint)ny<94 && (terrain==null || terrain(nx,ny));
            if(valid){bool moved=nx!=x || ny!=y;x=nx;y=ny;direction=candidate;return moved;}
            direction=(candidate+Draw(next,3)-1)&3;return false;
        }
        private static int Draw(Func<int,int> next,int bound)
        {
            int n=next(bound);if(n<0 || n>=bound)throw new InvalidOperationException("Source RNG result out of range");return n;
        }
    }
}
