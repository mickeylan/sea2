using System;
namespace Sea2.Prototype {
 // 0ECB in the authentic17E3 caller ONLY: preserves order, literal tie bugs and inherited category-pointer stack word.
 public static class JohnRow5DiceComparison {
  static void Check(byte[] hand){if(hand==null||hand.Length!=5)throw new ArgumentException("Five normalized dice");foreach(byte f in hand)if(f<1||f>6)throw new ArgumentException("17E3 normalizes raw zero to six AFTER sorting");}
  static int[] Keys(byte[] h,int kind){
   if(kind==10)return new[]{(int)h[0]};if(kind==3||kind==6)return new[]{(int)h[2]};
   if(kind==4)return new[]{(int)h[2],(int)JohnRow5DiceHand.FirstDuplicate(h,h[2])};
   if(kind==1)return new[]{(int)JohnRow5DiceHand.FirstDuplicate(h)};
   if(kind==2){int first=JohnRow5DiceHand.FirstDuplicate(h);return new[]{first,(int)JohnRow5DiceHand.FirstDuplicate(h,first)};}
   return new int[0];
  }
  static int Compare(int kindA,int[] a,int kindB,int[] b){if(kindA!=kindB)return kindA>kindB?1:-1;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return a[i]>b[i]?1:-1;return 0;}
  public static short RoundResult(byte[] opponent0,byte[] opponent1,byte[] player){
   Check(opponent0);Check(opponent1);Check(player);int b=JohnRow5DiceHand.Classification(opponent0),c=JohnRow5DiceHand.Classification(opponent1),p=JohnRow5DiceHand.Classification(player);
   int[] bk=Keys(opponent0,b),ck=Keys(opponent1,c),pk=Keys(player,p);
   if(p==b&&b==c){
    // 17A7 pushes its string pointer at17E3_BP-36h;0ECB reuses that slot without a write on these branches.
    if(p==0)return unchecked((short)0xb57f);
    if((p==3||p==6)&&pk[0]==ck[0]&&pk[0]>bk[0])return unchecked((short)(p==3?0xb58e:0xb59e));
    if(p==1&&pk[0]==bk[0]&&bk[0]==ck[0])return 2;
    if(p==2){if(pk[0]<bk[0]&&bk[0]==ck[0])return 3;if(pk[0]==ck[0]&&pk[0]>bk[0]&&pk[1]<ck[1])return 1;}
   }
   int pb=Compare(p,pk,b,bk),pc=Compare(p,pk,c,ck),bc=Compare(b,bk,c,ck);
   if(pb>0&&pc>0)return 0;if(pb<0&&bc>0)return 1;if(pc<0&&bc<0)return 2;
   if(pb==0&&pc==0)return 4;if(pb==0&&pc>0)return 5;if(pc==0&&pb>0)return 6;return 3;
  }
 }
}
