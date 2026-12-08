using System;
namespace Sea2.Prototype {
 // 2E09:0D07,0D33,0D60,1359. Raw faces remain0..5 until caller17E3 normalizes0->6.
 public static class JohnRow5DiceHand {
  static void Check(byte[] faces){if(faces==null||faces.Length!=5)throw new ArgumentException("Five source face bytes");}
  public static int Classification(byte[] faces){Check(faces);int equalPairs=0;for(int i=0;i<4;i++)for(int j=i+1;j<5;j++)if(faces[i]==faces[j])equalPairs++;return equalPairs;}
  public static int LabelIndex(int classification){switch(classification){case 0:case 1:case 2:case 3:case 4:return classification;case 6:return 5;case 10:return 6;default:throw new ArgumentException("Source five-face classification");}}
  public static byte FirstDuplicate(byte[] faces,int excluded=-1){Check(faces);for(int i=0;i<4;i++)for(int j=i+1;j<5;j++)if(faces[i]==faces[j]&&faces[i]!=excluded)return faces[i];throw new NotSupportedException("Source duplicate helper requires a matching pair; unresolved register result otherwise");}
  public static void Sort(byte[] faces,ushort[] held){Check(faces);if(held==null||held.Length!=5)throw new ArgumentException("Five source held words");for(int i=1;i<5;i++){byte face=faces[i];ushort hold=held[i];int j=i;while(j>0&&faces[j-1]>face){faces[j]=faces[j-1];held[j]=held[j-1];j--;}faces[j]=face;held[j]=hold;}}
 }
}
