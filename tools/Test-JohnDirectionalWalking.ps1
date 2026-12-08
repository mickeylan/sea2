$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class DirectionOracle {
 public static int Run(byte[] bank,byte[] sprites) {
  int n=0;var w=new JohnCityWalking(bank);w.LoadDirectionalSprites(sprites);var c=new byte[307200];
  // Check every rendered sprite bit, masks against terrain at actual moved location.
  int[,] path={{0,-1},{1,0},{0,1},{-1,0},{0,-1},{1,0},{0,1},{-1,0}};
  for(int k=0;k<8;k++) {
   int dx=path[k,0],dy=path[k,1],counter=0,talk;int beforeX=w.X,beforeY=w.Y;
   if(!w.SolveCardinal(dx,dy,ref counter,(a,b)=>0,out talk))throw new Exception("Fixture step refused");
   int mx=w.X-beforeX,my=w.Y-beforeY,face=my<0?0:my>0?2:mx<0?3:1;
   if(w.Facing!=face||w.WalkPhase!=((k+1)&1))throw new Exception("source facing/phase");n++;
   byte[] rendered=w.Render(c);int left=96+16*(w.X-w.ViewX),top=48+16*(w.Y-w.ViewY);
   for(int y=0;y<32;y++)for(int x=0;x<32;x++) {
    int block=(y/16)*2+x/16,xx=x%16,yy=y%16,bit=7-xx%8;
    int tile=w.Tile(w.X+x/16,w.Y+y/16),at=9252+128*tile,sp=1280*face+640*w.WalkPhase+160*block;
    int expected=0;
    for(int plane=0;plane<4;plane++){int i=32*plane+2*yy+xx/8;int old=(bank[at+i]>>bit)&1,keep=(sprites[sp+128+i%32]>>bit)&1,ink=(sprites[sp+i]>>bit)&1;expected|=((old&keep)|ink)<<plane;}
    if(rendered[(top+y)*640+left+x]!=expected)throw new Exception("sprite pixel "+k+"/"+x+","+y);n++;
   }
  }
  int tx=w.X,ty=w.Y,vx=w.ViewX,vy=w.ViewY,phase=w.WalkPhase;
  for(int k=0;k<4;k++) {
   w.TurnInPlace(path[k,0],path[k,1]);
   if(w.Facing!=k||w.X!=tx||w.Y!=ty||w.ViewX!=vx||w.ViewY!=vy||w.WalkPhase!=phase)throw new Exception("stationary facing changed position/camera/phase");n++;
   byte[] rendered=w.Render(c);int left=96+16*(w.X-w.ViewX),top=48+16*(w.Y-w.ViewY);
   for(int y=0;y<32;y++)for(int x=0;x<32;x++) {
    int block=(y/16)*2+x/16,xx=x%16,yy=y%16,bit=7-xx%8;
    int at=9252+128*w.Tile(w.X+x/16,w.Y+y/16),sp=1280*k+640*phase+160*block,value=0;
    for(int p=0;p<4;p++){int i=32*p+2*yy+xx/8;value|=((((bank[at+i]>>bit)&1)&((sprites[sp+128+i%32]>>bit)&1))|((sprites[sp+i]>>bit)&1))<<p;}
    if(rendered[(top+y)*640+left+x]!=value)throw new Exception("stationary direction source pixels");n++;
   }
  }
  int returns=0,mapChecks=0;
  for(int i=0;i<c.Length;i++)c[i]=(byte)((i*7)%16);
  w.PaintPeople=(target,vx0,vy0)=>{throw new Exception("B303 must not paint NPCs");};
  // Independent B303->60E0 oracle: all initial facings and both phase values.
  for(int k=0;k<8;k++) {
   if(w.WalkPhase!=(k%2))w.FaceAfterFacilityReturn();
   w.TurnInPlace(path[k/2,0],path[k/2,1]);
   if(w.Facing!=k/2||w.WalkPhase!=k%2)throw new Exception("B303 fixture coverage");
   int oldPhase=w.WalkPhase,oldX=w.X,oldY=w.Y,oldVx=w.ViewX,oldVy=w.ViewY,oldFacility=w.Facility;
   w.FaceAfterFacilityReturn();
   if(w.Facing!=2||w.WalkPhase!=(oldPhase^1)||w.X!=oldX||w.Y!=oldY||w.ViewX!=oldVx||w.ViewY!=oldVy||w.Facility!=oldFacility)throw new Exception("B303 stationary down/phase/coordinate invariant");
   byte[] got=w.RenderFacilityReturn(c);
   int spriteLeft=96+16*(w.X-w.ViewX),spriteTop=48+16*(w.Y-w.ViewY);
   for(int y=0;y<480;y++)for(int x=0;x<640;x++) {
    if(c[y*640+x]!=(byte)(((y*640+x)*7)%16))throw new Exception("B303 input mutation");
    if(x>=spriteLeft&&x<spriteLeft+32&&y>=spriteTop&&y<spriteTop+32)continue;
    int expected=c[y*640+x];
    if(x>=96&&x<480&&y>=48&&y<432) {
     int rx=x-96,ry=y-48,at=9252+128*w.Tile(w.ViewX+rx/16,w.ViewY+ry/16),value=0;
     for(int p=0;p<4;p++)value|=((bank[at+32*p+2*(ry%16)+(rx%16)/8]>>(7-rx%8))&1)<<p;
     expected=value;
    }
    if(got[y*640+x]!=expected)throw new Exception("B303 independent map/outside pixel");mapChecks++;
   }
   // Assemble only player pixels from the raw down-direction record, not the new method.
   int left=96+16*(w.X-w.ViewX),top=48+16*(w.Y-w.ViewY);
   for(int y=0;y<32;y++)for(int x=0;x<32;x++) {
    int block=(y/16)*2+x/16,xx=x%16,yy=y%16,bit=7-xx%8;
    int at=9252+128*w.Tile(w.X+x/16,w.Y+y/16),sp=2560+640*(oldPhase^1)+160*block,value=0;
    for(int p=0;p<4;p++){int i=32*p+2*yy+xx/8;value|=((((bank[at+i]>>bit)&1)&((sprites[sp+128+i%32]>>bit)&1))|((sprites[sp+i]>>bit)&1))<<p;}
    if(got[(top+y)*640+left+x]!=value)throw new Exception("B303 independent down sprite pixel");returns++;
   }
  }
  if(returns!=8192||mapChecks!=2449408)throw new Exception("B303 return pixel count");
  Console.WriteLine("PASS B303-60E0 eightstationaryreturns/all4facings/both0280phases/8192independentdownspritepixels+2449408map-outsidepixels/inputimmutable/noNPCcallback/position-camera-facilityunchanged; noRNG or world writes");
  int terrainChecks=0;int frozenX=w.X,frozenY=w.Y,frozenViewX=w.ViewX,frozenViewY=w.ViewY,frozenFacing=w.Facing,frozenPhase=w.WalkPhase;
  byte[] terrain=w.RenderTerrain(c);
  for(int y=0;y<480;y++)for(int x=0;x<640;x++){
   int expected=c[640*y+x];
   if(x>=96&&x<480&&y>=48&&y<432){int xx=(x-96)%16,yy=(y-48)%16,tile=w.Tile(w.ViewX+(x-96)/16,w.ViewY+(y-48)/16);expected=0;for(int p=0;p<4;p++)expected|=((bank[9252+128*tile+32*p+2*yy+xx/8]>>(7-xx%8))&1)<<p;}
   if(terrain[640*y+x]!=expected)throw new Exception("F79 terrain-only pixel "+x+","+y);terrainChecks++;
  }
  if(w.X!=frozenX||w.Y!=frozenY||w.ViewX!=frozenViewX||w.ViewY!=frozenViewY||w.Facing!=frozenFacing||w.WalkPhase!=frozenPhase)throw new Exception("F79 changed walking state");
  if(terrainChecks!=307200)throw new Exception("F79 count");
  Console.WriteLine("PASS F79-2103-1FAC terrain-only/all307200independentpixels/map96-48-384-384/noactors-noNPCcallback/outsidepreserved/camera-facing-phaseunchanged");
  return n;
 }
}
'@
$src=([IO.File]::ReadAllText('Assets/Scripts/JohnCityWalking.cs').Replace('using System;','').Replace('using System.Security.Cryptography;',''))+([IO.File]::ReadAllText('Assets/Scripts/JohnCardinalSolver.cs').Replace('using System;',''))
Add-Type -TypeDefinition ($oracle.Replace('using System;','using System;using System.Security.Cryptography;')+$src)
$n=[DirectionOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-walking.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-directional-sprites.bytes'))
if($n-ne12300){throw "Comparison count $n"}
Write-Output "PASS JohnDirectionalWalking $n assertions/8steps/4source-directions/twoXOR0280phases/8192masked-spritepixels/actualmovement-facing; plus4stationarydirections/4096sourceSpritePixels/no displacement-camera-phase changes; no collision or RNG bypass"
