using System;
namespace Sea2.Prototype {
 // Pure 2E09:15F8 economics/messages. Caller owns47FC restoration and3359 input-release boundary.
 public sealed class JohnRow5DiceStake {
  public int Stake {get;private set;}public int Proposal {get;private set;}public bool ChoicePending {get;private set;}
  public int MessageStake {get;private set;}public int SelectedMessage {get;private set;}public int AlternateMessage {get;private set;}
  readonly int maximum;readonly Func<int,int> random;
  public JohnRow5DiceStake(int stake,int maximum,Func<int,int> sharedRandom){
   if(stake<10||maximum<10||stake>maximum||maximum>500||sharedRandom==null)throw new ArgumentException("Source admitted stake10..maximum500");
   Stake=stake;MessageStake=stake;this.maximum=maximum;random=sharedRandom;
   if(stake>=200||random(4)==0){SelectedMessage=0x3e1;AlternateMessage=0x3e2;return;}
   int multiplier=random(stake<100?10:5)+1;Proposal=unchecked(stake+unchecked(stake*multiplier)/10);AlternateMessage=0x3d9;ChoicePending=true;
  }
  public bool Resolve(bool yes){
   if(!ChoicePending)return false;ChoicePending=false;
   if(yes){Stake=Proposal;SelectedMessage=0x3da;AlternateMessage=0x3db;}
   else if(random(3)==0){SelectedMessage=0x3df;AlternateMessage=0x3e0;}
   else{Stake=random(2)!=0?Proposal:unchecked(Proposal+Stake)/2;SelectedMessage=Stake==Proposal?0x3dc:0x3dd;AlternateMessage=Stake==Proposal?0x3db:0x3de;}
   // Message arguments use the negotiated value BEFORE this source clamp at177A.
   MessageStake=Stake;if(Stake>maximum)Stake=maximum;return true;
  }
 }
}
