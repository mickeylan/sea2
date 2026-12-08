$ErrorActionPreference='Stop'
$source="using System;using System.IO;using System.Text;using System.Collections.Generic;using System.Globalization;using System.Security.Cryptography;"
foreach($n in @('JohnRow3GreetingResources','JohnMoneyDisplay','JohnFacility1Resources','JohnFacility1MenuScreen','JohnRow3PaidVisit','JohnDrinkResources','JohnPortChatInformation','JohnPortChatHiringVisit','JohnPriceChoice','JohnGeneratedPortraits','JohnFacility1Row3Visit','JohnFacility1Row3Resources','JohnPortChatSelection','JohnPortChatRoster','JohnPortChatTableScreen','JohnPortChatResources','JohnWindowRestore','JohnWaitIndicator','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnSourceRandom','JohnCrewHireDialogue','JohnCrewResources','JohnPostedQuoteCursor','JohnPortChatHiringScreen','JohnSlot7Event','JohnSlot1Event09','JohnEvent10','JohnEvent11','JohnFirstTradeEvent','JohnInitialEntryFields')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class Row3Check {
 static int checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static string Run(){
  foreach(int style in new[]{-1,-2,-3,-4,0,1,2,3,4,5,6})foreach(int actor in new[]{69,85})foreach(int animation in new[]{0,1})foreach(uint seed in new uint[]{0,1,2,0xffffffff}){
   byte[] ds=new byte[65536],raw=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(raw,0,ds,0xca4,raw.Length);ds[0x12b5]=0;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0xcae]=0;ds[0xca4]=(byte)animation;ds[0x12b6+44]=0;
   for(int a=0;a<120;a++)ds[0x12b6+50*a+49]=0;
   int p=0x12b6+50*actor;ds[p+49]=32;ds[p+47]|=16;ds[p+44]=0;ds[p+26]=31;ds[p+27]=0;
   if(style==-2)ds[p+26]=0;else if(style==-3)ds[p+26]=18;else if(style==-4)ds[p+26]=44;
   if(style>=0){ds[p+26]=0xa7;ds[p+27]=0xd3;ds[p+0x31]=(byte)(32|style);ds[p+31]=15;}
   byte[] canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);byte[] before=(byte[])canvas.Clone(),input=(byte[])ds.Clone();
   var rng=new Sea2.Prototype.JohnSourceRandom(seed);var oracle=new Sea2.Prototype.JohnSourceRandom(seed);var clock=new Sea2.Prototype.JohnDriverIrqClock();
   Func<string,byte[]> load=f=>File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+f);
   if(style==0&&actor==85&&animation==0&&seed==0){for(int bad=7;bad<16;bad++){byte[] invalid=(byte[])ds.Clone();invalid[p+0x31]=(byte)(32|bad);byte[] savedInvalid=(byte[])invalid.Clone();bool refused=false;try{new Sea2.Prototype.JohnFacility1Row3Visit(invalid,canvas,load,c=>new byte[8],rng.Next,clock);}catch(NotSupportedException){refused=true;}C(refused&&rng.State==oracle.State&&!clock.Busy,"unsupportedstyle7to15 atomic before sharedRNG/clock");for(int i=0;i<canvas.Length;i++)C(canvas[i]==before[i],"unsupportedstyle canvas unchanged");for(int i=0;i<invalid.Length;i++)C(invalid[i]==savedInvalid[i],"unsupportedstyle DS unchanged");}}
   var owner=new Sea2.Prototype.JohnFacility1Row3Visit(ds,canvas,load,c=>new byte[8],rng.Next,clock);C(rng.State==oracle.State&&owner.TableOpen,"entry no random");long now=0;
   owner.Poll(canvas,13,now);oracle.Next(100);int polls=0;
   while(!owner.Waiting&&polls++<100){now+=20000;owner.Poll(canvas,0,now);}int message=0x86+oracle.Next(3);C(owner.Waiting&&owner.SelectedActor==actor&&owner.MessageId==message&&owner.Replies==1&&rng.State==oracle.State,"samefleet exact poll100 then rand3 after TABLE restore");
   if(style>=0){byte[] portrait=new Sea2.Prototype.JohnGeneratedPortraits(load("john-generated-portraits.bytes")).Portrait(0xd3a7,style);for(int y=0;y<80;y++)for(int x=0;x<64;x++)C(canvas[(248+y)*640+176+x]==portrait[y*64+x],"source7D39 generated face full5120 pixels using actor+31h style");}
   if(style<0){int id=ds[p+26];byte[] portrait;if(id==44){portrait=File.ReadAllBytes("Builds/PortEntryEvidence/ChatFace44/portrait44.indices");}else{byte[] bank=load("john-slot7-ui.bytes");portrait=new byte[5120];Array.Copy(bank,56+136*112+(id==0?0:id==18?1:2)*5120,portrait,0,5120);}for(int y=0;y<80;y++)for(int x=0;x<64;x++)C(canvas[(248+y)*640+176+x]==portrait[y*64+x],"source7D39 fixed0-18-31-44 from actual face field not actor identity");}
   byte[] expected=new Sea2.Prototype.JohnPortChatRoster(ds,true).State;expected[0xaeea]=(byte)p;expected[0xaeeb]=(byte)(p>>8);expected[0xbb38]=(byte)actor;expected[0xaef0]=expected[0xaef1]=0;
   byte[] actual=owner.State;for(int i=0;i<65536;i++)C(actual[i]==expected[i],"fullDS only roster pointer speaker AEF0");uint saved=rng.State;C(!owner.Poll(canvas,32,now)&&rng.State==saved,"Space ignored at low level490B");now+=1000000;C(owner.Poll(canvas,0,now)&&owner.IndicatorToggles==1&&rng.State==saved&&owner.Waiting,"source490B sharedF1 24count indicator toggles without replyDS/RNG");owner.Poll(canvas,13,now);polls=0;while(!owner.TableOpen&&polls++<100){now+=20000;owner.Poll(canvas,0,now);}C(owner.TableOpen&&rng.State==saved,"ACK panel796D rebuild3048 no random");
   owner.Poll(canvas,27,now);oracle.Next(100);polls=0;while(!owner.Finished&&polls++<100){now+=20000;owner.Poll(canvas,0,now);}C(owner.Finished&&!clock.Busy&&rng.State==oracle.State,"TABLE cancel after exact poll100 restore");for(int i=0;i<canvas.Length;i++)C(canvas[i]==before[i],"wholecanvas back to parent");for(int i=0;i<65536;i++)C(ds[i]==input[i],"inputDS clone");C(!owner.Poll(canvas,13,now)&&rng.State==oracle.State,"finished no replay");
  }
  int emptyRoutes=0;
  foreach(int animation in new[]{0,1})foreach(int sentinelCount in new[]{0,1})foreach(int clerk in new[]{69,255})foreach(int affinity in new[]{0,49,50,255})foreach(uint seed in new uint[]{0,1,2,0xffffffff}){
   byte[] ds=new byte[65536],raw=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(raw,0,ds,0xca4,raw.Length);ds[0x12b5]=0;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0xcae]=0;ds[0xca4]=(byte)animation;ds[0xaee8]=(byte)affinity;
   for(int a=0;a<120;a++)ds[0x12b6+50*a+49]=0;
   for(int i=0;i<30;i++)ds[0x2e1b+i]=255;
   if(clerk==69){ds[0x2e1b]=69;ds[0x12b6+50*69+46]=3;ds[0x12b6+50*69+26]=31;ds[0x12b6+50*69+27]=0;}
   if(sentinelCount==1){int p=0x12b6+50*85;ds[p+49]=32;ds[p+47]&=239;ds[p+44]=ds[0x12b6+44];}
   var roster=new Sea2.Prototype.JohnPortChatRoster(ds,true);C(roster.Sentinel&&roster.Count==sentinelCount,"source3048 sentinel evennonzero count");byte[] expected=roster.State,input=(byte[])ds.Clone();
   byte[] canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);byte[] before=(byte[])canvas.Clone();
   Func<string,byte[]> load=f=>File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+f);var rng=new Sea2.Prototype.JohnSourceRandom(seed);var oracle=new Sea2.Prototype.JohnSourceRandom(seed);var clock=new Sea2.Prototype.JohnDriverIrqClock();
   bool generated=affinity>=50||clerk==255;byte[] portrait=null;if(generated){ushort f=(ushort)(oracle.Next(0x3fff)|0xc000);int style=oracle.Next(7);portrait=new Sea2.Prototype.JohnGeneratedPortraits(load("john-generated-portraits.bytes")).Portrait(f,style);}
   var bounds=new List<int>();var owner=new Sea2.Prototype.JohnFacility1Row3Visit(ds,canvas,load,c=>new byte[8],n=>{bounds.Add(n);return rng.Next(n);},clock);C(bounds.Count==(generated?2:0)&&(!generated||(bounds[0]==0x3fff&&bounds[1]==7)),"exact RNG bounds and order16383 then7 only7E15");C(owner.Waiting&&!owner.TableOpen&&!owner.Finished&&owner.SelectedActor==-1&&owner.Replies==0&&owner.MessageId==(affinity>=50?0x26:0x27)&&rng.State==oracle.State,"6B00 exact26or27 and source7E15 two draws or909B no draws");
   if(portrait!=null)for(int y=0;y<80;y++)for(int x=0;x<64;x++)C(canvas[(248+y)*640+176+x]==portrait[64*y+x],"empty randomportrait full5120 pixels");
   byte[] actual=owner.State;for(int i=0;i<65536;i++)C(actual[i]==expected[i]&&ds[i]==input[i],"empty fullDS rosteronly no selectedactor stores");
   C(!owner.Poll(canvas,0,0)&&clock.Busy&&owner.IndicatorToggles==0,"empty490B first poll arms24futureIRQs, does not charge elapsed time");long now=1000000;C(owner.Poll(canvas,0,now)&&owner.IndicatorToggles==1&&owner.Waiting&&rng.State==oracle.State,"empty490B realIRQ noextraRNG");owner.Poll(canvas,27,now);int polls=0;while(!owner.Finished&&polls++<100){now+=20000;owner.Poll(canvas,0,now);}C(owner.Finished&&!owner.TableOpen&&!clock.Busy&&rng.State==oracle.State,"empty796D finishes visit not table rebuild");for(int i=0;i<canvas.Length;i++)C(canvas[i]==before[i],"empty fullcanvas restore");C(!owner.Poll(canvas,13,now)&&rng.State==oracle.State,"empty finished no duplicate draws");emptyRoutes++;
  }
  C(emptyRoutes==128,"128 empty/sentinel synthetic routes");
  int[] jobs={3,4,5,2,6};for(int priority=0;priority<5;priority++){byte[] s=new byte[65536];for(int i=0;i<30;i++)s[0x2e1b+i]=255;for(int i=4;i>=priority;i--){int actor=60+i;s[0x2e1b+4-i]=(byte)actor;s[0x12b6+50*actor+46]=(byte)jobs[i];}C(Sea2.Prototype.JohnCrewHireDialogue.ClerkActor(s)==60+priority,"909B priority3-4-5-2-6 outranks earlier list position");}
  {byte[] s=new byte[65536];for(int i=0;i<30;i++)s[0x2e1b+i]=255;s[0x2e1b]=69;s[0x2e1b+29]=85;C(Sea2.Prototype.JohnCrewHireDialogue.ClerkActor(s)==85,"909B nojob match retains last nonFF actor, not invented69 fallback");}
  return "PASS row3 128empty-sentinel6B00-26or27 routes/7E15-twoDraws-909B-FFfallback/finishNotRebuild plus samefleet64 fixed0-18-31-44 includingpreserved16portrait31 plus112 generated7D39-7C95 actors69+85 style0..6 full5120portraitpixels/no-extraRNG synthetic animated/immediate seed routes/"+checks+" assertions/source3048 TABLE86-rand100-13waits/6270rand3-MSG86..88-ACK-796D-rebuild/cancel-fullcanvas/full64K-publication/no-replay; NOT natural actor85 membership/portrait or otherfleetMENU0C; actualPlayer69 separately";
 }
}
'@
Add-Type -TypeDefinition $source
[Row3Check]::Run()
