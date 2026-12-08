using System;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Bounded walking adapter. Does not claim original side-probing/NPC logic.
    public sealed class JohnCityWalking
    {
        public const string Sha="c13c165b0bfff341c9ac7a262cd1778e0a832a942c0ce07d2e80c744d174af35";
        private readonly byte[] data;
        private byte[] directional;
        public int Facing { get; private set; }
        public int WalkPhase { get; private set; }
        public void LoadDirectionalSprites(byte[] bytes)
        {
            if(bytes==null||bytes.Length!=5120)throw new ArgumentException("John directional bank size");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()!="af3c46fbafa6ddce1e09e5c31c268159c06bedcd446023fb5a84b73e6a9db3bf")throw new ArgumentException("John directional identity");
            directional=(byte[])bytes.Clone();
        }
        // Stationary player orientation for the explicit face-then-talk input.
        // Reuses the source directional frames, without advancing walk phase.
        public void TurnInPlace(int dx,int dy)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=1)throw new ArgumentException("Cardinal facing");
            Facing=dy<0?0:dy>0?2:dx<0?3:1;
        }
        void Face(int dx,int dy)
        {
            // 69D6..69F3 then60E0: up0,right1,down2,left3; XOR0280 each common tail.
            Facing=dy<0?0:dy>0?2:dx<0?3:1;WalkPhase^=1;
        }
        public int X { get; private set; }
        public int Y { get; private set; }
        public int ViewX { get; private set; }
        public int ViewY { get; private set; }
        public int Facility { get; private set; }
        public Action<byte[],int,int> PaintPeople { get; set; }
        public JohnCityWalking(byte[] bytes)
        {
            if(bytes==null || bytes.Length!=40612)throw new ArgumentException("Walking bank size.");
            data=(byte[])bytes.Clone();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant()!=Sha)throw new ArgumentException("Walking bank identity.");
            X=54;Y=68;ViewX=42;ViewY=54;Facility=-1;Facing=2;
        }
        // 6116 common foot-pair predicate, without mutating the player/camera.
        // NPC caller separately enforces unsigned coordinates<94 after collision.
        public bool TerrainAllows(int x,int y)
        {
            if(x<0 || x>=95 || y<0 || y>=94)return false;
            byte a=Tile(x,y+1),b=Tile(x+1,y+1);
            int p=8+9216+24;int l=data[p+1],m=data[p+2],h=data[p+3];
            return a<m && !(b>=l && b<m) && b<h;
        }
        // 6076 permits scan base y94 (foot row95), unlike NPC's <94 guard.
        private bool PlayerTerrain(int x,int y)
        {
            if(x<0 || x>=95 || y<0 || y>=95)return false;
            byte a=Tile(x,y+1),b=Tile(x+1,y+1);
            int p=8+9216+24,l=data[p+1],m=data[p+2],h=data[p+3];
            return a<m && !(b>=l && b<m) && b<h;
        }
        public bool SolveCardinal(int dx,int dy,ref int counter,Func<int,int,int> contact,out int talk,bool contactTalk=true)
        {
            int x=X,y=Y,ox=ViewX,oy=ViewY;
            bool admitted=JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,dx,dy,ref counter,contact,PlayerTerrain,out talk,contactTalk);
            int movedX=x-X,movedY=y-Y;
            if(admitted)Face(movedX!=0||movedY!=0?movedX:dx,movedX!=0||movedY!=0?movedY:dy);
            X=x;Y=y;ViewX=ox;ViewY=oy;
            Facility=-1;
            if(admitted)for(int i=0;i<12;i++)if(data[9224+2*i]==X && data[9225+2*i]==Y){Facility=i;break;}
            return admitted;
        }
        public bool Move(int dx,int dy)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=1)return false;
            int x=X+dx,y=Y+dy;
            if(!TerrainAllows(x,y))return false;
            X=x;Y=y;Face(dx,dy);
            // Original 6958..69D2 scrolling thresholds; absolute position stays unchanged.
            if((dx==-1 && X-ViewX<4 && ViewX!=0) || (dx==1 && X-ViewX>18 && ViewX!=72))
                ViewX=Math.Max(0,Math.Min(72,ViewX+dx));
            if((dy==-1 && Y-ViewY<4 && ViewY!=0) || (dy==1 && Y-ViewY>18 && ViewY!=72))
                ViewY=Math.Max(0,Math.Min(72,ViewY+dy));
            Facility=-1;
            for(int i=0;i<12;i++)if(data[9224+2*i]==X && data[9225+2*i]==Y){Facility=i;break;}
            return true;
        }
        public void MoveBelowFacility(int slot)
        {
            if(slot<0 || slot>=12 || Facility!=slot || Y>=94)throw new InvalidOperationException("Not at facility entry.");
            // Source1B79D increments CBA before calling the event/handler; viewport unchanged.
            Y++;Facility=-1;
        }
        // FEA:B303 redraws the city then calls60E0 with BX2 (down).
        // 60E0 toggles0280 even without displacement; this is not TurnInPlace.
        public void FaceAfterFacilityReturn()
        {Facing=2;WalkPhase^=1;}
        public byte Tile(int x,int y)
        {if(x<0 || y<0 || x>=96 || y>=96)throw new ArgumentOutOfRangeException();return data[8+y*96+x];}
        private void Draw(byte[] canvas,int cellX,int cellY,int screenX,int screenY,int block)
        {
            int tile=Tile(cellX,cellY),at=9252+tile*128;
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int color=0,bit=7-x%8;
                for(int plane=0;plane<4;plane++)
                {
                    int i=plane*32+y*2+x/8;int v=data[at+i];
                    if(block>=0)
                    {
                        // Blend against already drawn VRAM (including NPCs), not the
                        // original terrain tile, which would erase prior sprites.
                        byte[] sprites=directional??data;
                        int s=(directional==null?39972:Facing*1280+WalkPhase*640)+block*160;
                        int old=canvas[(screenY+y)*640+screenX+x];
                        int keep=(sprites[s+128+i%32]>>bit)&1;
                        color|=((((old>>plane)&1)&keep)|((sprites[s+i]>>bit)&1))<<plane;
                    }
                    else color|=((v>>bit)&1)<<plane;
                }
                canvas[(screenY+y)*640+screenX+x]=(byte)color;
            }
        }
        public byte[] Render(byte[] baseIndices)
        {return Render(baseIndices,true);}
        // B303 invalidates/redraws only map+player, no NPC publication here.
        public byte[] RenderFacilityReturn(byte[] currentIndices)
        {return Render(currentIndices,false);}
        // F79:2103/1FAC redraws pristine terrain only, without 60E0 actors.
        // Preserve current camera/facing/phase and every pixel outside the map.
        public byte[] RenderTerrain(byte[] baseIndices)
        {
            if(baseIndices==null || baseIndices.Length!=307200)throw new ArgumentException("Canvas size.");
            byte[] canvas=(byte[])baseIndices.Clone();
            for(int y=0;y<24;y++)for(int x=0;x<24;x++)Draw(canvas,ViewX+x,ViewY+y,96+16*x,48+16*y,-1);
            return canvas;
        }
        private byte[] Render(byte[] baseIndices,bool people)
        {
            byte[] canvas=RenderTerrain(baseIndices);
            if(people&&PaintPeople!=null)PaintPeople(canvas,ViewX,ViewY);
            int px=X-ViewX,py=Y-ViewY;
            for(int b=0;b<4;b++)Draw(canvas,X+b%2,Y+b/2,96+16*(px+b%2),48+16*(py+b/2),b);
            return canvas;
        }
    }
}
