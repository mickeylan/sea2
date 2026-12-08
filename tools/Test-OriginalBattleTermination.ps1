$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalBattleTermination.cs')
$oracle=@'
using System;
using Sea2.Prototype;
public static class EndOracle {
 static int n;
 static void Check(bool b){n++;if(!b)throw new Exception("End assertion "+n);}
 public static int Run(){
  for(int flags=0;flags<256;flags++)for(int b=0;b<256;b++)foreach(ushort w in new ushort[]{0,1,65535})
   Check(OriginalBattleTermination.Active(w,(byte)b,(byte)flags)==(w>0&&b>0&&(flags/64%2)==0));
  for(int a=0;a<2;a++)for(int b=0;b<2;b++)for(int p=0;p<2;p++)for(int q=0;q<2;q++)for(int f=0;f<256;f++){
   int secondCalls=0;
   byte result=OriginalBattleTermination.Evaluate(0,()=>a!=0,()=>p!=0,()=>(byte)f,()=>{secondCalls++;return b!=0;},()=>q!=0,()=>(byte)f);
   int expected=0;if(a==0)expected=(p==0?4:5)-((f&64)!=0?2:0);else if(b==0)expected=(q==0?4:5)-((f&64)!=0?2:0);
   Check(result==expected);Check(secondCalls==(a==0?0:1));
  }
  for(int code=1;code<256;code++)Check(OriginalBattleTermination.Evaluate((byte)code,null,null,null,null,null,null)==code);
  var ds=new byte[65536];ds[0x97e1]=0x20;ds[0x97e9]=0x21;ds[0x2003]=0x30;ds[0x2103]=0x31;
  ds[0x3000]=1;ds[0x3002]=1;ds[0x3100]=1;ds[0x3102]=1;ds[0x97e4]=0x12;ds[0x97ec]=0x34;
  Check(OriginalBattleTermination.EvaluateDs(ds,0x12)==0);
  ds[0x3000]=0;Check(OriginalBattleTermination.EvaluateDs(ds,0x12)==5);
  ds[0x200c]=64;Check(OriginalBattleTermination.EvaluateDs(ds,0x12)==3);
  ds[0x200c]=0;Check(OriginalBattleTermination.EvaluateDs(ds,0x34)==4);
  ds[0x200c]=64;Check(OriginalBattleTermination.EvaluateDs(ds,0x34)==2);
  // Invalid second head must not be dereferenced if first is already inactive.
  ds[0x97e9]=0;Check(OriginalBattleTermination.EvaluateDs(ds,0x34)==2);
  ds[0x9bfb]=8;ds[0x97e1]=0;Check(OriginalBattleTermination.EvaluateDs(ds,0)==8);
  ds[0x9bfb]=0;bool refused=false;try{OriginalBattleTermination.EvaluateDs(ds,0);}catch(NotSupportedException){refused=true;}Check(refused);
  // Fresh valid pair: exact DS invariance, no mutation or synthetic result writes.
  ds=new byte[65536];ds[0x97e1]=0x20;ds[0x97e9]=0x21;ds[0x2003]=0x30;ds[0x2103]=0x31;ds[0x3000]=1;ds[0x3002]=1;ds[0x3100]=1;ds[0x3102]=1;
  var before=(byte[])ds.Clone();OriginalBattleTermination.EvaluateDs(ds,0);
  for(int i=0;i<65536;i++)Check(ds[i]==before[i]);
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source.Replace('using System;',''))
$count=[EndOracle]::Run()
Write-Output "PASS BattleTermination $count assertions/196608activepatterns/4096prioritypatterns/255existingcodes/lazysecondhead/2-3-4-5distinct/nullrefusal/65536DSunchanged; headcontract ONLY not wholebattle resultapplication"
