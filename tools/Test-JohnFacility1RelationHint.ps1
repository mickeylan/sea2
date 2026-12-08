$ErrorActionPreference='Stop'
$oracle=@'
using System;
using Sea2.Prototype;
public static class RelationHintOracle {
 static int n;const int P=0x6000;static void C(bool b){n++;if(!b)throw new Exception("RelationHint "+n);}
 public static int Run(){
  for(int type=0;type<4;type++)for(int relation=0;relation<256;relation++)for(int draw=0;draw<50;draw++){
   var s=new byte[65536];s[P+18]=(byte)(type<<4);s[P+15]=(byte)relation;int calls=0;
   var f=JohnFacility1RelationHint.Begin27224(s,P,delegate(int bound){C(bound==50);calls++;return draw;});
   bool success=draw<relation;C(calls==1);C(f.MessageId==(success?0x195+type:0x193));
   C(f.State()[P+15]==(success?Math.Min(100,relation+(type<2?2:4)):relation));C(s[P+15]==relation);
   f.CompleteWait(f.State());C(!f.Waiting);
  }
  for(int rel=0;rel<256;rel++)for(int arg=0;arg<256;arg++){
   var s=new byte[65536];s[P+15]=(byte)rel;s[P+13]=(byte)arg;
   var f=JohnFacility1RelationHint.Begin27299(s,P);C(f.MessageId==(rel>80?0x194:0x193));C(f.MessageArgument==arg);C(f.State()[P+15]==rel);
  }
  {var s=new byte[65536];for(int i=0;i<65536;i++)s[i]=(byte)(i*13);s[P+15]=50;s[P+18]=48;
   var f=JohnFacility1RelationHint.Begin27224(s,P,delegate(int b){return 49;});var after=f.State();for(int i=0;i<65536;i++)C(i==P+15||s[i]==after[i]);C(after[P+15]==54);
   after[123]=9;f.CompleteWait(after);after[123]=10;C(f.State()[123]==9);bool caught=false;try{f.CompleteWait(after);}catch(InvalidOperationException){caught=true;}C(caught);
  }
  return n;
 }
}
'@
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnFacility1RelationHint.cs').Replace('using System;','')
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[RelationHintOracle]::Run()
Write-Output "PASS RelationHint $count assertions/all4types*256relation*50draws/alwaysonerand50/relation50allpass/relation0allfail/strict80boundary/all256messageargs/DSbounds+waitclone; source result ports NOT originalmenu/normalPlayer"
