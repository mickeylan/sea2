$ErrorActionPreference='Stop'
$source=Get-Content -Raw 'Assets/Scripts/JohnPortChatRoster.cs'
$test=@'
namespace Sea2.Tests {
using System;
using System.Collections.Generic;
using Sea2.Prototype;
public static class ChatRosterTest {
 static long n;
 static void Check(bool v,string s){if(!v)throw new Exception(s);n++;}
 static int Word(byte[] s,int p){return s[p%65536]+256*s[(p+1)%65536];}
 static void Write(byte[] s,int p,int v){s[p]=(byte)v;s[p+1]=(byte)(v/256);}
 public static string Run(){
  for(int fixture=0;fixture<256;fixture++){
   byte[] ds=new byte[65536];for(int i=0;i<ds.Length;i++)ds[i]=(byte)((i*29+fixture*7)&255);
   ds[0xcae]=(byte)(fixture%130);ds[0x12b5]=(byte)(fixture%120);Write(ds,0xc2ce,0x12b6+50*(fixture%120));
   int home=0x5f54+22*ds[0xcae];Write(ds,home,1234);Write(ds,home+2,2345);
   for(int i=0;i<70;i++){int f=0x2e76+133*i;Write(ds,f, i%2==0?1234:1235);Write(ds,f+2,2345);ds[f+0x29]=(byte)(i%3==0?16:0);}
   for(int i=0;i<120;i++){int a=0x12b6+50*i;ds[a+0x31]=(byte)(((i+fixture)%3==0)?32:0);ds[a+0x2c]=(byte)((i*7+fixture)%256);ds[a+0x2d]=(byte)(i%4==0?ds[0xcae]:255);ds[a+0x2f]=(byte)(((i+fixture)%5==0)?16:0);}
   byte[] expected=(byte[])ds.Clone();var all=new List<int>();var valid=new List<int>();int cp=Word(ds,0xc2ce);
   for(int i=0;i<120;i++){
    int p=0x12b6+50*i;if(i==ds[0x12b5]||(ds[p+49]&32)==0)continue;
    bool samePort=ds[p+45]==ds[0xcae],sameFleet=ds[p+44]==ds[(cp+44)%65536],remote=false;
    if(ds[p+44]<70){int q=0x2e76+133*ds[p+44];remote=(ds[q+41]&16)!=0&&Word(ds,q)==1234&&Word(ds,q+2)==2345;}
    if(samePort||sameFleet||remote)all.Add(i);
   }
   for(int i=0;i<all.Count;i++)Write(expected,0x538+2*i,all[i]);
   foreach(int i in all)if((ds[0x12b6+50*i+47]&16)==0)valid.Add(i);
   for(int i=0;i<valid.Count;i++)Write(expected,0x538+2*i,valid[i]);
   if(valid.Count==0)Write(expected,0x538,255);
   var r=new JohnPortChatRoster(ds);Check(r.Count==(valid.Count==0?all.Count:valid.Count),"original-count");Check(r.Sentinel==(valid.Count==0),"sentinel");int[] list=r.Actors;Check(list.Length==valid.Count,"filtered-length");for(int i=0;i<list.Length;i++)Check(list[i]==valid[i],"stable-order");
   byte[] actual=r.State;for(int i=0;i<65536;i++)Check(actual[i]==expected[i],"fullDS/scratchtail "+i);
   if(list.Length>0){list[0]=999;Check(r.Actors[0]!=999,"actor clone");}actual[0x538]=123;Check(r.State[0x538]!=123,"state clone");ds[0x538]=124;Check(r.State[0x538]!=124,"input clone");
  }
  // All-filtered and empty are distinct: return original count with FF, never invented empty roster.
  foreach(int total in new[]{0,1,120}){
   byte[] s=new byte[65536];s[0x12b5]=255;
   for(int i=0;i<total;i++){s[0x12b6+50*i+49]=32;s[0x12b6+50*i+47]=16;}
   var r=new JohnPortChatRoster(s);Check(r.Count==total&&r.Sentinel&&r.Actors.Length==0&&Word(r.State,0x538)==255,"FF original count including120");
  }
  return "PASS source2FBA-30A2 roster256fixtures/"+n+" assertions/full64K-scratch-tail/stable-order/currentport-samefleet-activeXY/bit31+bit2F/excludedactor/FF-originalcount0-1-120/clones; not normalPlayer roster certification";
 }
}
}
'@
Add-Type -TypeDefinition ($source+$test)
[Sea2.Tests.ChatRosterTest]::Run()
