using System;
namespace Sea2.Prototype {
 // Accepted1BD0 branch; caller retains original0B64 portraits and initial47FC restore.
 public sealed class JohnRow5DiceVisit {
  public enum Phase {IntroWait,Quantity,QuantityRestore,StakeChoice,StakeRestore,InputRelease,InputActivity,Rolling,KeepChoice,KeepRestore,DieSelection,ResultWait,Replay,ReplayRestore,PoorWait,GainWait,LossWait,Finished,Limit}
  public Phase Stage {get;private set;}public string Blocker {get;private set;}public int Message {get;private set;}public int Rounds {get;private set;}public ushort Turn {get;private set;}public int Stake {get;private set;}
  public int QuantityRestoreWaits {get;private set;}public int ChoiceRestoreWaits {get;private set;}
  public bool Busy {get{return Stage==Phase.QuantityRestore||Stage==Phase.StakeRestore||Stage==Phase.KeepRestore||Stage==Phase.ReplayRestore||Stage==Phase.Rolling||Stage==Phase.DieSelection&&dieSelection.Stage!=JohnRow5DiceSelection.Phase.Choice;}}
  public bool Numeric {get{return Stage==Phase.Quantity;}}public int Selection {get{return Stage==Phase.DieSelection?dieSelection.Selection:choice.Selection;}}public int QuantityValue {get{return input==null?0:input.Value;}}
  public byte[] State {get{return (byte[])state.Clone();}}public byte[][] Hands {get{var h=new byte[3][];for(int i=0;i<3;i++)h[i]=hands[i]==null?null:(byte[])hands[i].Clone();return h;}}
  readonly JohnRow5GameData gameData;public ushort ExternalSentinelWord {get{return gameData.DiceSentinelWord;}}
  readonly byte[] state,ui;readonly int entryMoney,step;readonly JohnDriverIrqClock clock;readonly Func<int,int> random,poll;readonly Func<int,byte[]> ascii;readonly JohnRow5DiceResources resources;readonly JohnRow5DiceScreen screen;readonly JohnQuantityScreen keypad;readonly JohnPriceChoice choice;
  readonly byte[][] hands=new byte[3][];JohnQuantityInput input;JohnRow5DiceStake negotiation;JohnRow5DiceRoll roll;JohnRow5DiceSelection dieSelection;JohnWindowRestore restore;JohnWaitIndicator indicator;byte[] quantityBefore;int left,right,cx,cy,max,selected,orderIndex,actor;bool approved;
  int Money {get{return unchecked((int)((uint)state[0x12ae]|(uint)state[0x12af]<<8|(uint)state[0x12b0]<<16|(uint)state[0x12b1]<<24));}set{for(int i=0;i<4;i++)state[0x12ae+i]=(byte)(value>>(8*i));}}
  void Word(int at,int n){state[at]=(byte)n;state[at+1]=(byte)(n>>8);}
  public JohnRow5DiceVisit(byte[] retained,byte[] canvas,Func<string,byte[]> load,Func<int,byte[]> font,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,Func<int,int> selectorRandom,long now,JohnRow5GameData retainedGameData=null){
   if(retained==null||retained.Length!=65536||canvas==null||canvas.Length!=307200||load==null||font==null||sharedClock==null||sharedClock.Busy||sharedRandom==null||selectorRandom==null)throw new ArgumentException("Dice accepted owners");
   state=(byte[])retained.Clone();entryMoney=Money;if(entryMoney<10)throw new ArgumentException("1BD0 admitted money10");step=state[0x8a1e]|state[0x8a1f]<<8;clock=sharedClock;random=sharedRandom;poll=selectorRandom;ascii=font;ui=load("john-dialogue-ui.bytes");resources=new JohnRow5DiceResources(load("john-row5-dice.bytes"));gameData=retainedGameData??new JohnRow5GameData(new JohnFacility1Row5Resources(load("john-row5-resources.bytes")));screen=new JohnRow5DiceScreen(new JohnFacility1Row5Resources(load("john-row5-resources.bytes")),resources,ascii);keypad=new JohnQuantityScreen(load("john-quantity-screen.bytes"));choice=new JohnPriceChoice(load("john-price-choice.bytes"));
   Region(canvas,1,false);Msg(canvas,0x3ea);Wait(canvas,Phase.IntroWait,now);
  }
  void Cursor(int x,int y,int l,int r){cx=x;cy=y;left=l;right=r;Word(0x8a20,l);Word(0x8a22,r);Word(0x8a1a,x);Word(0x8a1c,y);}
  void Text(byte[] c,byte[] raw){screen.Text(c,raw,cx,cy,left,right,step);cx=screen.Cursor.XByte;cy=screen.Cursor.Y;Word(0x8a1a,cx);Word(0x8a1c,cy);state[0x8a27]=screen.Foreground;state[0x8a28]=screen.Background;}
  void Msg(byte[] c,int id,params int[] args){Message=id;Text(c,JohnRow5BlackjackScreen.Format(resources.Message(id),args));}
  void At(byte[] c,int id,int x,int y,int l,int r,params int[] args){Cursor(x,y,l,r);Msg(c,id,args);}
  void Fmt(byte[] c,int pointer,int x,int y,params int[] args){Cursor(x,y,left,right);Text(c,JohnRow5BlackjackScreen.Format(resources.Format(pointer),args));}
  static void Fill(byte[] c,int x,int y,int w,int h,byte color){JohnRow5BlackjackScreen.Fill(c,x,y,w,h,color);}
  void Region(byte[] c,int which,bool clear){int x=which==0?14:43,y=which==0?16:144;if(clear)Fill(c,x,y,24,43,7);Cursor(x,y,x,x+23);}
  void Wait(byte[] c,Phase phase,long now){indicator=new JohnWaitIndicator(ui,c,left,right,cx,cy,clock);Stage=phase;indicator.Poll(c,now);}
  void OpenChoice(byte[] c,Phase phase){choice.Open(c,639,399,left,right,cx,cy);Stage=phase;}
  void ResetRound(byte[] c){
   Fill(c,12,8,27,112,7);Fill(c,13,60,25,36,0);Fill(c,41,136,27,112,7);Fill(c,42,188,25,36,0);Fill(c,12,264,47,128,7);Fill(c,13,332,25,36,0);
   left=14;right=57;for(int i=0;i<5;i++)Fmt(c,0xb548,15+5*i,312,i+1);
  }
  void BeginRound(byte[] c){
   ResetRound(c);Rounds++;Cursor(40,336,14,57);Msg(c,0x3bf,Money/10000);At(c,0x3c0,47,356,14,57,Money%10000);max=JohnRow5BlackjackCards.MaximumStake(Money);At(c,0x3e3,40,304,14,57,max);selected=random(2);Region(c,selected,true);Msg(c,0x3c2);input=new JohnQuantityInput(max,true);quantityBefore=(byte[])c.Clone();keypad.Draw(c,input,ascii);Stage=Phase.Quantity;
  }
  void BeginRestore(byte[] c,byte[] target,int x,int y,int w,int h,Phase phase,long now){restore=new JohnWindowRestore(target,x,y,w,h,(state[0xca4]&1)!=0,clock);Stage=phase;restore.Poll(c,now);}
  bool ChoiceKey(byte[] c,int key,Phase restoring,long now){poll(100);byte[] visible=(byte[])c.Clone();if(!choice.Key(c,key))return false;if(choice.Outcome==JohnPriceChoice.Result.Waiting)return true;approved=choice.Outcome==JohnPriceChoice.Result.PostedPriceYes;byte[] target=(byte[])c.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)visible[y*640+x]^=7;Array.Copy(visible,c,c.Length);BeginRestore(c,target,(choice.X/8)*8,choice.LogicalY+40,144,56,restoring,now);return true;}
  void NegotiationMessages(byte[] c){
   Region(c,selected,false);int id=negotiation.SelectedMessage;if(id==0x3dc||id==0x3dd||id==0x3df)Msg(c,id,negotiation.MessageStake);else Msg(c,id);Region(c,1-selected,true);Msg(c,negotiation.AlternateMessage);Cursor(cx,cy,0,78);Stage=Phase.InputRelease;
  }
  //3359 ->3343 release THEN332D fresh keyboard/left-right mouse activity; no timed substitute.
  public bool ReleaseInput(byte[] c,bool controlsReleased,long now){
   if(Stage==Phase.DieSelection){if(!dieSelection.ReleaseInput(c,controlsReleased))return false;if(dieSelection.Stage==JohnRow5DiceSelection.Phase.Finished){roll.Select(dieSelection.Result,now);if(roll.Stage==JohnRow5DiceRoll.Phase.PlayerSelection)BeginSelection();else if(roll.Stage==JohnRow5DiceRoll.Phase.Finished)CompleteActor(c,now);else Stage=Phase.Rolling;}return true;}if(Stage!=Phase.InputRelease||!controlsReleased)return false;Stage=Phase.InputActivity;return true;
  }
  bool BeginReleasedActivity(byte[] c,long now){Stake=negotiation.Stake;left=14;right=57;
   At(c,0x3e4,40,304,14,57,max,Stake);Money=unchecked(Money-Stake);Fmt(c,0xb5c6,52,336,Money/10000);Fmt(c,0xb5cb,52,356,Money%10000);orderIndex=0;BeginActor(c,now);return true;
  }
  // Original initial DS AAAC..AAB3 =0,0,639,399 (8B source). Host retained story DS ends8A19;
  // its zero-filled later bytes are NOT original clip state. Use this bounded source-static port projection,
  // not a claim that the enclosing scratch DS or arbitrary changed clip region is reconstructed.
  void BeginSelection(){dieSelection=new JohnRow5DiceSelection(poll);Stage=Phase.DieSelection;}
  void BeginActor(byte[] c,long now){actor=(Turn+orderIndex)%3;if(actor<2)Region(c,actor,true);else Cursor(14,272,14,57);roll=new JohnRow5DiceRoll(actor,clock,random,(kind,index,f,h)=>PaintRoll(c,kind,index,f,h),now,gameData.ToggleDiceSentinel);Stage=Phase.Rolling;}
  void PaintRoll(byte[] c,JohnRow5DiceRoll.Drawing kind,int index,byte[] f,ushort[] h){
   int x=actor==1?43:14,y=actor==0?64:actor==1?192:336;
   if(kind==JohnRow5DiceRoll.Drawing.ClearUnheld){for(int i=0;i<5;i++)if(h[i]==0)Fill(c,x+5*i,y,3,24,0);return;}
   if(kind==JohnRow5DiceRoll.Drawing.Die){screen.Die(c,x+5*index,y,f[index]);return;}
   for(int i=0;i<5;i++){if(kind==JohnRow5DiceRoll.Drawing.Sorted)screen.Die(c,x+5*i,y,f[i]);Cursor(x+5*i,y+32,left,right);Text(c,resources.Format(kind==JohnRow5DiceRoll.Drawing.PlayerHeld?(h[i]==0?0xb557:0xb552):kind==JohnRow5DiceRoll.Drawing.AutomaticHeld?(h[i]==0?0xb561:0xb55c):(h[i]<1?0xb56b:0xb566)));}
  }
  void CompleteActor(byte[] c,long now){
   byte[] hand=roll.Faces;for(int i=0;i<5;i++)if(hand[i]==0)hand[i]=6;hands[actor]=hand;if(actor==2)Fill(c,14,272,24,32,7);int x=actor==1?43:14,y=actor==0?16:actor==1?144:272;Cursor(x,y,left,right);byte[] category=resources.Category(JohnRow5DiceHand.Classification(hand));var raw=new System.Collections.Generic.List<byte>();byte[] format=resources.Format(0xb5a8);for(int i=0;i<format.Length;i++){if(format[i]==37&&i+1<format.Length&&format[i+1]==115){raw.AddRange(category);i++;}else raw.Add(format[i]);}Text(c,raw.ToArray());orderIndex++;if(orderIndex<3){BeginActor(c,now);return;}
   short result=JohnRow5DiceComparison.RoundResult(hands[0],hands[1],hands[2]);var settlement=new JohnRow5DiceSettlement(result,Turn,Stake,Money);At(c,settlement.Message,settlement.XByte,settlement.Y,1,78);Money=settlement.Money;Turn=settlement.Turn;left=14;right=57;Fmt(c,0xb5d0,52,336,Money/10000);Fmt(c,0xb5d5,52,356,Money%10000);Wait(c,Phase.ResultWait,now);
  }
  void Exit(byte[] c,long now){Fill(c,12,8,27,112,7);Fill(c,41,136,27,112,7);if(Money==0){Stage=Phase.Finished;return;}if(Money>unchecked(entryMoney+500)){Region(c,0,false);Msg(c,0x3ee);Region(c,1,false);Msg(c,0x3ef);Wait(c,Phase.GainWait,now);}else Loss(c,now);}
  void Loss(byte[] c,long now){if(unchecked(Money+500)<entryMoney){Region(c,0,false);Msg(c,0x3f0);Region(c,1,false);Msg(c,0x3f1);Wait(c,Phase.LossWait,now);}else Stage=Phase.Finished;}
  public bool Key(byte[] c,int key,long now){
   if(Busy||Stage==Phase.InputRelease||Stage==Phase.Finished||Stage==Phase.Limit)return false;
   if(Stage==Phase.DieSelection)return dieSelection.Key(c,key);
   if(Stage==Phase.InputActivity)return key!=0&&BeginReleasedActivity(c,now);
   if(Stage==Phase.Quantity){if(!input.Key(key))return false;if(input.Confirmed&&input.Value<10){input=new JohnQuantityInput(max,true);keypad.Draw(c,input,ascii);return true;}keypad.Draw(c,input,ascii);if(input.Confirmed)BeginRestore(c,quantityBefore,504,288,136,152,Phase.QuantityRestore,now);return true;}
   if(Stage==Phase.StakeChoice)return ChoiceKey(c,key,Phase.StakeRestore,now);if(Stage==Phase.KeepChoice)return ChoiceKey(c,key,Phase.KeepRestore,now);if(Stage==Phase.Replay)return ChoiceKey(c,key,Phase.ReplayRestore,now);
   if(key!=13&&key!=27&&key!=48)return false;indicator.Complete(c);indicator=null;
   if(Stage==Phase.IntroWait)BeginRound(c);
   else if(Stage==Phase.ResultWait){Region(c,random(2),true);if(Money>=10){Msg(c,0x3ed);OpenChoice(c,Phase.Replay);}else{ResetRound(c);Region(c,0,false);Msg(c,0x3eb);Region(c,1,false);Msg(c,0x3ec);Wait(c,Phase.PoorWait,now);}}
   else if(Stage==Phase.GainWait)Loss(c,now);else if(Stage==Phase.LossWait)Stage=Phase.Finished;else Exit(c,now);return true;
  }
  public bool Poll(byte[] c,long now){
   if(Stage==Phase.DieSelection)return dieSelection.Poll();
   if(Stage==Phase.IntroWait||Stage==Phase.ResultWait||Stage==Phase.PoorWait||Stage==Phase.GainWait||Stage==Phase.LossWait)return indicator.Poll(c,now);
   if(Stage==Phase.StakeChoice||Stage==Phase.KeepChoice||Stage==Phase.Replay){poll(100);return false;}
   if(Stage==Phase.Rolling){bool changed=roll.Poll(now);if(roll.Stage==JohnRow5DiceRoll.Phase.Finished){CompleteActor(c,now);return true;}if(roll.Stage==JohnRow5DiceRoll.Phase.PlayerChoice){At(c,0x3d8,16,288,left,right);OpenChoice(c,Phase.KeepChoice);return true;}return changed;}
   if(!Busy)return false;bool restored=restore.Poll(c,now);if(!restore.Finished)return restored;
   if(Stage==Phase.QuantityRestore){QuantityRestoreWaits=restore.Waits;negotiation=new JohnRow5DiceStake(input.Value,max,random);if(negotiation.ChoicePending){Region(c,1-selected,true);Msg(c,0x3d9,negotiation.Proposal);Region(c,selected,true);OpenChoice(c,Phase.StakeChoice);}else NegotiationMessages(c);}
   else{ChoiceRestoreWaits+=restore.Waits;if(Stage==Phase.StakeRestore){negotiation.Resolve(approved);NegotiationMessages(c);}else if(Stage==Phase.KeepRestore){roll.ResolveChoice(approved);if(roll.Stage==JohnRow5DiceRoll.Phase.Limit){Blocker=roll.Blocker;Stage=Phase.Limit;}else if(roll.Stage==JohnRow5DiceRoll.Phase.PlayerSelection){Cursor(16,288,left,right);Text(c,resources.Format(0xb570));BeginSelection();}else CompleteActor(c,now);}else if(approved&&Money>=10)BeginRound(c);else Exit(c,now);}return true;
  }
 }
}
