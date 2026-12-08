$ErrorActionPreference='Stop'
$source='using System;'+[regex]::Replace([IO.File]::ReadAllText('Assets/Scripts/JohnRow5DiceHand.cs'),'(?m)^using [^;]+;\r?\n','')+@'
public static class DiceHandCheck {
 public static string Run(){long assertions=0;int[] counts=new int[11];
 for(int bits=0;bits<7776;bits++){byte[] faces=new byte[5];int n=bits;for(int i=0;i<5;i++){faces[i]=(byte)(n%6);n/=6;}byte[] before=(byte[])faces.Clone();int[] histogram=new int[6];foreach(byte f in faces)histogram[f]++;int expected=0;foreach(int h in histogram)expected+=h*(h-1)/2;int actual=Sea2.Prototype.JohnRow5DiceHand.Classification(faces);assertions++;if(actual!=expected)throw new Exception("independent histogram equalitypairs");counts[actual]++;int label=actual==6?5:actual==10?6:actual;assertions++;if(Sea2.Prototype.JohnRow5DiceHand.LabelIndex(actual)!=label)throw new Exception("source17A7 remapping");
 foreach(int excluded in new[]{-1,0,1,2,3,4,5}){int duplicate=-1;for(int i=0;i<4&&duplicate<0;i++)if(faces[i]!=excluded&&histogram[faces[i]]>1)duplicate=faces[i];bool refused=false;int found=-1;try{found=Sea2.Prototype.JohnRow5DiceHand.FirstDuplicate(faces,excluded);}catch(NotSupportedException){refused=true;}assertions++;if(duplicate<0?!refused:refused||found!=duplicate)throw new Exception("ordered duplicate/excluded query");}
 ushort[] held={17,29,43,71,103};Sea2.Prototype.JohnRow5DiceHand.Sort(faces,held);int previous=-1;for(int i=0;i<5;i++){int origin=Array.IndexOf(new ushort[]{17,29,43,71,103},held[i]);assertions++;if(faces[i]!=before[origin]||i>0&&faces[i]<faces[i-1]||i>0&&faces[i]==faces[i-1]&&origin<=previous)throw new Exception("stable source insertion sort retains paired heldwords");previous=origin;}
 }
 int[] expectedCounts={720,3600,1800,1200,300,0,150,0,0,0,6};for(int i=0;i<11;i++){assertions++;if(counts[i]!=expectedCounts[i])throw new Exception("exhaustive sixface class cardinality "+i);}
 return "PASS source0D07 all7776 raw hands/independent histogram/cardinality/17A7 labels/0D33-0D60 ordered duplicate exclusion/refusal/1359 stable paired-sort/"+assertions+" assertions; NOT threehand comparison or playable dice/Player";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceHandCheck]::Run()
