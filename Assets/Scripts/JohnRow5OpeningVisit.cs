using System;
namespace Sea2.Prototype
{
 // Initial47FC restoration owns entry into accepted game-specific round owners.
 public sealed class JohnRow5OpeningVisit
 {
  public enum Phase {Choice,Restore,Round,Finished,Limit}
  public Phase Stage {get;private set;}public string Blocker {get;private set;}
  public int Selection {get{return dice!=null?dice.Selection:round!=null?round.Selection:choice==null?0:choice.Selection;}}
  public JohnRow5BlackjackVisit RoundOwner {get{return round;}}public JohnRow5DiceVisit DiceOwner {get{return dice;}}
  public bool ReleaseInput(byte[] canvas,bool released,long now){return Stage==Phase.Round&&dice!=null&&dice.ReleaseInput(canvas,released,now);}
  public bool Busy {get{return Stage==Phase.Round?(dice!=null?dice.Busy||dice.Stage==JohnRow5DiceVisit.Phase.InputRelease||dice.Stage==JohnRow5DiceVisit.Phase.Finished:round.Busy||round.Stage==JohnRow5BlackjackVisit.Phase.Finished):Stage!=Phase.Choice;}}public int RestoreWaits {get{return restore==null?0:restore.Waits;}}
  readonly Func<string,byte[]> resourceLoad;readonly Func<int,byte[]> font;readonly Func<int,int> gameRandom;readonly int gameId;JohnRow5BlackjackVisit round;JohnRow5DiceVisit dice;
  readonly JohnRow5GameData gameData;readonly byte[] state;readonly JohnPriceChoice choice;readonly JohnDriverIrqClock clock;readonly Func<int,int> pollRandom;JohnWindowRestore restore;
  public byte[] State {get{return dice!=null?dice.State:round==null?(byte[])state.Clone():round.State;}}
  static void Word(byte[] ds,int at,int value){ds[at]=(byte)value;ds[at+1]=(byte)(value>>8);}
  public JohnRow5OpeningVisit(byte[] retained,byte[] canvas,int game,Func<string,byte[]> load,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,Func<int,int> selectorRandom,Func<int,byte[]> asciiGlyph=null,JohnRow5GameData retainedGameData=null)
  {
   if(retained==null||retained.Length!=65536||canvas==null||canvas.Length!=307200||game<0||game>1||load==null||sharedClock==null||sharedClock.Busy||sharedRandom==null||selectorRandom==null)throw new ArgumentException("Row5 initial owners");
   state=(byte[])retained.Clone();clock=sharedClock;pollRandom=selectorRandom;resourceLoad=load;font=asciiGlyph;gameRandom=sharedRandom;gameId=game;
   int high=unchecked((short)(retained[0x12b0]|retained[0x12b1]<<8)),low=retained[0x12ae]|retained[0x12af]<<8;
   if(high<0||high==0&&low<10){Stage=Phase.Finished;return;}
   int pointer=retained[0xc2ce]|retained[0xc2cf]<<8;
   if(pointer!=0x12b6||retained[0x12b5]!=0||(retained[pointer+27]&0xc0)!=0||(retained[pointer+26]|retained[pointer+27]<<8)!=0)throw new NotSupportedException("Row5 only authentic ordinary player0 portrait recovered");
   byte[] ui=load("john-dialogue-ui.bytes");var resources=new JohnFacility1Row5Resources(load("john-row5-resources.bytes"));gameData=retainedGameData??new JohnRow5GameData(resources);var screen=new JohnRow5OpeningScreen(ui,resources);var faces=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));
   byte[] player=new JohnPortChatHiringScreen(ui,load("john-port-chat-hiring.bytes"),load("john-facility-entrances.bytes")).PlayerPortrait();choice=new JohnPriceChoice(load("john-price-choice.bytes"));
   int step=retained[0x8a1e]|retained[0x8a1f]<<8,left=game==0?32:14,right=game==0?56:37;byte[][] opponents=new byte[game+1][];for(int i=0;i<opponents.Length;i++)opponents[i]=faces.Portrait(0xc000,0);
   // All resource/geometry checks precede the first real shared draw or publication.
   byte[] check=(byte[])canvas.Clone();screen.Draw(check,game,opponents,player,step);var cursor=screen.Cursor;choice.Open(check,639,399,left,right,cursor.XByte,cursor.Y);choice.Key(check,27);
   for(int i=0;i<opponents.Length;i++){ushort face=(ushort)(sharedRandom(0x3fff)|0xc000);if(game==0)Word(state,0xbd76,face);int style=sharedRandom(7);opponents[i]=faces.Portrait(face,style);}
   screen.Draw(canvas,game,opponents,player,step);cursor=screen.Cursor;Word(state,0x8a20,left);Word(state,0x8a22,right);Word(state,0x8a1a,cursor.XByte);Word(state,0x8a1c,cursor.Y);
   choice.Open(canvas,639,399,left,right,cursor.XByte,cursor.Y);Stage=Phase.Choice;
  }
  public bool Key(byte[] canvas,int key,long now)
  {
   if(Stage==Phase.Round)return dice!=null?dice.Key(canvas,key,now):round.Key(canvas,key,now);
   if(Stage!=Phase.Choice)return false;pollRandom(100);byte[] visible=(byte[])canvas.Clone();if(!choice.Key(canvas,key))return false;if(choice.Outcome==JohnPriceChoice.Result.Waiting)return true;
   byte[] target=(byte[])canvas.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)visible[y*640+x]^=7;Array.Copy(visible,canvas,visible.Length);
   restore=new JohnWindowRestore(target,(choice.X/8)*8,choice.LogicalY+40,144,56,(state[0xca4]&1)!=0,clock);Stage=Phase.Restore;Poll(canvas,now);return true;
  }
  public bool Poll(byte[] canvas,long now)
  {
   if(Stage==Phase.Round&&dice!=null){bool diceChanged=dice.Poll(canvas,now);if(dice.Stage==JohnRow5DiceVisit.Phase.Limit){Blocker=dice.Blocker;Stage=Phase.Limit;return true;}if(dice.Stage==JohnRow5DiceVisit.Phase.Finished){Stage=Phase.Finished;return true;}return diceChanged;}
   if(Stage==Phase.Round){bool roundChanged=round.Poll(canvas,now);if(round.Stage==JohnRow5BlackjackVisit.Phase.Finished){Stage=Phase.Finished;return true;}return roundChanged;}
   if(Stage==Phase.Choice){pollRandom(100);return false;}if(Stage!=Phase.Restore)return false;bool changed=restore.Poll(canvas,now);if(!restore.Finished)return changed;
   if(choice.Outcome==JohnPriceChoice.Result.PostedPriceYes&&gameId==0&&font!=null){round=new JohnRow5BlackjackVisit(state,canvas,resourceLoad,font,clock,gameRandom,pollRandom,now,gameData);Stage=Phase.Round;return true;}
   if(choice.Outcome==JohnPriceChoice.Result.PostedPriceYes&&gameId==1&&font!=null){dice=new JohnRow5DiceVisit(state,canvas,resourceLoad,font,clock,gameRandom,pollRandom,now,gameData);Stage=Phase.Round;return true;}
   if(choice.Outcome==JohnPriceChoice.Result.PostedPriceYes){Blocker="Original row5 affirmative round helpers are not implemented; no stake, cards, dice or money simulated";Stage=Phase.Limit;}else Stage=Phase.Finished;return true;
  }
 }
}
