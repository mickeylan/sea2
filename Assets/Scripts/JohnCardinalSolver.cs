using System;
namespace Sea2.Prototype
{
    // Source66BE cardinal solver; returns source admission, NOT displacement.
    // Rendering/6269 and outer facility dispatch belong to the caller.
    public static class JohnCardinalSolver
    {
        public static bool Solve(ref int x,ref int y,ref int ox,ref int oy,int dx,int dy,
            ref int counter,Func<int,int,int> contact,Func<int,int,bool> terrain,out int talk,bool contactTalk=true)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=1)throw new ArgumentException("Cardinal input");
            talk=0;int lx=x-ox,ly=y-oy;
            if(lx+dx<0 || lx+dx>=23 || ly+dy<0 || ly+dy>=23)return true;
            int c=contact(x+dx,y+dy);
            if(contactTalk && c!=0 && counter>=10){talk=c;counter=0;return false;}
            if(counter<10)counter++;
            int mx=dx,my=dy;
            if(!(terrain(x+dx,y+dy) && contact(x+dx,y+dy)==0))
            {
                int wx=dy,wy=dx;
                int plus=Scan(x,y,wx,wy,dx,dy,contact,terrain);
                int minus=Scan(x,y,-wx,-wy,dx,dy,contact,terrain);
                if(plus==20 && minus==20){mx=0;my=0;}
                else {int sign=plus<minus?1:-1;mx=sign*wx;my=sign*wy;dx=mx;dy=my;}
            }
            x+=mx;y+=my;
            // Both scans failing retains the requested delta for scrolling.
            if((dx==-1 && x-ox<4 && ox!=0)||(dx==1 && x-ox>18 && ox!=72))ox+=dx;
            if((dy==-1 && y-oy<4 && oy!=0)||(dy==1 && y-oy>18 && oy!=72))oy+=dy;
            return true;
        }
        private static int Scan(int x,int y,int wx,int wy,int dx,int dy,Func<int,int,int> contact,Func<int,int,bool> terrain)
        {
            for(int d=1;d<20;d++)
            {
                int bx=x+wx*d,by=y+wy*d;
                if(!Inside(bx,by) || !terrain(bx,by) || contact(bx,by)!=0)break;
                int fx=bx+dx,fy=by+dy;
                if(!Inside(fx,fy))break;
                if(terrain(fx,fy) && contact(fx,fy)==0)return d;
            }
            return 20;
        }
        private static bool Inside(int x,int y){return x>=0 && x<95 && y>=0 && y<95;}
    }
}
