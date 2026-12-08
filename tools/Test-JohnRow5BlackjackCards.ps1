$ErrorActionPreference='Stop'
$source='using System;'
foreach($name in @('JohnRow5BlackjackCards','JohnSourceRandom')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class BlackjackCardsCheck {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static int Score(byte[] values,int n){int sum=0;bool ace=false;for(int i=0;i<n;i++){sum+=values[i];ace|=values[i]==1;}sum=(short)sum;if(ace&&sum<=11)sum=(short)(sum+10);return sum;}
 public static string Run(){
 for(int high=0;high<65536;high++)foreach(int low in new[]{0,9,10,499,500,501,65535}){int money=unchecked((int)(((uint)high<<16)|(uint)low));int source=money;if((short)high>0||high==0&&low>500)source=500;C(Sea2.Prototype.JohnRow5BlackjackCards.MaximumStake(money)==source,"000E signedhigh/unsignedlow all65536 highwords");}
 for(int a=0;a<256;a++)C(Sea2.Prototype.JohnRow5BlackjackCards.Value((byte)a)==(a%13>=10?10:a%13+1),"0384 unsignedDIV13/clamp");
 byte[] hand=new byte[6];for(int bits=0;bits<1000000;bits++){int x=bits;for(int i=0;i<6;i++){hand[i]=(byte)(1+x%10);x/=10;}C(Sea2.Prototype.JohnRow5BlackjackCards.Score(hand,6)==Score(hand,6),"01AC exhaustive sixcard values");}
 foreach(int n in new[]{0,1,11,128,129,257,300}){byte[] values=new byte[n];for(int i=0;i<n;i++)values[i]=255;if(n>0)values[0]=1;C(Sea2.Prototype.JohnRow5BlackjackCards.Score(values,n)==Score(values,n),"signedLOW16 sum and oneace elevation");}
 for(uint seed=0;seed<256;seed++){
 var rng=new Sea2.Prototype.JohnSourceRandom(seed);var oracle=new Sea2.Prototype.JohnSourceRandom(seed);int calls=0;byte[] got=Sea2.Prototype.JohnRow5BlackjackCards.Deal(n=>{calls++;C(n==52,"0026 rand52 bound");return rng.Next(n);});
 // Independent original XOR swap and advancing SI counter, not a modern shuffle.
 byte[] deck=new byte[52];for(int i=0;i<52;i++)deck[i]=(byte)i;int at=0;for(int i=0;i<208;i++){int p=oracle.Next(52);if(at!=p){deck[at]^=deck[p];deck[p]^=deck[at];deck[at]^=deck[p];}at++;if(at==52)at=0;}
 C(calls==208&&got.Length==24&&rng.State==oracle.State,"208source draws and only24 outputbytes");bool[] seen=new bool[52];for(int i=0;i<24;i++){C(got[i]==deck[i]&&!seen[got[i]],"exact first24 shuffled uniqueness");seen[got[i]]=true;}
 }
 int fixedDraws=0;byte[] identity=Sea2.Prototype.JohnRow5BlackjackCards.Deal(n=>(fixedDraws++)%52);C(fixedDraws==208,"same-index draws still consumed");for(int i=0;i<24;i++)C(identity[i]==i,"same-index avoids XOR zeroing");
 return "PASS blackjack0026 256 seeds/exact208 sharedrand52 draws/24 authentic cards/0384 all256 values/01AC million sixcard scores/signedLOW16 sum/"+checks+" assertions; NOT rendered round, bets, payout or Player";
 }
}
'@
Add-Type -TypeDefinition $source
[BlackjackCardsCheck]::Run()
