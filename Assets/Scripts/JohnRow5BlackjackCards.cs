using System;
namespace Sea2.Prototype {
 // Authenticated 2E09:0026,0384,01AC. Not a replacement round or RNG owner.
 public static class JohnRow5BlackjackCards {
  public static byte[] Deal(Func<int,int> sharedRandom){
   if(sharedRandom==null)throw new ArgumentNullException("sharedRandom");
   byte[] deck=new byte[52];for(int i=0;i<52;i++)deck[i]=(byte)i;
   for(int i=0;i<208;i++){int other=sharedRandom(52);if(other<0||other>=52)throw new ArgumentOutOfRangeException("sharedRandom");int at=i%52;if(at!=other){byte t=deck[at];deck[at]=deck[other];deck[other]=t;}}
   // Original writes only the first24 bytes to the caller's local buffer.
   byte[] dealt=new byte[24];Array.Copy(deck,dealt,24);return dealt;
  }
  // 2E09:000E compares signed high word first; negative money is NOT clamped.
  public static int MaximumStake(int money){return money>500?500:money;}
  public static byte Value(byte card){return (byte)Math.Min(card%13+1,10);}
  public static int Score(byte[] values,int count){
   if(values==null||count<0||count>values.Length)throw new ArgumentException("Blackjack values/count");
   int sum=0;bool ace=false;for(int i=0;i<count;i++){sum=(sum+values[i])&65535;if(values[i]==1)ace=true;}
   // Source signed JG: one ace is elevated once, only when the wrapped sum<=11.
   if(ace&&unchecked((short)sum)<=11)sum=(sum+10)&65535;return unchecked((short)sum);
  }
 }
}
