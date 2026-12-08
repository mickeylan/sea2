namespace Sea2.Prototype {
 // 2E09:17E3 tail1A59..1B6D. Result supplied by0ECB, not conventional dice rules.
 public sealed class JohnRow5DiceSettlement {
  public int Money {get;private set;}public ushort Turn {get;private set;}
  public int Message {get;private set;}public int XByte {get;private set;}public int Y {get;private set;}
  public JohnRow5DiceSettlement(short result,ushort turn,int stake,int remainingMoney){
   Money=remainingMoney;Turn=turn;XByte=43;Y=168;
   if(result==0){Message=0x3e5;Money=unchecked(remainingMoney+3*stake);Turn=2;}
   else if(result<=3){Message=0x3e6;if(result==1){XByte=14;Y=40;Turn=0;}else if(result==2)Turn=1;else if(turn==2)Turn=0;}
   else if(result==4){Message=0x3e7;Money=unchecked(remainingMoney+stake);}
   else {Message=0x3e8;Money=unchecked(remainingMoney+unchecked(3*stake)/2);if(result==5){if(turn==1)Turn=2;}else{XByte=14;Y=40;if(turn==0)Turn=1;}}
  }
 }
}
