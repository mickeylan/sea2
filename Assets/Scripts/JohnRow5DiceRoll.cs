using System;
namespace Sea2.Prototype {
 // 2E09:13E1 source-clocked hand owner. Presentation callback projects source0BEA/0906/text only.
 public sealed class JohnRow5DiceRoll {
  public enum Phase {DieWait,SortWait,ClearWait,AutomaticWait,PlayerChoice,PlayerSelection,Finished,Limit}
  public enum Drawing {ClearUnheld,Die,Sorted,AutomaticHeld,PlayerHeld}
  public Phase Stage {get;private set;}public int Pass {get;private set;}public int Index {get;private set;}public string Blocker {get;private set;}
  public bool Busy {get{return Stage==Phase.DieWait||Stage==Phase.SortWait||Stage==Phase.ClearWait||Stage==Phase.AutomaticWait;}}
  readonly byte[] faces=new byte[5];readonly ushort[] held=new ushort[5];readonly JohnDriverIrqClock clock;readonly Func<int,int> random;readonly Action<Drawing,int,byte[],ushort[]> draw;readonly int participant;readonly Action toggleExternalSentinel;
  public byte[] Faces {get{return (byte[])faces.Clone();}}public ushort[] Held {get{return (ushort[])held.Clone();}}
  public JohnRow5DiceRoll(int actor,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,Action<Drawing,int,byte[],ushort[]> painter,long now,Action externalSentinelToggle=null){
   if(actor<0||actor>2||sharedClock==null||sharedClock.Busy||sharedRandom==null||painter==null)throw new ArgumentException("Source13E1 owners");participant=actor;toggleExternalSentinel=externalSentinelToggle;clock=sharedClock;random=sharedRandom;draw=painter;NextDie(now);
  }
  void Wait(Phase phase,ushort count,long now){clock.BeginWait(this,count,now);Stage=phase;}
  void NextDie(long now){
   while(Index<5&&held[Index]!=0)Index++;
   if(Index==5){JohnRow5DiceHand.Sort(faces,held);Wait(Phase.SortWait,10,now);return;}
   int face=random(6);if(face<0||face>=6)throw new ArgumentException("Original rand6 result");faces[Index]=(byte)face;draw(Drawing.Die,Index,Faces,Held);Wait(Phase.DieWait,20,now);
  }
  void NextPass(long now){Pass++;if(Pass==3){Stage=Phase.Finished;return;}Index=0;draw(Drawing.ClearUnheld,-1,Faces,Held);Wait(Phase.ClearWait,20,now);}
  public bool Poll(long now){
   if(!Busy||!clock.CompleteWait(this,now))return false;
   if(Stage==Phase.DieWait){Index++;NextDie(now);}
   else if(Stage==Phase.ClearWait)NextDie(now);
   else if(Stage==Phase.AutomaticWait)NextPass(now);
   else{
    draw(Drawing.Sorted,-1,Faces,Held);
    if(Pass==2){NextPass(now);return true;}
    if(participant==2){Stage=Phase.PlayerChoice;return true;}
    for(int i=0;i<5;i++)for(int j=i+1;j<5;j++)if(faces[i]==faces[j])held[i]=held[j]=1;
    draw(Drawing.AutomaticHeld,-1,Faces,Held);Wait(Phase.AutomaticWait,20,now);
   }
   return true;
  }
  // Caller must finish original47FC restoration BEFORE this callback. No is not falsely simulated.
  public bool ResolveChoice(bool keep){
   if(Stage!=Phase.PlayerChoice)return false;if(keep)Stage=Phase.Finished;else if(toggleExternalSentinel!=null)Stage=Phase.PlayerSelection;else{Stage=Phase.Limit;Blocker="13E1 player selection sentinel calls0C18 withFF and accesses external stack word+01FE; exact caller stack projection not yet connected";}return true;
  }
  // Result of source4684 BL81, not a conventional poker selection. FF calls0C18 BEFORE completion.
  public bool Select(int result,long now){
   if(Stage!=Phase.PlayerSelection||!(result>=0&&result<5||result==255))return false;
   if(result==255)toggleExternalSentinel();else if(held[result]<2)held[result]=(ushort)(1-held[result]);
   draw(Drawing.PlayerHeld,result,Faces,Held);
   if(result!=255)return true;bool all=true;for(int i=0;i<5;i++){if(held[i]==1)held[i]=2;if(held[i]!=2)all=false;}
   if(all)Stage=Phase.Finished;else NextPass(now);return true;
  }
 }
}
