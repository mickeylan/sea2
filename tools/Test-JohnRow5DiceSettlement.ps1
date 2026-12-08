$ErrorActionPreference='Stop'
$source='using System;'+[IO.File]::ReadAllText('Assets/Scripts/JohnRow5DiceSettlement.cs')+@'

public static class DiceSettlementCheck {
 public static string Run(){long checks=0;int[] stakes={0,1,10,11,200,500,int.MaxValue,int.MinValue,-1};int[] wallets={0,1,980,int.MaxValue,int.MinValue,-1};ushort[] turns={0,1,2,3,65535};
 for(int code=-32768;code<=32767;code++)foreach(ushort turn in turns){
 int index=code==0?0:code==1?1:code==2?2:code<=3?3:code==4?4:code==5?5:6;
 int[] messages={0x3e5,0x3e6,0x3e6,0x3e6,0x3e7,0x3e8,0x3e8};int[] xs={43,14,43,43,43,43,14};int[] ys={168,40,168,168,168,168,40};
 foreach(int stake in stakes)foreach(int wallet in wallets){
 long product=(3L*stake)&0xffffffffL;if(product>=0x80000000L)product-=0x100000000L;long delta=index==0?product:index==4?stake:index>=5?product/2:0;long wrapped=((long)wallet+delta)&0xffffffffL;if(wrapped>=0x80000000L)wrapped-=0x100000000L;
 int expectedTurn=index==0?2:index==1?0:index==2?1:index==3&&turn==2?0:index==5&&turn==1?2:index==6&&turn==0?1:turn;
 var o=new Sea2.Prototype.JohnRow5DiceSettlement((short)code,turn,stake,wallet);checks++;if(o.Money!=(int)wrapped||o.Turn!=expectedTurn||o.Message!=messages[index]||o.XByte!=xs[index]||o.Y!=ys[index])throw new Exception("source17E3 settlement code="+code+" turn="+turn+" stake="+stake+" wallet="+wallet);
 }}
 return "PASS source17E3-tail all65536signed results/five turn boundaries/nine stake and six wallet edges/independent long LOW32-before-IDIV2/messages/coordinates/"+checks+" assertions; synthetic NOT classification or playable dice/Player";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceSettlementCheck]::Run()
