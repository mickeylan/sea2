using System;
namespace Sea2.Prototype {
 // Literal source0397 result selection and LOW32 settlement, not standard casino rules.
 public sealed class JohnRow5BlackjackSettlement {
  public int Message {get;private set;}public int WinFactor {get;private set;}public int LossFactor {get;private set;}
  public int Money {get;private set;}public byte[] Deck {get;private set;}
  static void Sort(byte[] d){for(int a=1;a<3;a++)for(int b=a+1;b<=3;b++)if(d[a]>d[b]){byte t=d[a];d[a]=d[b];d[b]=t;}}
  static int Triple(byte[] d){Sort(d);if(d[1]%13==d[2]%13&&d[1]%13==d[3]%13)return 1;d[1]++;if(d[1]!=d[2])return 0;d[2]++;return d[2]==d[3]?2:0;}
  public JohnRow5BlackjackSettlement(byte[] rawDeck,int playerScore,int playerCount,int dealerScore,int lastDealerIndex,int stake,int remainingMoney){
   if(rawDeck==null||rawDeck.Length!=24||playerCount<2||playerCount>7||lastDealerIndex<playerCount||lastDealerIndex>=24)throw new ArgumentException("0397 source locals");Deck=(byte[])rawDeck.Clone();
   if(playerScore>dealerScore){
    WinFactor=2;Message=0x3c8;
    if(playerScore==21&&playerCount==2){if(Deck[0]==0&&Deck[2]==10||Deck[0]==10&&Deck[2]==0){WinFactor=6;Message=0x3c6;}else if(Deck[0]%13>9||Deck[2]%13>9){WinFactor=3;Message=0x3c7;}}
    else if(playerScore==21&&playerCount==3){Deck[1]=Deck[0];int kind=Triple(Deck);if(kind!=0){WinFactor=4;Message=kind==1?0x3c9:0x3ca;}}
    else if(playerCount>=5){WinFactor=4;Message=0x3cb;}
   }else{
    LossFactor=0;Message=0x3ce;int additional=lastDealerIndex-playerCount;
    if(dealerScore==21&&additional==1){if(Deck[1]==0&&Deck[lastDealerIndex]==10||Deck[1]==10&&Deck[lastDealerIndex]==0){LossFactor=4;Message=0x3cc;}else if(Deck[1]%13>9||Deck[lastDealerIndex]%13>9){LossFactor=1;Message=0x3cd;}}
    else if(dealerScore==21&&additional==2){Deck[2]=Deck[lastDealerIndex];Deck[3]=Deck[lastDealerIndex-1];int kind=Triple(Deck);if(kind!=0){LossFactor=2;Message=kind==1?0x3cf:0x3d0;}}
    else if(additional>=4&&dealerScore!=0){LossFactor=2;Message=0x3d1;}
   }
   int debt=unchecked(stake*LossFactor);Money=remainingMoney==0&&LossFactor!=0||debt>remainingMoney?0:unchecked(remainingMoney+stake*(WinFactor-LossFactor));
  }
 }
}
