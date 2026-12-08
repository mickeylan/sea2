$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($name in @('JohnRow5DiceSelection','JohnRow5DiceVisit','JohnRow5DiceRoll','JohnRow5DiceHand','JohnRow5DiceScreen','JohnRow5DiceResources','JohnRow5DiceStake','JohnRow5DiceComparison','JohnRow5DiceSettlement','JohnRow5OpeningVisit','JohnRow5OpeningScreen','JohnFacility1Row5Resources','JohnPostedQuoteCursor','JohnGeneratedPortraits','JohnPortChatHiringScreen','JohnPriceChoice','JohnWindowRestore','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnSourceRandom','JohnRow5BlackjackVisit','JohnRow5BlackjackCards','JohnRow5BlackjackSettlement','JohnRow5BlackjackScreen','JohnRow5BlackjackResources','JohnQuantityInput','JohnQuantityScreen','JohnFacility1MenuScreen','JohnFacility1Resources','JohnWaitIndicator')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class Row5InitialCheck {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static string Run(){Func<string,byte[]> load=f=>File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+f);
 foreach(int game in new[]{0,1})foreach(int animation in new[]{0,1})foreach(bool yes in new[]{false,true}){
 byte[] ds=new byte[65536];ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0x12ae]=100;ds[0x8a1e]=24;ds[0xca4]=(byte)animation;byte[] before=(byte[])ds.Clone(),canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);
 var clock=new Sea2.Prototype.JohnDriverIrqClock();var rng=new Sea2.Prototype.JohnSourceRandom(123);var oracle=new Sea2.Prototype.JohnSourceRandom(123);int draws=0;var o=new Sea2.Prototype.JohnRow5OpeningVisit(ds,canvas,game,load,clock,n=>{C(n==(draws%2==0?0x3fff:7),"source face then style order");draws++;return rng.Next(n);},rng.Next);
 for(int i=0;i<game+1;i++){int face=oracle.Next(0x3fff)|0xc000;oracle.Next(7);if(game==0)C((o.State[0xbd76]|o.State[0xbd77]<<8)==face,"source BD76 face publication");}C(rng.State==oracle.State&&draws==2*(game+1),"initial exact sharedRNG two/four draws");for(int i=0;i<65536;i++)C(ds[i]==before[i],"inputDS immutable");
 o.Poll(canvas,0);oracle.Next(100);if(!yes){C(o.Key(canvas,29,0)&&o.Selection==1,"visible No navigation");oracle.Next(100);}C(o.Key(canvas,13,0),"submit source choice");oracle.Next(100);uint seed=rng.State;long now=0;for(int n=0;o.Stage==Sea2.Prototype.JohnRow5OpeningVisit.Phase.Restore;n++){C(n<100,"bounded source choice796D");now+=20000;o.Poll(canvas,now);C(!o.Key(canvas,13,now)&&rng.State==seed,"restore rejects input without RNG");}
 C(o.RestoreWaits==(animation==0?0:4),"GRAPH0 four paired waits");C(o.Stage==(yes?Sea2.Prototype.JohnRow5OpeningVisit.Phase.Limit:Sea2.Prototype.JohnRow5OpeningVisit.Phase.Finished),"decline returned/Yes explicit unimplemented limit");C((o.Blocker!=null)==yes,"no fake rounds");C(o.State[0x12ae]==100&&o.State[0x12af]==0&&rng.State==oracle.State,"no invented stake or RNG");C(!o.Key(canvas,27,now)&&!o.Poll(canvas,now),"no replay");
 }
 foreach(int game in new[]{0,1})foreach(int money in new[]{0,1,9,-1,-65536}){
 byte[] ds=new byte[65536],canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);byte[] before=(byte[])canvas.Clone();ds[0x12ae]=(byte)money;ds[0x12af]=(byte)(money>>8);ds[0x12b0]=(byte)(money>>16);ds[0x12b1]=(byte)(money>>24);ds[0xc2ce]=255;ds[0xc2cf]=255;
 var o=new Sea2.Prototype.JohnRow5OpeningVisit(ds,canvas,game,f=>{throw new Exception("Below10 must not load resources");},new Sea2.Prototype.JohnDriverIrqClock(),n=>{throw new Exception("Below10 RNG forbidden");},n=>{throw new Exception("Below10 poll RNG forbidden");});C(o.Stage==Sea2.Prototype.JohnRow5OpeningVisit.Phase.Finished&&o.Blocker==null&&!o.Key(canvas,13,0)&&!o.Poll(canvas,0),"source signed money early return BEFORE actor or resources");byte[] after=o.State;for(int i=0;i<65536;i++)C(after[i]==ds[i],"below10 source DS unchanged");for(int i=0;i<canvas.Length;i++)C(canvas[i]==before[i],"below10 fullcanvas unchanged");
 }
 return "PASS row5 initial 8 synthetic two-game animated/immediate No/Yes-limit routes/"+checks+" assertions/two-or-four face-style RNG draws/visible GRAPH0 choice/four796Dwaits/no-money/no-replay; NOT actual rounds, scratchDS equivalence or Player";
 }
}
'@
Add-Type -TypeDefinition $source
[Row5InitialCheck]::Run()
