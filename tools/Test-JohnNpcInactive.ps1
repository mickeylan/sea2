$ErrorActionPreference='Stop'
$test=@'
public static class NpcInactiveCheck {
 public static void Run(byte[] sprites,byte[] walking){
  int assertions=0;
  for(int time=0;time<256;time++){
   if(time>=12&&time<60)continue;
   var p=new Sea2.Prototype.JohnCityPeople(sprites);
   var rng=new Sea2.Prototype.JohnSourceRandom(0x1au);
   p.AdvanceActive(24,67,54,79,67,rng.Next,delegate(int x,int y){return true;});
   for(int repeat=0;repeat<2;repeat++){
    p.Advance(time,0,0,0,0,delegate(int n){throw new System.Exception("Inactive RNG forbidden");},delegate(int x,int y){throw new System.Exception("Inactive terrain forbidden");});
    for(int i=0;i<8;i++){
     int k=i%4,entrance=k==3?4:k,ex=walking[9224+2*entrance],ey=walking[9225+2*entrance];
     int x=i<4?(ex-2)&255:(ex+2)&255,y=(ey+1)&255,s=i<4?2:k;
     if(k==2){x=i<4?ex:255;y=i<4?ey:255;}
     if(p.X(i)!=x||p.Y(i)!=y||p.State(i)!=s)throw new System.Exception("8B3B reset record "+i+" time "+time);
     assertions+=3;
    }
    if(p.Contact(39,60,time)!=0||p.FacingContact(39,61,0,-1,time))throw new System.Exception("Inactive contact");assertions+=2;
   }
  }
  System.Console.WriteLine("PASS 0000:8B3B inactive reset "+assertions+" assertions/all208inactive bytes/tworepeats/eightentrance-derivedrecords/noRNG-terrain/no-contact; component NOT actualPlayer");
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnNpcWalkingRule.cs')+"`n"+[IO.File]::ReadAllText('Assets/Scripts/JohnSourceRandom.cs').Replace('using System;','')+"`n"+[IO.File]::ReadAllText('Assets/Scripts/JohnCityPeople.cs').Replace('using System;','').Replace('using System.Security.Cryptography;','').Replace('SHA256.Create()','System.Security.Cryptography.SHA256.Create()')+"`n"+$test)
[NpcInactiveCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-npcs.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-walking.bytes'))
