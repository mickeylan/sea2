$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class InformationMenuOracle {
 static int n;const int P=0x6000;static void C(bool v){n++;if(!v)throw new Exception("InformationMenu "+n);}
 public static int Run(){
  for(int mask=0;mask<65536;mask++)foreach(int flag in new int[]{0,1}){
   var s=new byte[65536];s[0xa14c]=(byte)mask;s[0xa14d]=(byte)(mask>>8);s[0xd5e]=(byte)flag;s[0xd5f]=1;
   var f=new JohnFacility1InformationMenu(s,P);f.CompleteEntry(s);C(f.DisabledMask==(flag==0?1:mask));C(f.Stage==JohnInformationStage.Selection);
  }
  {var s=new byte[65536];s[P+15]=50;s[P+18]=48;var f=new JohnFacility1InformationMenu(s,P);f.CompleteEntry(s);
   C(f.DisabledMask==1);bool caught=false;try{f.Select(0);}catch(InvalidOperationException){caught=true;}C(caught);
   f.Select(1);C(f.CallbackAddress==0x27224);int draws=0;var hint=f.BeginHint(delegate(int b){C(b==50);draws++;return 49;});
   C(hint.MessageId==0x198&&hint.State()[P+15]==54&&draws==1);hint.CompleteWait(hint.State());f.FinishHint();C(f.State()[P+15]==54&&f.Stage==JohnInformationStage.Selection);
   f.Select(2);C(f.CallbackAddress==0x27299);hint=f.BeginHint(delegate(int b){throw new Exception("27299 must not draw");});C(hint.MessageId==0x193);hint.CompleteWait(hint.State());f.FinishHint();
   // A callback updates story flags/mask; next iteration does not redisplay entry18E.
   f.Select(1);var returned=f.State();returned[0xd5e]=1;returned[0xd5f]=1;returned[0xa14c]=0;f.CompleteCallback(returned);
   f.Select(0);C(f.CallbackAddress==0x26f2f);f.CompleteCallback(f.State());f.Select(255);C(f.Stage==JohnInformationStage.Finished);
  }
  return n;
 }
}
'@
$source=(@('Assets/Scripts/JohnFacility1RelationHint.cs','Assets/Scripts/JohnFacility1InformationMenu.cs') | ForEach-Object {[IO.File]::ReadAllText($_).Replace('using System;','')}) -join "`n"
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[InformationMenuOracle]::Run()
Write-Output "PASS InformationMenu $count assertions/all65536mask-assignmentNOTor/storygates/no-rowdelete/3originalcallbacks/actualhintwriteback/loopwithoutentryrepeat/27299NOdraw; original rendering+26F2F pending NOT normalPlayer"
