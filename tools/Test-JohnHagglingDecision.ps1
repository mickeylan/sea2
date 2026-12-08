$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnHagglingDecision.cs').Replace('using System;','')
$oracle=@'
using System;
using Sea2.Prototype;
public static class HagglingDecisionOracle {
 static int n;static void Check(bool b){n++;if(!b)throw new Exception("Haggling assertion "+n);}
 static byte[] State(){var s=new byte[65536];for(int i=0;i<30;i++)s[0x2e1b+i]=255;return s;}
 public static int Run(){
  for(int p=0;p<65536;p++)for(int rank=0;rank<256;rank++){
   long mult=(19L-rank+65536)%65536;
   int l=(int)((p*mult)%65536)/20;
   int gap=(p-l+65536)%65536;
   int t=(p-gap/2+65536)%65536;
   Check(JohnHagglingDecision.SourceFloor(p,(byte)rank)==l);
   Check(JohnHagglingDecision.SourceThreshold(p,l)==t);
  }
  // P36/rank0 has gap1: lowoffer must message0B/requote, not acceptL.
  var s=State();var copy=(byte[])s.Clone();var h=new JohnHagglingDecision(0);
  Check(h.Submit(s,36,0,34)==JohnHagglingOutcome.Requote&&h.ResponseMessage==11&&!h.Finished);
  Check(h.Submit(s,36,0,35)==JohnHagglingOutcome.AcceptOffer&&h.AgreedPrice==35&&h.ResponseMessage==10);
  bool caught=false;try{h.Submit(s,36,0,36);}catch(InvalidOperationException){caught=true;}Check(caught);
  // P100/rank9 -> floor50/T75/half12/counter88. Ordinary actor reoffers.
  h=new JohnHagglingDecision(0);Check(h.Submit(s,100,9,1)==JohnHagglingOutcome.Requote);
  Check(h.Floor==50&&h.Threshold==75&&h.CounterPrice==88&&h.Actor==0&&!h.ShowIntervention353);
  // First duty4 lacks bit2; second qualified actor MUST NOT be selected.
  s[0x2e1b]=69;s[0x2e1c]=70;s[0x12b6+50*69+0x2e]=4;s[0x12b6+50*70+0x2e]=4;s[0x12b6+50*70+0x30]=2;
  Check(h.Submit(s,100,9,1)==JohnHagglingOutcome.Requote&&h.Actor==69&&h.InterventionFlag==0);
  // actorPtr persists across requotes: the next test sees actor69 bit1 and
  // shortcuts even though roster no longer contains him. No roster selection.
  s[0x2e1b]=255;s[0x2e1c]=255;s[0x12b6+50*69+0x30]=1;
  Check(h.Submit(s,100,9,1)==JohnHagglingOutcome.AcceptFloor&&h.Actor==69&&h.AgreedPrice==50&&h.ShowIntervention353);
  s=State();s[0x2e1b]=69;s[0x12b6+50*69+0x2e]=4;s[0x12b6+50*69+0x30]=2;
  h=new JohnHagglingDecision(0);Check(h.Submit(s,100,9,1)==JohnHagglingOutcome.AcceptFloor&&h.InterventionFlag==1&&h.ShowIntervention353&&h.CounterPrice==88);
  // Bit1 on protagonist skips duty4 and still emits353, not just354.
  s=State();s[0x12b6+0x30]=1;h=new JohnHagglingDecision(0);
  Check(h.Submit(s,100,9,1)==JohnHagglingOutcome.AcceptFloor&&h.Actor==0&&h.ShowIntervention353&&h.ResponseMessage==12);
  // Zero ends before any character intervention, preserving DS and no contract
  // to commit an agreed price. No random provider is used/invented here.
  s=State();copy=(byte[])s.Clone();h=new JohnHagglingDecision(0);
  Check(h.Submit(s,36,0,0)==JohnHagglingOutcome.ReturnToGoods&&h.Finished&&h.ResponseMessage==0&&h.AgreedPrice==0);
  for(int i=0;i<65536;i++)Check(s[i]==copy[i]);
  h=new JohnHagglingDecision(0);caught=false;try{h.Submit(s,36,0,37);}catch(ArgumentOutOfRangeException){caught=true;}Check(caught&&!h.Finished);
  Check(JohnHagglingDecision.SourceFloor(60000,0)==1294); // LOW16 product, not57000.
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[HagglingDecisionOracle]::Run()
Write-Output "PASS HagglingDecision $count assertions/all65536prices*256rankbytes/LOW16floor+wrappedthreshold/0Brequote/0Aacceptoffer/0Ccounter-not-final/firstduty4/retainedactor/353bothpaths/354floor/zeroexit/65536DSunchanged; decision core ONLY no renderedresponse/negotiatedpurchase/Player certification"
