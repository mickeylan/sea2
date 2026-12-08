$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class GiftOracle {
 static int n;const int P=0x6000;
 static void C(bool v){n++;if(!v)throw new Exception("Gift assertion "+n);}
 static byte[] State(int type,int relation){var s=new byte[65536];for(int i=0;i<20;i++)s[0x2e57+i]=255;s[0x2e57]=7;s[0x2e58]=7;s[P+18]=(byte)(type<<4);s[P+15]=(byte)relation;return s;}
 static byte[] Item(int category,int value){var i=new byte[20];i[19]=(byte)category;i[18]=(byte)value;return i;}
 static void Same(byte[] a,byte[] b){for(int i=0;i<65536;i++)C(a[i]==b[i]);}
 public static int Run(){
  for(int type=0;type<4;type++)foreach(int category in new int[]{10,11})for(int value=0;value<256;value++)foreach(int old in new int[]{0,79,80,99,100}){
   var s=State(type,old);var f=new JohnFacility1Gift(s,P,delegate(int id){return Item(category,value);});C(f.Count==2&&f.Item(0)==7&&f.Item(1)==7);
   f.Select(1);f.CompleteItemDisplay(f.State());f.Confirm(false);C(f.Stage==JohnGiftDsStage.Selection&&f.Count==2);C(f.State()[0x2e57]==7&&f.State()[P+15]==old);
   f.Select(1);f.CompleteItemDisplay(f.State());f.Confirm(true);bool match=type==3||(type==0&&category==10)||(type==1&&category==11);
   C(f.MatchMessage==(match?(type==0?0x142:type==1?0x143:0x144):0));C(f.State()[P+15]==old&&f.State()[0x2e57]==7);
   f.CompleteResponse();if(match&&old>=80){C(f.Stage==JohnGiftDsStage.ExtraWait);f.CompleteExtraWait(f.State());}
   C(f.Stage==JohnGiftDsStage.CommonWait);f.CompleteCommonWait(f.State());var done=f.State();
   C(done[P+15]==Math.Min(100,old+Math.Min(value,10)*(match?2:1)));C(done[0x2e57]==255&&done[0x2e58]==7);C(f.Stage==JohnGiftDsStage.Finished);
  }
  // Explicit full DS write boundary and input/return clone; money never touched.
  {var s=State(3,100);s[0x12ae]=77;var before=(byte[])s.Clone();var f=new JohnFacility1Gift(s,P,delegate(int id){return Item(10,0);});s[P+15]=0;C(f.State()[P+15]==100);f.Select(0);f.CompleteItemDisplay(f.State());f.Confirm(true);f.CompleteResponse();f.CompleteExtraWait(f.State());var returned=f.State();f.CompleteCommonWait(returned);var done=f.State();for(int a=0;a<65536;a++)C(a==0x2e57||done[a]==before[a]);C(done[0x2e57]==255&&done[0x12ae]==77);returned[P+15]=0;C(f.State()[P+15]==100);bool caught=false;try{f.CompleteCommonWait(returned);}catch(InvalidOperationException){caught=true;}C(caught);}
  // Category low nibble only, FF ignored; other items excluded, original order retained.
  {var s=State(0,0);s[0x2e57]=8;s[0x2e58]=7;s[0x2e59]=9;var f=new JohnFacility1Gift(s,P,delegate(int id){if(id==255)throw new Exception("FF lookup");return Item(id==8?0x1b:id==7?0x2a:9,1);});C(f.Count==2&&f.Item(0)==8&&f.Item(1)==7);var before=f.State();f.Select(65535);Same(before,f.State());}
  foreach(int bit in new int[]{0,1}){var s=State(0,0);s[P+18]=(byte)bit;var f=new JohnFacility1Gift(s,P,delegate(int id){return Item(1,1);});C(f.Count==0&&f.Stage==JohnGiftDsStage.EmptyWait&&f.EmptyMessage==(bit==1?0x14a:0x14b));f.CompleteEmptyWait(s);Same(s,f.State());}
  return n;
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnFacility1Gift.cs').Replace('using System;','').Replace('using System.Collections.Generic;','')
Add-Type -TypeDefinition ($oracle.Replace('using System;','using System; using System.Collections.Generic;')+"`n"+$source)
$count=[GiftOracle]::Run()
Write-Output "PASS Gift $count assertions/4types*2categories*256values*5relations/duplicatesretained/No-rechoose/Yes-firstmatchingconsumption/gain0+relation100consume/extraWaitonlymatched80/all65536DSbounds/clones/noextramoney; result ports NOT originalUI/normalPlayer"
