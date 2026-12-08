$ErrorActionPreference='Stop'
$fixture=@'
public static class CardinalCheck {
 static void Check(bool b,string s){if(!b)throw new System.Exception(s);}
 static int calls;
 static bool T(int x,int y){calls++;return !(y==39 && x!=target);}
 static int target;
 public static void Run(){
  int[] vx={0,1,0,-1},vy={-1,0,1,0};
  for(int d=0;d<4;d++){
   int x=40,y=40,ox=30,oy=30,c=0,talk,dx=vx[d],dy=vy[d];
   Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,dx,dy,ref c,(a,b)=>0,(a,b)=>!(a==40+dx&&b==40+dy),out talk);
   Check(x==40-dy&&y==40-dx,"all4 tie directions negative swapped vector");
  }
  for(int k=1;k<=20;k+= k==1?18:1){
   int x=40,y=40,ox=30,oy=30,c=0,talk;target=40-k;calls=0;
   bool admitted=Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>0,T,out talk);
   Check(admitted&&x==(k==20?40:39)&&y==40&&c==1&&talk==0,"distance1/19/20 one-step");
   Check(calls==(k==1?41:77),"1..19 terrain call count");
  }
  {int x=40,y=40,ox=30,oy=30,c=9,talk;int second=0;
   Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>{if(a==40&&b==39)second++;return a==40&&b==39?1:0;},(a,b)=>true,out talk);
   Check(x==41&&y==40&&c==10&&second==2,"second contact/tie negative side");}
  {int x=40,y=40,ox=30,oy=30,c=9,talk;
   Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>System.Math.Abs(a-40)<=1&&System.Math.Abs(b-38)<=1?1:0,(a,b)=>true,out talk);
   Check(x==41&&y==40,"real6172 radius distance2 only one lateral cell");}
  {int x=40,y=40,ox=30,oy=30,c=10,talk;
   bool admitted=Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>1,(a,b)=>{throw new System.Exception("terrain before talk");},out talk);
   Check(!admitted&&talk==1&&c==0&&x==40&&y==40,"early dialogue");}
  {int x=30,y=40,ox=30,oy=30,c=9,talk;
   bool admitted=Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,-1,0,ref c,(a,b)=>{throw new System.Exception("local guard contact");},(a,b)=>false,out talk);
   Check(admitted&&c==9&&x==30&&ox==30,"local guard admits tail not displacement");}
  {int x=4,y=40,ox=1,oy=30,c=0,talk;
   bool admitted=Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,-1,0,ref c,(a,b)=>1,(a,b)=>true,out talk);
   Check(admitted&&x==4&&ox==0&&c==1,"failed both scans still scroll");}
  {int x=30,y=40,ox=30,oy=30,c=0,talk;
   Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>0,(a,b)=>!(b==39&&a>=30),out talk);
   Check(x==29&&y==40&&ox==29&&x-ox==0,"scan allows local-1 then source scroll");}
  {int x=92,y=40,ox=72,oy=30,c=0,talk;bool saw94=false;
   Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>0,(a,b)=>{if(a==95)throw new System.Exception("world95 sampled");if(a==94)saw94=true;return b!=39;},out talk);
   Check(x==92&&y==40&&saw94,"scan world94 legal/world95 not sampled");}
  {int x=40,y=40,ox=30,oy=30,c=0,talk;
   Sea2.Prototype.JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,0,-1,ref c,(a,b)=>0,(a,b)=>{if(a==38&&b==40)throw new System.Exception("scanned beyond blocked BASE");return !(b==39||(a==39&&b==40));},out talk);
   Check(x==40&&y==40,"BASE block must stop side not continue");}
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnCardinalSolver.cs')+"`n"+$fixture)
[CardinalCheck]::Run()
Write-Output 'PASS source19 distance1/19/20+41/77terrain calls; second6172; real-radius tie one-cell; early talk; local guard; failed movement scroll'
