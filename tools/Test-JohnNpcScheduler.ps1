$ErrorActionPreference='Stop'
$test=@'
public static class NpcSchedulerCheck {
 static int call;static int[] bounds,values;static byte[] map;
 static int Next(int bound){if(call>=bounds.Length||bound!=bounds[call])throw new System.Exception("6269 RNG order at "+call);return values[call++];}
 static bool Terrain(int x,int y){int a=map[8+(y+1)*96+x],b=map[8+(y+1)*96+x+1],l=map[9249],m=map[9250],h=map[9251];return a<m && !(b>=l&&b<m)&&b<h;}
 public static void Run(byte[] sprites,byte[] walking){
  map=walking;
  var p=new Sea2.Prototype.JohnCityPeople(sprites);
  bounds=new[]{2,10,3,10,3,10,3,10,3};values=new[]{1,1,0,1,0,1,0,1,0};call=0;
  p.AdvanceActive(24,42,54,54,68,Next,Terrain);
  if(call!=9||p.Source(4)!=25*0x280)throw new System.Exception("Visible back draw before front loop");
  if(p.X(2)!=79||p.Y(2)!=65||p.State(2)!=2)throw new System.Exception("Source map rejects tested i2 candidate or rule mismatch");
  // Same stream except collision failure must consume a further rand3.
  p=new Sea2.Prototype.JohnCityPeople(sprites);bounds=new[]{2,10,3,10,3,10,3,3,10,3};values=new[]{1,1,0,1,0,1,0,0,1,0};call=0;
  p.AdvanceActive(24,42,54,79,66,Next,Terrain);
  if(call!=10||p.X(2)!=79||p.Y(2)!=64||p.State(2)!=1)throw new System.Exception("NPC must not enter main character rectangle");
  // Independently supplied REA13 oracle; explicit hypothetical input, NOT startup seed.
  p=new Sea2.Prototype.JohnCityPeople(sprites);var rng=new Sea2.Prototype.JohnSourceRandom(0x1au);
  p.AdvanceActive(24,67,54,79,67,rng.Next,Terrain);
  int[] xx={39,52,79,34},yy={60,35,65,47};
  for(int i=0;i<4;i++)if(p.X(i)!=xx[i]||p.Y(i)!=yy[i]||p.State(i)!=2)throw new System.Exception("REA13 complete fourNPC oracle");
  if(rng.State!=0xe9a67872u)throw new System.Exception("REA13 consumed full LCG state mismatch");
  // Inactive clock cannot silently use daytime updates instead of8B3B.
  bool blocked=false;try{p.AdvanceActive(60,42,54,79,66,Next,Terrain);}catch(System.InvalidOperationException){blocked=true;}if(!blocked||call!=10)throw new System.Exception("Night reset is pending not fabricated");
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnNpcWalkingRule.cs')+"`n"+[IO.File]::ReadAllText('Assets/Scripts/JohnSourceRandom.cs').Replace('using System;','')+"`n"+[IO.File]::ReadAllText('Assets/Scripts/JohnCityPeople.cs').Replace('using System;','').Replace('using System.Security.Cryptography;','').Replace('SHA256.Create()','System.Security.Cryptography.SHA256.Create()')+"`n"+$test)
[NpcSchedulerCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-npcs.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-walking.bytes'))
Write-Output 'PASS source6269 visible-back-rand2-before-frontorder/realmap-i2candidate79,65/mainrectangle-reject-extra-rand3/time60refuses;explicit synthetic stream not normal startup trajectory'
