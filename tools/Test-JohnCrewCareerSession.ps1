$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class CrewCareerOracle {
 static int n;
 static void C(bool b,string msg){n++;if(!b)throw new Exception(msg+" assertion "+n);}
 static int W(byte[] s,int p){return s[p]|s[p+1]<<8;}
 static void W(byte[] s,int p,int v){s[p]=(byte)v;s[p+1]=(byte)(v>>8);}
 static int Ship(int fleet,int i){return 0x2e76+133*fleet+0x2b+9*i;}
 static byte[] Fixture(int fleet){
  var s=new byte[65536];for(int i=0;i<s.Length;i++)s[i]=(byte)(i*17+23);
  s[0x12e2]=(byte)fleet;s[0xcae]=0;s[0xcb0]=0x80;W(s,0x12ae,10000);W(s,0x12b0,0);W(s,0x6a80,1000);
  for(int i=0;i<10;i++){
   int ship=Ship(fleet,i);s[ship+8]=(byte)(i<2?0x10:0);s[ship+7]=(byte)i;W(s,ship,i==0?90:0);
   W(s,0x5892+22*i+0x12,100);s[0x52d4+30*i+0x1c]=(byte)(i==0?80:99);
  }
  return s;
 }
 static void Bounds(byte[] before,byte[] after,int fleet){
  for(int a=0;a<65536;a++){
   bool allowed=(a>=0x12ae&&a<=0x12b1)||a==0xcb0;
   for(int i=0;i<2;i++)allowed|=a==Ship(fleet,i)||a==Ship(fleet,i)+1||a==0x52d4+30*i+0x1c;
   C(allowed||before[a]==after[a],"DS untouched address "+a);
  }
 }
 static void Same(byte[] a,byte[] b){for(int i=0;i<65536;i++)C(a[i]==b[i],"identity bytes "+i);}
 public static int Run(){
  // All70 fleet mappings: no forced normal career, this is a byte fixture only.
  for(int fleet=0;fleet<70;fleet++){
   byte[] original=Fixture(fleet),saved=(byte[])original.Clone();
   var f=JohnCrewCareerSession.BeginHire(original,30,0,10);byte[] debit=f.State();
   C(W(debit,0x12ae)==9450&&debit[0xcb0]==0x80,"source debit550 before allocation");
   Bounds(saved,debit,fleet);Same(original,saved);
   original[0x12ae]=0;debit[0x12ae]=0;C(W(f.State(),0x12ae)==9450,"constructor+getter clones");
   f.CompleteShipSelection(0);C(f.Remaining==100&&f.QuantityMaximum==100,"pool existing90+hire10");
   C(f.CompleteQuantity(95),"allocate95");C(f.Stage==JohnCrewStage.HireDisplayWait&&f.Remaining==5,"display wait before next selection");
   C(f.State()[0x52d4+0x1c]==80&&f.State()[0xcb0]==0x80,"no premature weighting/daily flag");
   f.CompleteHireDisplayWait();f.CompleteShipSelection(-1);C(f.MessageId==0x23,"refund confirmation");
   var pending=f.State();f.CompleteYesNo(false);Same(pending,f.State());
   f.CompleteShipSelection(-1);f.CompleteYesNo(true);byte[] done=f.State();
   C(f.Stage==JohnCrewStage.Finished&&W(done,0x12ae)==9725,"partial refund5*55");
   C(W(done,Ship(fleet,0))==95&&done[0x52d4+0x1c]==78&&done[0xcb0]==0x81,"crew95 weighted78 flag01");
   C(done[0x52d4+30*2+0x1c]==99,"ineligible zero crew state preserved");Bounds(saved,done,fleet);
   bool caught=false;try{f.CompleteYesNo(true);}catch(InvalidOperationException){caught=true;}C(caught,"duplicate refund rejected");Same(done,f.State());
   caught=false;try{JohnCrewCareerSession.BeginHire(done,30,0,1);}catch(InvalidOperationException){caught=true;}C(caught,"daily flag disables further hire");
   // Adjust existing crew; rejection is byte-identical, acceptance needs no fee.
   f=JohnCrewCareerSession.BeginDistribution(saved);f.CompleteShipSelection(0);f.CompleteQuantity(50);
   C(f.MessageId==0x35a&&f.MessageArgument==40,"reduction confirmation40");f.CompleteYesNo(false);Same(saved,f.State());
   f.CompleteShipSelection(0);f.CompleteQuantity(0);f.CompleteYesNo(true);
   C(f.State()[0x52d4+0x1c]==80,"zero state deferred until exit");
   f.CompleteShipSelection(-1);done=f.State();C(W(done,Ship(fleet,0))==0&&done[0x52d4+0x1c]==0,"mode0 zero clears state");
   C(done[0xcb0]==0x80&&W(done,0x12ae)==10000&&done[0x52d4+60+0x1c]==99,"mode0 money+flag+invalidstate unchanged");Bounds(saved,done,fleet);
  }
  byte[] s=Fixture(0);var zero=JohnCrewCareerSession.BeginHire(s,30,0,0);C(zero.Stage==JohnCrewStage.Finished,"quantity0 skip owner");Same(s,zero.State());
  // No capacity/ship/money cannot start an invented successful hire.
  for(int test=0;test<3;test++){
   s=Fixture(0);if(test==0){s[Ship(0,0)+8]=0;s[Ship(0,1)+8]=0;}
   if(test==1){W(s,0x5892+0x12,90);W(s,0x5892+22+0x12,0);}
   if(test==2)W(s,0x12ae,9);
   byte[] before=(byte[])s.Clone();bool refused=false;try{JohnCrewCareerSession.BeginHire(s,30,0,1);}catch(InvalidOperationException){refused=true;}
   C(refused,"admission failure "+test);Same(before,s);
  }
  s=Fixture(0);bool range=false;try{JohnCrewCareerSession.BeginHire(s,30,0,31);}catch(ArgumentOutOfRangeException){range=true;}C(range,"supply rank0 max30 not31");
  return n;
 }
}
'@
$sources=@('Assets/Scripts/JohnCrewArithmetic.cs','Assets/Scripts/JohnCrewFlow.cs','Assets/Scripts/JohnCrewCareerSession.cs') | ForEach-Object {[IO.File]::ReadAllText($_).Replace('using System;','')}
Add-Type -TypeDefinition ($oracle+"`n"+($sources -join "`n"))
$count=[CrewCareerOracle]::Run()
Write-Output "PASS CrewCareer $count assertions/all70fleetmappings/65536DSbounds+clones/debit10000to9450/partialrefund9725/crew90to95state78/CB0OR01/invalidshipspreserved/mode0Noidentical+zerostateatExit/dailyadmission/duplicateRefundrefusal; DS fixture NOT normalPlayer hire UI"
