$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class Facility1ServiceOracle {
 static int n;static void C(bool v,string m){n++;if(!v)throw new Exception(m+" #"+n);}
 static void Set(byte[] s,uint v){for(int i=0;i<4;i++)s[0x12ae+i]=(byte)(v>>(8*i));}
 static uint Money(byte[] s){return (uint)s[0x12ae]|(uint)s[0x12af]<<8|(uint)s[0x12b0]<<16|(uint)s[0x12b1]<<24;}
 static byte[] Fixture(uint money){var s=new byte[65536];for(int i=0;i<s.Length;i++)s[i]=(byte)(i*19+31);Set(s,money);return s;}
 static void Same(byte[] a,byte[] b){for(int i=0;i<65536;i++)C(a[i]==b[i],"byte identity "+i);}
 static void Reject(Action a){bool caught=false;try{a();}catch(InvalidOperationException){caught=true;}C(caught,"phase rejects replay");}
 public static int Run(){
  bool rejected=false;try{new JohnFacility1ServiceFlow(Fixture(100),0,0);}catch(InvalidOperationException){rejected=true;}C(rejected,"AEEE0 disabled");
  for(int flags=0;flags<256;flags++){
   byte[] s=Fixture(100);var f=new JohnFacility1ServiceFlow(s,0x5c18,(byte)flags);int first=(flags&16)==0?0:2;
   C(f.Count==4-first,"identity compresses count");for(int i=0;i<f.Count;i++)C(f.OriginalCode(i)==first+i,"compressed mapping");
   C(f.Stage==JohnFacility1ServiceStage.EntryMessage92,"message before charge");Same(s,f.State());
   var copy=f.State();copy[0]=0;C(f.State()[0]==s[0],"getter clone");
   f.CompleteEntryWait(s);C(Money(f.State())==90,"single entry fee10");
   Reject(delegate{f.CompleteEntryWait(s);});
   for(int pass=0;pass<3;pass++)for(int row=0;row<f.Count;row++){
    int code=first+row;f.Select(row);C(f.SelectedCode==code,"dispatch original index");
    if(code!=1){C(f.Stage==JohnFacility1ServiceStage.RecordDisplay,"record display for not1");f.CompleteRecordDisplay(f.State());}
    C(f.Stage==JohnFacility1ServiceStage.Callback,"callback ownership");
    int[] addresses={0x26941,0x26a64,0x26ece,0x272c5};C(f.CallbackAddress==addresses[code],"far table");
    var after=f.State();after[0x200]=(byte)(after[0x200]+1);f.CompleteCallback(after);
    if(code!=1){C(f.Stage==JohnFacility1ServiceStage.Cleanup796D,"not1 cleanup");f.CompleteCleanup(f.State());}
    C(f.Stage==JohnFacility1ServiceStage.Selection&&Money(f.State())==90,"loop no second charge");
    C(f.State()[0x200]==after[0x200],"downstream writes preserved");
   }
   byte[] paid=f.State();f.Select(255);C(f.Stage==JohnFacility1ServiceStage.Finished,"cancel closes");Same(paid,f.State());
   Reject(delegate{f.Select(0);});
  }
  // Exhaust lowword and boundary highwords: signed high plus unsigned low admission.
  foreach(int high in new int[]{0,1,32767,32768,65535})for(int low=0;low<65536;low++){
   uint money=((uint)high<<16)|(uint)low;var s=new byte[65536];Set(s,money);
   var f=new JohnFacility1ServiceFlow(s,1,0);f.CompleteEntryWait(s);
   bool enough=high<32768&&(high!=0||low>=10);
   C(f.Stage==(enough?JohnFacility1ServiceStage.Selection:JohnFacility1ServiceStage.InsufficientMessage93),"signed high/unsigned low predicate");
   C(Money(f.State())==(enough?money-10:money),"SUB/SBB money");
  }
  {var s=Fixture(9);var f=new JohnFacility1ServiceFlow(s,1,0);f.CompleteEntryWait(s);Same(s,f.State());f.CompleteInsufficientWait(s);C(f.Stage==JohnFacility1ServiceStage.Cleanup796D,"insufficient wait then796D");f.CompleteCleanup(s);C(f.Stage==JohnFacility1ServiceStage.Finished,"insufficient exit");Same(s,f.State());}
  // Entry wait can change money before the affordability read; no frozen pre-wait cash.
  {var s=Fixture(0);var f=new JohnFacility1ServiceFlow(s,1,0);Set(s,65536);s[0x201]=13;f.CompleteEntryWait(s);var after=f.State();C(Money(after)==65526&&after[0x201]==13,"postwait owner + borrow");for(int i=0;i<65536;i++)C((i>=0x12ae&&i<=0x12b1)||s[i]==after[i],"entry fee only writes4cashbytes");Set(s,0);C(Money(f.State())==65526,"returned state cloned");}
  // A single paid entrance -> actual gift -> appointment -> cancel, same DS owner.
  {var s=Fixture(100);const int p=0x6000;s[0xd5e]=0;s[0xd5f]=0;s[p+18]=48;s[p+15]=80;s[p+16]=255;s[p+17]=255;
   for(int i=0;i<20;i++)s[0x2e57+i]=255;s[0x2e57]=7;
   var f=new JohnFacility1ServiceFlow(s,p,0);f.CompleteEntryWait(s);f.Select(1);
   var g=f.BeginGift(delegate(int id){var item=new byte[20];item[18]=3;item[19]=10;return item;});
   Reject(delegate{f.FinishGift();});g.Select(0);g.CompleteItemDisplay(g.State());g.Confirm(true);g.CompleteResponse();g.CompleteExtraWait(g.State());g.CompleteCommonWait(g.State());f.FinishGift();
   C(f.Stage==JohnFacility1ServiceStage.Selection&&f.State()[p+15]==86&&f.State()[0x2e57]==255&&Money(f.State())==90,"gift actual writeback to paid menu owner");
   f.Select(2);f.CompleteRecordDisplay(f.State());var a=f.BeginAppointment(16);a.CompletePrompt();a.SelectCategory(6);a.CompleteDetailPrompt();a.SelectDetail(2,delegate(int b){return 0;});a.CompleteMessage();f.FinishAppointment();
   C(f.Stage==JohnFacility1ServiceStage.Cleanup796D,"appointment follows callback cleanup");f.CompleteCleanup(f.State());
   C(f.State()[p+16]==0x26&&f.State()[p+17]==0&&f.State()[p+15]==86&&Money(f.State())==90,"appointment retains gift and singlefee");
   f.Select(3);f.CompleteRecordDisplay(f.State());var info=f.BeginInformation();info.CompleteEntry(info.State());info.Select(1);
   var hint=info.BeginHint(delegate(int b){return 49;});hint.CompleteWait(hint.State());info.FinishHint();info.Select(255);f.FinishInformation();f.CompleteCleanup(f.State());
   C(f.State()[p+15]==90&&f.State()[p+16]==0x26&&Money(f.State())==90,"third business relationhint preserves inventory appointment and singlefee");
   // Adopt actual display return before starting callback0, same entrance owner.
   f.Select(0);s=f.State();for(int i=0;i<90;i++)s[0x7f8c+7*i+6]=0;s[0x7f92]=32;s[0x7f91]=20;
   f.CompleteRecordDisplay(s);var service=f.BeginServiceGift();Reject(delegate{f.FinishServiceGift();});
   service.Select(0);service.CompleteDisplay(service.State());service.CompleteMessage(service.State());service.CompleteMessage(service.State());service.CompleteWait(service.State());f.FinishServiceGift();
   C(f.Stage==JohnFacility1ServiceStage.Cleanup796D,"callback0 owns outer cleanup");f.CompleteCleanup(f.State());
   C(f.State()[p+15]==96&&Money(f.State())==90&&f.State()[0x2e57]==255,"fourth business gain6 no consumption no recharge");Reject(delegate{f.FinishServiceGift();});
   f.Select(255);C(Money(f.State())==90,"cancel after four businesses no refund no recharge");
  }
  return n;
 }
}
'@
$paths=@('Assets/Scripts/JohnFacility1ServiceGift.cs','Assets/Scripts/JohnFacility1Gift.cs','Assets/Scripts/JohnFacility1Appointment.cs','Assets/Scripts/JohnFacility1RelationHint.cs','Assets/Scripts/JohnFacility1InformationMenu.cs','Assets/Scripts/JohnFacility1ServiceFlow.cs')
$source=($paths | ForEach-Object {[IO.File]::ReadAllText($_).Replace('using System;','').Replace('using System.Collections.Generic;','')}) -join "`n"
$oracle=$oracle.Replace('using System;','using System; using System.Collections.Generic;')
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[Facility1ServiceOracle]::Run()
Write-Output "PASS Facility1ServiceFlow $count assertions/all256identitymaps/signedmoneyhigh+all65536low/SUB-SBB/entryMSG92beforecharge10/3callbackloopsNOrecharge/cancelNOrefund/code1NOdisplayNO796D/callbackwrites+clones/all65536writebounds; control-flow fixture NOT originalmenu/subbusiness/normalPlayer"
