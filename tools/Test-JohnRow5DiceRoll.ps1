$ErrorActionPreference='Stop'
$source='using System;using System.Collections.Generic;'
foreach($n in @('JohnRow5DiceRoll','JohnRow5DiceHand','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnSourceRandom')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class DiceRollCheck {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}static string Snapshot(int kind,int at,byte[] f,ushort[] h){return kind+":"+at+":"+BitConverter.ToString(f)+":"+string.Join(",",h);}
 public static string Run(){
 for(uint seed=0;seed<128;seed++)for(int actor=0;actor<3;actor++)foreach(bool yes in new[]{true,false}){
 var oracle=new Sea2.Prototype.JohnSourceRandom(seed);var rng=new Sea2.Prototype.JohnSourceRandom(seed);var events=new Queue<string>();var waits=new Queue<int>();byte[] faces=new byte[5];ushort[] held=new ushort[5];int expectedDraws=0,passes=actor==2?1:3;
 for(int pass=0;pass<passes;pass++){
 if(pass>0){events.Enqueue(Snapshot(0,-1,faces,held));waits.Enqueue(20);}for(int i=0;i<5;i++)if(held[i]==0){faces[i]=(byte)oracle.Next(6);expectedDraws++;events.Enqueue(Snapshot(1,i,faces,held));waits.Enqueue(20);}byte[] oldFaces=(byte[])faces.Clone();ushort[] oldHeld=(ushort[])held.Clone();int[] order={0,1,2,3,4};Array.Sort(order,(a,b)=>oldFaces[a]!=oldFaces[b]?oldFaces[a]-oldFaces[b]:a-b);for(int i=0;i<5;i++){faces[i]=oldFaces[order[i]];held[i]=oldHeld[order[i]];}waits.Enqueue(10);events.Enqueue(Snapshot(2,-1,faces,held));
 if(actor!=2&&pass<2){int[] counts=new int[6];foreach(byte f in faces)counts[f]++;for(int i=0;i<5;i++)if(counts[faces[i]]>1)held[i]=1;events.Enqueue(Snapshot(3,-1,faces,held));waits.Enqueue(20);}}
 int draws=0;var clock=new Sea2.Prototype.JohnDriverIrqClock();long now=0;var owner=new Sea2.Prototype.JohnRow5DiceRoll(actor,clock,n=>{C(n==6,"source bound6 only");draws++;return rng.Next(n);},(kind,i,f,h)=>{string expected=events.Count>0?events.Dequeue():"none",actual=Snapshot((int)kind,i,f,h);C(expected==actual,"exact source13E1 seed="+seed+" actor="+actor+" expected="+expected+" actual="+actual);f[0]=255;h[0]=65535;},now);
 for(int poll=0;owner.Busy;poll++){C(poll<100,"bounded owner polls");C(waits.Count>0&&clock.Remaining==waits.Dequeue(),"20die-20clear-10sort-20automatic waits before next source action");C(!owner.ResolveChoice(yes),"busy choice refused");now+=1000000;C(owner.Poll(now),"one current wait completes no catchup");}
 C(waits.Count==0&&events.Count==0&&draws==expectedDraws&&rng.State==oracle.State&&!clock.Busy,"exact source draw count/clock owner release/no hidden rerolls");byte[] got=owner.Faces;ushort[] gotHeld=owner.Held;for(int i=0;i<5;i++)C(got[i]==faces[i]&&gotHeld[i]==held[i],"source final raw face/held arrays and immutable callbacks");got[0]=255;gotHeld[0]=65535;C(owner.Faces[0]!=255&&owner.Held[0]!=65535,"published arrays cloned");
 if(actor==2){C(owner.Stage==Sea2.Prototype.JohnRow5DiceRoll.Phase.PlayerChoice&&owner.ResolveChoice(yes),"player source47FC pending afterfirstsort");C(owner.Stage==(yes?Sea2.Prototype.JohnRow5DiceRoll.Phase.Finished:Sea2.Prototype.JohnRow5DiceRoll.Phase.Limit),"Yes genuine stop/No explicit sentinel-stack implementation limit not fakebusiness");}else C(owner.Stage==Sea2.Prototype.JohnRow5DiceRoll.Phase.Finished&&owner.Pass==3,"both opponents complete allthreepasses including allheld");C(!owner.ResolveChoice(yes)&&!owner.Poll(now),"finishedorlimit no replay");
 }
 for(uint seed=0;seed<64;seed++)foreach(bool allHeld in new[]{true,false}){
 var rng=new Sea2.Prototype.JohnSourceRandom(seed);var oracle=new Sea2.Prototype.JohnSourceRandom(seed);var clock=new Sea2.Prototype.JohnDriverIrqClock();long now=0;int calls=0,draws=0;ushort external=0;byte[] f=new byte[5];ushort[] h=new ushort[5];var owner=new Sea2.Prototype.JohnRow5DiceRoll(2,clock,n=>{draws++;return rng.Next(n);},(kind,at,faces,held)=>{if(kind==Sea2.Prototype.JohnRow5DiceRoll.Drawing.PlayerHeld)calls++;},now,()=>external=(ushort)(1-external));
 for(int pass=0;pass<(allHeld?1:3);pass++){
 for(int i=0;i<5;i++)if(h[i]==0)f[i]=(byte)oracle.Next(6);byte[] prev=(byte[])f.Clone();ushort[] keep=(ushort[])h.Clone();int[] order={0,1,2,3,4};Array.Sort(order,(a,b)=>prev[a]!=prev[b]?prev[a]-prev[b]:a-b);for(int i=0;i<5;i++){f[i]=prev[order[i]];h[i]=keep[order[i]];}
 for(int poll=0;owner.Busy;poll++){C(poll<30,"player reroll boundedwaits");now+=1000000;owner.Poll(now);}C(rng.State==oracle.State,"player reroll conditional unheldrand6");for(int i=0;i<5;i++)C(owner.Faces[i]==f[i]&&owner.Held[i]==h[i],"player stablepairedsort survivesfixed2");
 if(pass==2){C(owner.Stage==Sea2.Prototype.JohnRow5DiceRoll.Phase.Finished,"no selector afterpass3");break;}C(owner.ResolveChoice(false)&&owner.Stage==Sea2.Prototype.JohnRow5DiceRoll.Phase.PlayerSelection,"No enters source4684 only with supplied externalword");C(!owner.Select(5,now)&&!owner.Select(-1,now),"atomic invalidsource selectorresult");
 if(allHeld){for(int i=0;i<5;i++){C(owner.Select(i,now)&&owner.Held[i]==1,"source0C18toggle0to1");C(owner.Select(i,now)&&owner.Held[i]==0,"source0C18toggle1to0");C(owner.Select(i,now)&&owner.Held[i]==1,"source0C18retoggle");h[i]=2;}}
 else{int at=Array.IndexOf(h,(ushort)0);C(at>=0&&owner.Select(at,now),"selectone stillunheld");h[at]=2;for(int i=0;i<5;i++)if(owner.Held[i]==2)C(owner.Select(i,now)&&owner.Held[i]==2,"fixed2 cannotuntoggle");}
 C(owner.Select(255,now)&&external==(ushort)((pass+1)%2),"FFbeforecheck mutates externalword0to1to0");if(allHeld)C(owner.Stage==Sea2.Prototype.JohnRow5DiceRoll.Phase.Finished&&draws==5,"allfixed2stops withoutnextpass/RNG");else C(owner.Busy&&clock.Remaining==20,"completionfixes1to2 thennextclear20");
 }
 C(calls>0&&!owner.Select(255,now),"selection paintsallheld and finishedFFrefused");
 }
 return "PASS13E1 768 legacy+128 new playerNo selection routes/FFmutableword/fixed2/threepasses/allheldstop/source unheld-rand6/exactpaint snapshots/20-10F1 waits/stableheldsort/automaticpairthreepasses/playerYes/boundedNo-limit/"+checks+" assertions; NOT actual dice round/Player. Legacy coverage: 768 synthetic";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceRollCheck]::Run()
