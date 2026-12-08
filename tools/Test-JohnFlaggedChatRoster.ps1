$ErrorActionPreference='Stop'
$test=@'
public static class FlaggedRosterCheck {
 public static void Run(){long n=0;
  for(int fixture=0;fixture<256;fixture++){
   byte[] ds=new byte[65536];for(int p=0;p<65536;p++)ds[p]=(byte)(p*13+fixture);
   ds[0x12b5]=255;ds[0xcae]=0;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;
   for(int a=0;a<120;a++){int p=0x12b6+50*a;ds[p+49]=32;ds[p+45]=0;ds[p+44]=255;ds[p+47]=(byte)((a+fixture)&255);}
   byte[] expected=(byte[])ds.Clone();for(int a=0;a<120;a++){expected[0x538+2*a]=(byte)a;expected[0x539+2*a]=0;}
   var ids=new System.Collections.Generic.List<int>();for(int a=0;a<120;a++)if((ds[0x12b6+50*a+47]&16)!=0)ids.Add(a);
   for(int a=0;a<ids.Count;a++){expected[0x538+2*a]=(byte)ids[a];expected[0x539+2*a]=0;}
   if(ids.Count==0){expected[0x538]=255;expected[0x539]=0;}
   var r=new Sea2.Prototype.JohnPortChatRoster(ds,true);if(r.Count!=(ids.Count==0?120:ids.Count)||r.Sentinel!=(ids.Count==0))throw new System.Exception("3048 count");
   byte[] actual=r.State;for(int p=0;p<65536;p++){if(actual[p]!=expected[p])throw new System.Exception("3048 fullDS "+p);n++;}
   int[] actors=r.Actors;for(int a=0;a<actors.Length;a++){if(actors[a]!=ids[a])throw new System.Exception("3048 stableorder");n++;}
  }
  foreach(int total in new[]{0,1,120}){byte[] ds=new byte[65536];ds[0x12b5]=255;for(int a=0;a<total;a++)ds[0x12b6+50*a+49]=32;var r=new Sea2.Prototype.JohnPortChatRoster(ds,true);if(!r.Sentinel||r.Count!=total||r.Actors.Length!=0||r.State[0x538]!=255||r.State[0x539]!=0)throw new System.Exception("3048 noflag sentinel originalcount");n++;}
  System.Console.WriteLine("PASS source3048 flaggedbit10 roster "+n+" assertions/256fixtures/full64K/stableorder/no-match originalcount0-1-120; NOT hostrow3");
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnPortChatRoster.cs')+$test)
[FlaggedRosterCheck]::Run()
