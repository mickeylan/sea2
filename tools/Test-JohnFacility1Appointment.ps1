$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class AppointmentOracle {
 static int n;const int P=0x6000;
 static void C(bool v,string m){n++;if(!v)throw new Exception(m+" #"+n);}
 static byte[] S(byte relation,byte type,byte pending,byte wait){var s=new byte[65536];s[P+15]=relation;s[P+18]=type;s[P+16]=pending;s[P+17]=wait;return s;}
 static void Reject(Action a){bool caught=false;try{a();}catch(InvalidOperationException){caught=true;}C(caught,"wrongphase");}
 static void Same(byte[] a,byte[] b){for(int i=0;i<a.Length;i++)C(a[i]==b[i],"unchanged byte "+i);}
 public static int Run(){
  for(int rel=0;rel<256;rel++)foreach(int flag in new int[]{0,16})for(int type=0;type<256;type++){
   var f=new JohnFacility1Appointment(S((byte)rel,(byte)type,255,255),P,(byte)flag);
   bool ok=flag!=0||rel>=80/((type&1)+1);C(f.Stage==(ok?JohnAppointmentStage.Prompt:JohnAppointmentStage.Message),"relation admission >=80/40 or identity");C(f.MessageId==(ok?0x216:0x215),"entry message");
  }
  for(int pending=0;pending<255;pending++)for(int wait=0;wait<256;wait++){
   var f=new JohnFacility1Appointment(S(100,1,(byte)pending,(byte)wait),P,16);
   C(f.Stage==(wait==0?JohnAppointmentStage.ResultPending:JohnAppointmentStage.Message),"byte11 exactly0");C(f.MessageId==(wait==0?0x21a:0x219),"waiting vs result");
  }
  // All byte relations includes signed-negative numerators, every rand3, category/detail.
  for(int rel=0;rel<256;rel++)foreach(int flag in new int[]{0,16})for(int category=0;category<7;category++)for(int detail=0;detail<3;detail++)for(int r=0;r<3;r++){
   byte[] s=S((byte)rel,1,255,99);var f=new JohnFacility1Appointment(s,P,(byte)flag);
   // Flag0 low relations are not admitted; test only original admissible calls.
   if(flag==0&&rel<40)continue;
   f.CompletePrompt();f.SelectCategory(category);C(f.State()[P+16]==category&&f.WaitByte==99,"first write before second input");
   C(f.DetailMenu==(category==6?0x2d:0x2c)&&f.MessageId==0x217,"MENU2D only category6");f.CompleteDetailPrompt();
   int draws=0;f.SelectDetail(detail,delegate(int b){draws++;C(b==3,"only rand3");return r;});
   int numerator=110-rel,den=flag==0?5:85;int quotient=Math.Abs(numerator)/den;if(numerator<0)quotient=-quotient;int expected=(r+quotient+256)%256;
   C(draws==1&&f.WaitByte==expected&&f.State()[P+16]==(category|(detail<<4)),"exact wait formula and encoded selections");
   C(f.Stage==JohnAppointmentStage.Message&&f.MessageId==0x218,"wait0 still booking msg");
   f.CompleteMessage();C(f.Stage==JohnAppointmentStage.Finished,"return without immediate query");
  }
  foreach(int category in new int[]{0,6})foreach(int wait in new int[]{0,255}){
   byte[] s=S(100,0,255,(byte)wait);var f=new JohnFacility1Appointment(s,P,0);f.CompletePrompt();f.SelectCategory(255);Same(s,f.State());
   f=new JohnFacility1Appointment(s,P,0);f.CompletePrompt();f.SelectCategory(category);f.CompleteDetailPrompt();f.SelectDetail(255,null);Same(s,f.State());C(f.WaitByte==wait,"second cancel preserves11");
  }
  {byte[] s=S(80,0,0x26,0);s[0x200]=7;var f=new JohnFacility1Appointment(s,P,0);Reject(delegate{f.CompletePrompt();});s[0x200]=9;f.CompleteResult(s);var done=f.State();C(done[P+16]==255&&done[P+17]==255&&done[0x200]==9,"query consumes only after actual result owner");for(int i=0;i<65536;i++)C(i==P+16||i==P+17||done[i]==s[i],"result writes only two bytes");s[0x200]=0;C(f.State()[0x200]==9,"returned DS clone");Reject(delegate{f.CompleteResult(s);});}
  {byte[] s=S(80,0,255,99);var f=new JohnFacility1Appointment(s,P,16);f.CompletePrompt();f.SelectCategory(1);f.CompleteDetailPrompt();int draws=0;bool caught=false;try{f.SelectDetail(2,delegate(int b){draws++;throw new Exception("random provider");});}catch(Exception){caught=true;}C(caught&&f.Stage==JohnAppointmentStage.Drawing&&f.State()[P+16]==0x21,"source write precedes RNG fault");Reject(delegate{f.SelectDetail(2,delegate(int b){draws++;return 0;});});C(draws==1,"no random replay");}
  {byte[] s=S(80,0,255,99);var f=new JohnFacility1Appointment(s,P,0);s[P+15]=0;C(f.State()[P+15]==80,"constructor clone");var copy=f.State();copy[P+15]=0;C(f.State()[P+15]==80,"getter clone");}
  return n;
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnFacility1Appointment.cs').Replace('using System;','')
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[AppointmentOracle]::Run()
Write-Output "PASS Appointment $count assertions/allrelation-type-flags/allpending*wait/exact5vs85denominator/rand3-all/seven*threeencoding/twocancels/wait0NOinstantquery/onlyquerycompletionclears10+11/clones/providerfaultNOreplay; port state core NOT originalUI/26CB4projection/dailydecrement/normalPlayer"
