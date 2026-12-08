$ErrorActionPreference='Stop'
# Pure mapped-owner fixture: no original assets, cache, saves, Player or RNG.
$oracle=@'
using System;
using Sea2.Prototype;
public static class CrewFlowOracle {
 static int n;
 static void Check(bool v,string message){n++;if(!v)throw new Exception("CrewFlow assertion "+n+": "+message);}
 static bool[] AllValid(){var v=new bool[10];for(int i=0;i<10;i++)v[i]=true;return v;}
 static JohnCrewSnapshot Owner(ushort old,ushort cap,byte state,uint money,byte cb0){
  var c=new ushort[10];var k=new ushort[10];var s=new byte[10];
  for(int i=0;i<10;i++){k[i]=100;s[i]=(byte)(10+i);}
  c[0]=old;k[0]=cap;s[0]=state;return new JohnCrewSnapshot(c,k,s,money,cb0,AllValid());
 }
 static void Stage(JohnCrewFlow f,JohnCrewStage expected){Check(f.Stage==expected,"stage expected "+expected+", actual "+f.Stage);}
 static void Same(JohnCrewSnapshot a,JohnCrewSnapshot b){
  Check(a.Money==b.Money&&a.Cb0==b.Cb0,"money/CB0 unchanged");
  var ac=a.Crew();var bc=b.Crew();var ak=a.Capacity();var bk=b.Capacity();var ast=a.State();var bst=b.State();
  for(int i=0;i<10;i++)Check(ac[i]==bc[i]&&ak[i]==bk[i]&&ast[i]==bst[i],"slot unchanged "+i);
 }
 static void ThrowsStage(Action action){bool caught=false;try{action();}catch(InvalidOperationException){caught=true;}Check(caught,"out-of-order call rejected");}
 static void ChooseWrite(JohnCrewFlow f,int ship,int qty){
  Stage(f,JohnCrewStage.ShipSelection);f.CompleteShipSelection(ship);Stage(f,JohnCrewStage.Quantity);
  Check(f.QuantityStart==0,"592A starts zero");Check(f.CompleteQuantity(qty),"quantity accepted");
 }
 public static int Run(){
  // Constructor and getter clones cover every owned field, not just one crew word.
  var c=new ushort[10];var k=new ushort[10];var s=new byte[10];
  for(int i=0;i<10;i++){c[i]=(ushort)i;k[i]=(ushort)(100+i);s[i]=(byte)(80+i);}
  var owner=new JohnCrewSnapshot(c,k,s,1000,0xa5,AllValid());
  for(int i=0;i<10;i++){c[i]=999;k[i]=999;s[i]=255;}
  var cc=owner.Crew();var kk=owner.Capacity();var ss=owner.State();
  for(int i=0;i<10;i++){Check(cc[i]==i&&kk[i]==100+i&&ss[i]==80+i,"constructor clone");cc[i]=999;kk[i]=999;ss[i]=255;}
  for(int i=0;i<10;i++)Check(owner.Crew()[i]==i&&owner.Capacity()[i]==100+i&&owner.State()[i]==80+i,"getter clone");
  // Quantity zero bypasses 257D6 altogether, retaining owner identity and flags.
  var f=JohnCrewFlow.BeginHire(owner,0,1000);Stage(f,JohnCrewStage.Finished);
  Check(!f.Entered&&f.Initial==0&&f.Remaining==0&&Object.ReferenceEquals(f.Snapshot,owner),"zero no entry or publication");
  ThrowsStage(delegate{f.CompleteShipSelection(0);});

  // Ship -> 592A -> crew write -> display/wait -> zero-pool exit; no early weighting.
  owner=Owner(90,100,80,1000,0xa5);f=JohnCrewFlow.BeginHire(owner,10,1000);
  Check(f.Entered&&f.Initial==10&&f.Remaining==10,"initial=remaining=hireCount");
  Stage(f,JohnCrewStage.ShipSelection);ThrowsStage(delegate{f.CompleteQuantity(100);});
  f.CompleteShipSelection(0);Stage(f,JohnCrewStage.Quantity);
  Check(f.Remaining==100&&f.QuantityMaximum==100&&f.QuantityStart==0,"hire adds old crew before min");
  Check(!f.CompleteQuantity(101)&&!f.CompleteQuantity(-1)&&f.RangeRestarts==2,"range restarts");
  Check(Object.ReferenceEquals(f.Snapshot,owner)&&f.Remaining==100,"range rejection no writes");
  Check(f.CompleteQuantity(100),"hire accepted");Stage(f,JohnCrewStage.HireDisplayWait);
  Check(f.Snapshot.Crew()[0]==100&&f.Remaining==0&&f.Snapshot.State()[0]==80,"crew written but state deferred");
  Check(f.Snapshot.Money==1000&&f.Snapshot.Cb0==0xa5,"no early refund/CB0");
  ThrowsStage(delegate{f.CompleteShipSelection(-1);});ThrowsStage(delegate{f.CompleteYesNo(true);});
  f.CompleteHireDisplayWait();Stage(f,JohnCrewStage.Finished);
  Check(f.Snapshot.State()[0]==78&&f.Snapshot.Cb0==0xa5&&f.Snapshot.Money==1000,"weighted state + bit1 + no refund");
  Check(owner.Crew()[0]==90&&owner.State()[0]==80&&owner.Cb0==0xa5,"prior owner unchanged");
  for(int i=1;i<10;i++)Check(f.Snapshot.Crew()[i]==owner.Crew()[i]&&f.Snapshot.State()[i]==owner.State()[i]&&f.Snapshot.Capacity()[i]==owner.Capacity()[i],"other ship untouched");
  var done=f.Snapshot;ThrowsStage(delegate{f.CompleteHireDisplayWait();});Check(Object.ReferenceEquals(done,f.Snapshot),"finish cannot repeat");

  // Partial use, cancellation No and reselection use the CURRENT crew in pool.
  owner=Owner(90,100,80,1000,0x80);f=JohnCrewFlow.BeginHire(owner,10,1000);
  ChooseWrite(f,0,95);Stage(f,JohnCrewStage.HireDisplayWait);Check(f.Remaining==5,"partial remaining");
  f.CompleteHireDisplayWait();ChooseWrite(f,1,3);Check(f.Remaining==2,"second ship uses pool");
  f.CompleteHireDisplayWait();var before=f.Snapshot;
  f.CompleteShipSelection(-1);Stage(f,JohnCrewStage.CancelConfirmation);Check(f.MessageId==0x23,"cancel MSG23 YesNo");
  f.CompleteYesNo(false);Stage(f,JohnCrewStage.ShipSelection);
  Check(Object.ReferenceEquals(before,f.Snapshot)&&f.Remaining==2,"cancel No preserves owner/pool");
  f.CompleteShipSelection(1);Check(f.Remaining==5&&f.QuantityMaximum==5,"reselect adds current crew3 not entry0");
  Check(f.CompleteQuantity(4),"reselection quantity");Stage(f,JohnCrewStage.HireDisplayWait);
  f.CompleteHireDisplayWait();f.CompleteShipSelection(-1);f.CompleteYesNo(true);Stage(f,JohnCrewStage.Finished);
  Check(f.Remaining==1&&f.Snapshot.Money==1055&&f.Snapshot.State()[1]==60&&f.Snapshot.Cb0==0x81,"partial refund + entry-zero state");
  Check(owner.Crew()[0]==90&&owner.Crew()[1]==0&&owner.Money==1000,"entry owner immutable");

  // Final state uses entry baseline, NOT repeated rounded intermediate weighting.
  owner=Owner(2,100,80,1000,0);f=JohnCrewFlow.BeginHire(owner,2,1000);
  ChooseWrite(f,0,3);f.CompleteHireDisplayWait();ChooseWrite(f,0,4);
  Check(f.Snapshot.State()[0]==80,"weighting still deferred on revisit");f.CompleteHireDisplayWait();
  Check(f.Snapshot.State()[0]==70,"entry baseline (80*2+60*2)/4, not sequential69");

  // Hire allows reductions without MSG35A; remaining>initial refunds only initial.
  owner=Owner(90,100,80,1000,0x40);f=JohnCrewFlow.BeginHire(owner,10,1000);
  ChooseWrite(f,0,80);Stage(f,JohnCrewStage.HireDisplayWait);Check(f.Remaining==20,"hire reduction returns crew to pool");
  f.CompleteHireDisplayWait();f.CompleteShipSelection(-1);f.CompleteYesNo(true);
  Check(f.Snapshot.Money==1550&&f.Snapshot.State()[0]==80&&f.Snapshot.Cb0==0x41,"min(initial,remaining), reduced state unchanged");
  owner=Owner(90,100,80,1000,0);f=JohnCrewFlow.BeginHire(owner,1,1000);
  ChooseWrite(f,0,90);f.CompleteHireDisplayWait();f.CompleteShipSelection(-1);f.CompleteYesNo(true);
  Check(f.Snapshot.State()[0]==80&&f.Snapshot.Money==1055,"unchanged hiring state");

  // Immediate hire cancellation still needs Yes; No permits another cancel.
  owner=Owner(0,100,80,1000,0);f=JohnCrewFlow.BeginHire(owner,10,1000);
  f.CompleteShipSelection(-1);f.CompleteYesNo(false);Stage(f,JohnCrewStage.ShipSelection);
  Check(Object.ReferenceEquals(owner,f.Snapshot)&&f.Remaining==10,"immediate cancel No unchanged");
  f.CompleteShipSelection(-1);f.CompleteYesNo(true);Check(f.Snapshot.Money==1550&&f.Snapshot.Cb0==1,"cancel Yes full refund and bit1");
  owner=Owner(0,100,80,599999999,0);f=JohnCrewFlow.BeginHire(owner,10,1000);
  f.CompleteShipSelection(-1);f.CompleteYesNo(true);Check(f.Snapshot.Money==600000000,"refund capped600M");

  // Mode0 cancel direct; zero-crew states clear only on END; money/CB0 unchanged.
  owner=Owner(90,100,80,1000,0x41);f=JohnCrewFlow.BeginDistribution(owner);
  f.CompleteShipSelection(-1);Stage(f,JohnCrewStage.Finished);
  Check(f.Snapshot.Money==1000&&f.Snapshot.Cb0==0x41&&f.Snapshot.State()[0]==80,"mode0 no hire effects");
  for(int i=1;i<10;i++)Check(f.Snapshot.State()[i]==0,"mode0 clears zero crew states at exit");
  Check(owner.State()[1]==11,"mode0 exit clones old owner");

  // Mode0 different crew -> MSG35A(old-new), No returns without any owner writes.
  f=JohnCrewFlow.BeginDistribution(owner);f.CompleteShipSelection(0);
  Check(f.Remaining==90&&f.QuantityMaximum==90,"mode0 pool/max from old crew only");
  Check(f.CompleteQuantity(70),"mode0 proposes reduction");Stage(f,JohnCrewStage.ReductionConfirmation);
  Check(f.MessageId==0x35a&&f.MessageArgument==20,"MSG35A delta old-new");
  Check(Object.ReferenceEquals(owner,f.Snapshot)&&f.Remaining==90,"no write before Yes");
  f.CompleteYesNo(false);Stage(f,JohnCrewStage.ShipSelection);
  Check(Object.ReferenceEquals(owner,f.Snapshot)&&f.Remaining==90,"reduction No unchanged owner/pool");Same(owner,f.Snapshot);
  f.CompleteShipSelection(0);Check(f.QuantityStart==0&&f.QuantityMaximum==90,"No reselect starts fresh0");
  Check(f.CompleteQuantity(70),"mode0 second proposal");f.CompleteYesNo(true);Stage(f,JohnCrewStage.ShipSelection);
  Check(f.Snapshot.Crew()[0]==70&&f.Remaining==20&&f.Snapshot.State()[0]==80,"Yes writes crew but no weighting");
  f.CompleteShipSelection(-1);Check(f.Snapshot.State()[0]==80&&f.Snapshot.Money==1000&&f.Snapshot.Cb0==0x41,"nonzero mode0 state preserved");

  // Mode0 unchanged skips YesNo; zero reduction clears state only at finish.
  f=JohnCrewFlow.BeginDistribution(owner);ChooseWrite(f,0,90);Stage(f,JohnCrewStage.ShipSelection);
  Check(f.Remaining==0&&f.Snapshot.State()[0]==80,"equal crew no confirmation");
  ChooseWrite(f,0,0);Stage(f,JohnCrewStage.ReductionConfirmation);Check(f.MessageArgument==90,"zero reduction delta");
  f.CompleteYesNo(true);Check(f.Snapshot.Crew()[0]==0&&f.Snapshot.State()[0]==80&&f.Remaining==90,"zero crew state pending exit");
  f.CompleteShipSelection(-1);Check(f.Snapshot.State()[0]==0&&owner.Crew()[0]==90&&owner.State()[0]==80,"zero state final + old owner intact");

  // Every U16 bound: unsigned minimum first, signed16 parameter to 592A next.
  for(int raw=0;raw<65536;raw++){
   owner=Owner((ushort)raw,(ushort)raw,80,1000,0);f=JohnCrewFlow.BeginDistribution(owner);
   f.CompleteShipSelection(0);int signed=raw<32768?raw:raw-65536;
   Check(f.QuantityMaximum==signed&&f.QuantityStart==0&&f.Remaining==raw,"all U16 bounds sign extension");
   if(raw>=32768){Check(!f.CompleteQuantity(0)&&f.RangeRestarts==1&&Object.ReferenceEquals(owner,f.Snapshot),"negative maximum not normalized");}
  }
  owner=Owner(65535,65535,80,1000,0);f=JohnCrewFlow.BeginHire(owner,2,0);f.CompleteShipSelection(0);
  Check(f.Remaining==1&&f.QuantityMaximum==1,"hire addition wraps WORD before minimum");
  owner=Owner(10,5,80,1000,0);f=JohnCrewFlow.BeginHire(owner,10,0);f.CompleteShipSelection(0);
  Check(f.Remaining==20&&f.QuantityMaximum==5,"hire capacity min");
  f=JohnCrewFlow.BeginDistribution(owner);f.CompleteShipSelection(0);Check(f.QuantityMaximum==5&&f.Remaining==10,"mode0 capacity min");

  // Negative LOW16 refund is explicitly unsupported, never partially published.
  owner=Owner(0,100,80,1000,0);f=JohnCrewFlow.BeginHire(owner,10,65535);f.CompleteShipSelection(-1);
  bool caught=false;try{f.CompleteYesNo(true);}catch(NotSupportedException){caught=true;}
  Check(caught&&Object.ReferenceEquals(owner,f.Snapshot)&&f.Remaining==10,"negative refund refused atomically");Stage(f,JohnCrewStage.CancelConfirmation);
  f.CompleteYesNo(false);Stage(f,JohnCrewStage.ShipSelection);
  caught=false;try{Owner(0,100,80,600000001,0);}catch(NotSupportedException){caught=true;}Check(caught,"invalid initial money refused");
  owner=Owner(32768,65535,80,1000,0);f=JohnCrewFlow.BeginHire(owner,1,0);f.CompleteShipSelection(-1);
  f.CompleteYesNo(true);Check(f.Stage==JohnCrewStage.Finished&&f.Snapshot.State()[0]==80&&f.Snapshot.Money==1005,"equal signed negative crew skips weighting, cancellation still finishes");
  // Signed increase -1 -> 1 is still unsupported, unlike unchanged high words.
  owner=Owner(65535,65535,80,1000,0);f=JohnCrewFlow.BeginHire(owner,2,0);
  ChooseWrite(f,0,1);var written=f.Snapshot;
  caught=false;try{f.CompleteHireDisplayWait();}catch(NotSupportedException){caught=true;}
  Check(caught&&Object.ReferenceEquals(written,f.Snapshot)&&f.Stage==JohnCrewStage.HireDisplayWait,"unclosed signed increase refuses without final publication");
  // Source CB0 OR01 means mask1, NOT the bit-index interpretation mask2.
  for(int cb=0;cb<256;cb++){
   owner=Owner(0,100,80,1000,(byte)cb);f=JohnCrewFlow.BeginHire(owner,1,1000);
   f.CompleteShipSelection(-1);f.CompleteYesNo(true);
   Check(f.Snapshot.Cb0==(cb|1),"all CB0 preserve other seven bits");
  }
  // Ineligible slots are preserved, excluded from state finalization and selection.
  var valid=AllValid();valid[1]=false;c=new ushort[10];k=new ushort[10];s=new byte[10];s[1]=99;
  owner=new JohnCrewSnapshot(c,k,s,1000,0,valid);valid[1]=true;
  var exported=owner.Valid();exported[1]=true;Check(!owner.Valid()[1],"eligibility constructor/getter clones");
  f=JohnCrewFlow.BeginDistribution(owner);caught=false;
  try{f.CompleteShipSelection(1);}catch(InvalidOperationException){caught=true;}
  Check(caught&&Object.ReferenceEquals(owner,f.Snapshot)&&f.Stage==JohnCrewStage.ShipSelection,"invalid ship selection refuses before mutation");
  f.CompleteShipSelection(-1);Check(f.Snapshot.State()[1]==99&&!f.Snapshot.Valid()[1],"invalid zero crew state preserved at finish");
  return n;
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnCrewArithmetic.cs').Replace('using System;','')
$flow=[IO.File]::ReadAllText('Assets/Scripts/JohnCrewFlow.cs').Replace('using System;','')
Add-Type -TypeDefinition ($oracle+"`n"+$source+"`n"+$flow)
$count=[CrewFlowOracle]::Run()
Write-Output "PASS CrewFlow $count assertions/orderedstates+displaywait/refunds+600M/cancelNo+reductionNo-identity/entry-weighting/all65536signedbounds/ownerclones; mapped core ONLY, original MSG+ship UI and normal Player hire NOT connected"
