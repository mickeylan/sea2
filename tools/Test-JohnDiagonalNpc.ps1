$ErrorActionPreference='Stop'
$fixture=@'
public static class DiagonalNpcCheck {
 static int count;
 static void Check(bool b,string s){count++;if(!b)throw new System.Exception(s);}
 public static void Run(byte[] bank){
  var p=new Sea2.Prototype.JohnCityPeople(bank);
  int[] vx={0,1,0,-1},vy={-1,0,1,0};
  // Baseline NPC centres are read from the existing resource-backed population.
  for(int i=0;i<8;i++)if(p.X(i)!=255)for(int d=0;d<4;d++){
   int dx=vx[d],dy=vy[d],nx=p.X(i),ny=p.Y(i);
   int x=nx-2*dx,y=ny-2*dy;
   Check(p.Contact(x+dx,y+dy,24)!=0,"real aligned footprint");
   Check(p.FacingContact(x,y,dx,dy,24),"real aligned target preserved");
   Check(!p.FacingContact(x,y,dx,dy,0),"inactive population");
  }
  for(int d=0;d<4;d++)for(int sign=-1;sign<=1;sign+=2){
   int dx=vx[d],dy=vy[d];
   // Centre offset two forward/one sideways: origin is clear, next cell
   // intersects diagonal footprint, opposite lateral step remains clear.
   int nx=40+2*dx+sign*dy,ny=40+2*dy+sign*dx;
   System.Func<int,int,int> contact=(a,b)=>System.Math.Abs(a-nx)<=1&&System.Math.Abs(b-ny)<=1?1:0;
   for(int initial=0;initial<=10;initial++){
    int x=40,y=40,ox=30,oy=30,c=initial,talk;
    Check(contact(x,y)==0&&contact(x+dx,y+dy)!=0,"diagonal blocking case");
    bool admitted=Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,dx,dy,ref c,contact,(a,b)=>true,out talk,false);
    Check(admitted&&talk==0,"explicit adapter never auto talks even counter10");
    Check(x==40-sign*dy&&y==40-sign*dx,"one lateral escape away from diagonal NPC");
    Check(contact(x,y)==0,"escape never crosses NPC footprint");
    Check(c==System.Math.Min(10,initial+1),"real counter retained not reset to avoid talk");
   }
   {int x=40,y=40,ox=30,oy=30,c=10,talk;
    bool admitted=Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,dx,dy,ref c,contact,(a,b)=>false,out talk,false);
    Check(admitted&&x==40&&y==40&&talk==0&&c==10,"both sides blocked no displacement or speech");}
  }
  // Isolated real stationary NPC at79,64: diagonal offsets do not become
  // face-in-place targets merely because the broad contact area overlaps.
  for(int d=0;d<4;d++)for(int sign=-1;sign<=1;sign+=2){
   int dx=vx[d],dy=vy[d],x=79-2*dx-sign*dy,y=64-2*dy-sign*dx;
   Check(p.Contact(x+dx,y+dy,24)!=0,"actual diagonal contact");
   Check(!p.FacingContact(x,y,dx,dy,24),"actual diagonal not aligned");
  }
  System.Console.WriteLine("PASS DiagonalNpc "+count+" assertions/8mirroredapproaches/11counterstates/no-auto-talk/no-NPC-overlap/blocked-both-sides/realbaseline-facing classification; component not Player");
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnCardinalSolver.cs')+[IO.File]::ReadAllText('Assets/Scripts/JohnCityPeople.cs').Replace('using System;','').Replace('using System.Security.Cryptography;','')+[IO.File]::ReadAllText('Assets/Scripts/JohnNpcWalkingRule.cs').Replace('using System;','')
$source=$source.Replace('using System;','using System;using System.Security.Cryptography;')
Add-Type -TypeDefinition ($source+$fixture)
[DiagonalNpcCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-npcs.bytes'))
