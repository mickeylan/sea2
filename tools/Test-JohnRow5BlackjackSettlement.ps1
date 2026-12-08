$ErrorActionPreference='Stop'
$source='using System;'+[regex]::Replace([IO.File]::ReadAllText('Assets/Scripts/JohnRow5BlackjackSettlement.cs'),'(?m)^using [^;]+;\r?\n','')
$source+=@'
public static class BlackjackSettlementCheck {
 static long count;static void C(bool b,string s){count++;if(!b)throw new Exception(s);}
 static void Fixture(int[] raw,int ps,int pc,int ds,int last,int msg,int w,int l){byte[] d=new byte[24];for(int i=0;i<raw.Length;i++)d[i]=(byte)raw[i];byte[] before=(byte[])d.Clone();var o=new Sea2.Prototype.JohnRow5BlackjackSettlement(d,ps,pc,ds,last,10,970);C(o.Message==msg&&o.WinFactor==w&&o.LossFactor==l,"source special fixture "+msg.ToString("X"));C(o.Money==970+10*(w-l),"special settlement LOW32");for(int i=0;i<d.Length;i++)C(d[i]==before[i],"input locals cloned");}
 public static string Run(){
 Fixture(new[]{0,8,10},21,2,18,3,0x3c6,6,0);Fixture(new[]{10,8,0},21,2,18,3,0x3c6,6,0);Fixture(new[]{13,8,23},21,2,18,3,0x3c7,3,0);Fixture(new[]{1,8,9},21,2,18,3,0x3c8,2,0);
 Fixture(new[]{6,1,19,32},21,3,18,4,0x3c9,4,0);Fixture(new[]{5,1,6,7},21,3,18,4,0x3ca,4,0);Fixture(new[]{5,1,9,3},21,3,18,4,0x3c8,2,0);Fixture(new[]{5,1,9,3},19,5,18,6,0x3cb,4,0);
 Fixture(new[]{3,0,4,10},18,2,21,3,0x3cc,0,4);Fixture(new[]{3,13,4,23},18,2,21,3,0x3cd,0,1);Fixture(new[]{3,1,4,9},18,2,21,3,0x3ce,0,0);
 Fixture(new[]{3,6,4,19,32},18,2,21,4,0x3cf,0,2);Fixture(new[]{3,5,4,6,7},18,2,21,4,0x3d0,0,2);Fixture(new[]{3,5,4,2,9},18,2,21,4,0x3ce,0,0);Fixture(new[]{3,5,4,2,9},18,2,19,6,0x3d1,0,2);
 for(int ps=0;ps<=21;ps++)for(int ds=0;ds<=21;ds++)for(int pc=2;pc<=7;pc++)for(int dc=2;dc<=6;dc++){
 if(ps==21||ds==21)continue;byte[] d=new byte[24];int w=ps>ds?(pc>=5?4:2):0,l=ps>ds?0:(dc>=5&&ds!=0?2:0),msg=ps>ds?(pc>=5?0x3cb:0x3c8):(dc>=5&&ds!=0?0x3d1:0x3ce);
 foreach(int cash in new[]{0,1,9,10,19,20,970,int.MaxValue,int.MinValue})foreach(int stake in new[]{10,200,500,int.MaxValue}){var o=new Sea2.Prototype.JohnRow5BlackjackSettlement(d,ps,pc,ds,pc+dc-1,stake,cash);int product=(int)((long)stake*l),expected=cash==0&&l!=0||product>cash?0:(int)((long)cash+(long)stake*(w-l));C(o.Message==msg&&o.WinFactor==w&&o.LossFactor==l&&o.Money==expected,"all ordinary score/count signedwrapped wallet independent long truncation");}
 }
 byte[] mutation=new byte[24];mutation[0]=5;mutation[2]=9;mutation[3]=3;var mutated=new Sea2.Prototype.JohnRow5BlackjackSettlement(mutation,21,3,18,4,10,970);C(mutated.Deck[1]==4&&mutated.Deck[2]==5&&mutated.Deck[3]==9,"sort then firstfailed consecutive increment preserved");
 return "PASS source0397 15 special result fixtures/all ordinary scores-counts/LOW32 signed money/ordinaryties-L0-specialadditional-loss-only/mutated-local sort and increments/"+count+" assertions; synthetic NOT Player or full round";
 }
}
'@
Add-Type -TypeDefinition $source
[BlackjackSettlementCheck]::Run()
