$ErrorActionPreference='Stop'
$source=Get-Content Assets/Scripts/JohnFacility1ServiceGift.cs -Raw
$oracle=@'
namespace Sea2.Prototype {
public static class ServiceGiftCheck {
 public static int Run() {
  int count=0;int[] messages={314,315,316,317,318,319,320,315};
  for(int type=0;type<4;type++)for(int value=0;value<256;value++)for(int group=0;group<8;group++)for(int initial=0;initial<2;initial++)for(int external=0;external<2;external++) {
   byte[] s=new byte[65536];s[0x4012]=(byte)(type*16);s[0x400f]=83;s[0xcb0]=(byte)(0x81+64*initial);
   s[0x7f8c+5]=(byte)value;s[0x7f8c+6]=(byte)(32+group);s[0x2e57]=17;s[0x12ae]=90;
   var g=new JohnFacility1ServiceGift(s,0x4000);g.Select(0);g.CompleteDisplay(g.State());
   if(g.MessageId!=313)throw new Exception("139 always first");count++;
   g.CompleteMessage(g.State());
   if(type>=2) {
    if(g.Stage!=JohnServiceGiftStage.DetailMessage||g.MessageId!=messages[group])throw new Exception("source conditional detail");count++;
    g.CompleteMessage(g.State());if((g.State()[0xcb0]&64)!=0)throw new Exception("clear occurs after detail");count++;
   } else if(g.Stage!=JohnServiceGiftStage.Wait490B||g.State()[0xcb0]!=s[0xcb0])throw new Exception("type0/1 must NOT clearCB0 or displaydetail");
   byte[] returned=g.State();if(external!=0)returned[0xcb0]|=64;
   returned[0x1234]=99;g.CompleteWait(returned);
   byte[] wanted=(byte[])returned.Clone();if((wanted[0xcb0]&64)==0){wanted[0x400f]=(byte)System.Math.Min(100,83+(value/10+1)*(type>=2?2:1));wanted[0xcb0]|=64;}
   byte[] actual=g.State();for(int i=0;i<65536;i++)if(actual[i]!=wanted[i])throw new Exception("source write bounds "+i);
   if(actual[0x2e57]!=17||actual[0x12ae]!=90||g.Stage!=JohnServiceGiftStage.Finished)throw new Exception("inventory/money/end");count++;
   bool refused=false;try{g.CompleteWait(returned);}catch(System.InvalidOperationException){refused=true;}if(!refused)throw new Exception("duplicate wait commit");count++;
  }
  for(int flags=0;flags<256;flags++) {
   byte[] s=new byte[65536];for(int i=0;i<90;i++)s[0x7f8c+7*i+6]=(byte)flags;
   var g=new JohnFacility1ServiceGift(s,0x4000);bool eligible=(flags&128)==0&&(flags&32)!=0;
   if(g.Candidates.Length!=(eligible?90:0))throw new Exception("candidate flags");count++;
   if(eligible) {
    int[] list=g.Candidates;for(int i=0;i<90;i++)if(list[i]!=i||g.State()[0x538+2*i]!=i||g.State()[0x539+2*i]!=0)throw new Exception("ordered TABLE mapping");
    list[0]=89;if(g.Candidates[0]!=0)throw new Exception("candidate clone");
    byte[] before=g.State();g.Select(65535);byte[] after=g.State();for(int i=0;i<65536;i++)if(before[i]!=after[i])throw new Exception("cancel mutation");
   } else {if(g.MessageId!=312)throw new Exception("empty138");g.CompleteWait(g.State());}
  }
  return count;
 }
}
}
'@
Add-Type -TypeDefinition ($source+"`n"+$oracle)
$count=[Sea2.Prototype.ServiceGiftCheck]::Run()
if($count-ne131328){throw "Unexpected assertion total $count"}
Write-Output "PASS service0 $count assertions/4types*256values*8groups*initialCB0*waitCB0/fullDSwritebounds/90orderedrows/all256flags/type0-1NOclear-or-detail/type2-3conditionalclear/externalwaitblocks/clones/cancel/noconsumption; result ports NOT facilityPlayer"
