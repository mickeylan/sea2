$ErrorActionPreference='Stop'
$source='using System;using System.Collections.Generic;'
foreach($n in @('JohnRow5DiceComparison','JohnRow5DiceHand')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class DiceComparisonCheck {
 sealed class H {public byte[] Raw;public int Kind,First,Second,Strength;public H(byte[] raw){Raw=raw;int[] count=new int[7];foreach(byte d in raw)count[d]++;foreach(int n in count)Kind+=n*(n-1)/2;if(Kind==10)First=raw[0];else if(Kind==3||Kind==6||Kind==4)First=raw[2];else if(Kind==1||Kind==2){foreach(byte d in raw)if(count[d]>1){First=d;break;}}if(Kind==2||Kind==4)foreach(byte d in raw)if(d!=First&&count[d]>1){Second=d;break;}Strength=Kind*100+First*10+Second;}}
 static int Reference(H b,H c,H p){
 if(p.Kind==b.Kind&&b.Kind==c.Kind){switch(p.Kind){case 0:return -19073;case 3:case 6:if(p.First==c.First&&p.First>b.First)return p.Kind==3?-19058:-19042;break;case 1:if(p.First==b.First&&b.First==c.First)return 2;break;case 2:if(p.First<b.First&&b.First==c.First)return 3;if(p.First==c.First&&p.First>b.First&&p.Second<c.Second)return 1;break;}}
 int best=Math.Max(p.Strength,Math.Max(b.Strength,c.Strength));int mask=(p.Strength==best?1:0)|(b.Strength==best?2:0)|(c.Strength==best?4:0);return new[]{-1,0,1,5,2,6,3,4}[mask];
 }
 public static string Run(){long checks=0;var hands=new List<H>();for(int a=0;a<6;a++)for(int b=a;b<6;b++)for(int c=b;c<6;c++)for(int d=c;d<6;d++)for(int e=d;e<6;e++){byte[] raw={(byte)(a==0?6:a),(byte)(b==0?6:b),(byte)(c==0?6:c),(byte)(d==0?6:d),(byte)(e==0?6:e)};hands.Add(new H(raw));}if(hands.Count!=252)throw new Exception("all reachable post-sort normalized hands");
 int inherited0=0,inherited3=0,inherited6=0,bug1=0,bug2=0,bug3=0;foreach(H b in hands)foreach(H c in hands)foreach(H p in hands){int expected=Reference(b,c,p),actual=Sea2.Prototype.JohnRow5DiceComparison.RoundResult(b.Raw,c.Raw,p.Raw);checks++;if(actual!=expected)throw new Exception("source0ECB threehand classification/ordered key/tie branch expected="+expected+" actual="+actual);if(expected==-19073)inherited0++;if(expected==-19058)inherited3++;if(expected==-19042)inherited6++;if(p.Kind==1&&b.Kind==1&&c.Kind==1&&p.First==b.First&&b.First==c.First)bug1++;if(p.Kind==2&&b.Kind==2&&c.Kind==2){if(p.First<b.First&&b.First==c.First)bug2++;if(p.First==c.First&&p.First>b.First&&p.Second<c.Second)bug3++;}}
 if(inherited0==0||inherited3==0||inherited6==0||bug1==0||bug2==0||bug3==0)throw new Exception("all six literal-source quirks exercised");
 return "PASS0ECB-in17E3 all252cubed post-sort zero-to6 hands/independent histogram+packedstrength+bestmask/source sixquirks/inheritedB57F-B58E-B59E/"+checks+" assertions; NOT standalone arbitrary stack/roll UI/dice Player";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceComparisonCheck]::Run()
