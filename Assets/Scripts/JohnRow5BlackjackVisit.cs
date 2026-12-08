using System;
namespace Sea2.Prototype {
 // Connected2E09:085D/0695/01E8/0397; shared RNG/F1, keyboard only.
 public sealed class JohnRow5BlackjackVisit {
  public enum Phase {Quantity,QuantityRestore,DealWait,HitStand,MenuRestore,ResultWait,Replay,ReplayRestore,PoorWait,CommentWait,Finished}
  public Phase Stage {get;private set;}public int Stake {get;private set;}public int Rounds {get;private set;}public int Message {get;private set;}
  public int Selection {get{return Stage==Phase.HitStand?menu.Selection:choice.Selection;}}
  public int QuantityValue {get{return input==null?0:input.Value;}}public int PlayerScore {get;private set;}public int DealerScore {get;private set;}
  public int QuantityRestoreWaits {get;private set;}public int MenuRestoreWaits {get;private set;}
  public bool Busy {get{return Stage==Phase.QuantityRestore||Stage==Phase.DealWait||Stage==Phase.MenuRestore||Stage==Phase.ReplayRestore;}}
  readonly byte[] state,ui;readonly int entryMoney,step;readonly JohnDriverIrqClock clock;readonly Func<int,int> random,poll;
  readonly Func<int,byte[]> ascii;readonly JohnRow5BlackjackResources resources;readonly JohnRow5BlackjackScreen screen;readonly JohnQuantityScreen keypad;readonly JohnFacility1MenuScreen menu;readonly JohnPriceChoice choice;
  byte[] deck,quantityBefore;JohnQuantityInput input;JohnWindowRestore restore;JohnWaitIndicator indicator;int next,playerCount,pending,max;byte[] values=new byte[8];
  public byte[] State {get{return (byte[])state.Clone();}}
  int Money {get{return unchecked((int)((uint)state[0x12ae]|(uint)state[0x12af]<<8|(uint)state[0x12b0]<<16|(uint)state[0x12b1]<<24));}set{for(int i=0;i<4;i++)state[0x12ae+i]=(byte)(value>>(8*i));}}
  void Word(int at,int n){state[at]=(byte)n;state[at+1]=(byte)(n>>8);}
  public JohnRow5BlackjackVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,Func<int,byte[]> font,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,Func<int,int> selectorRandom,long now,JohnRow5GameData retainedGameData=null){
   if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||font==null||sharedClock==null||sharedClock.Busy||sharedRandom==null||selectorRandom==null)throw new ArgumentException("Blackjack owners");
   state=(byte[])ds.Clone();clock=sharedClock;random=sharedRandom;poll=selectorRandom;ascii=font;entryMoney=Money;step=state[0x8a1e]|state[0x8a1f]<<8;
   if(entryMoney<10)throw new NotSupportedException("085D admitted blackjack requires money10");ui=load("john-dialogue-ui.bytes");resources=new JohnRow5BlackjackResources(load("john-row5-blackjack.bytes"));screen=new JohnRow5BlackjackScreen(new JohnFacility1Row5Resources(load("john-row5-resources.bytes")),resources,ascii,retainedGameData);keypad=new JohnQuantityScreen(load("john-quantity-screen.bytes"));menu=new JohnFacility1MenuScreen(ui,id=>new[]{resources.Format(0xb534),resources.Format(0xb539)},resources.Glyph);choice=new JohnPriceChoice(load("john-price-choice.bytes"));
   // Prevalidate every scoped PAT and ASCII byte before first shared shuffle draw.
   foreach(int id in new[]{0x3bf,0x3c0,0x3c2,0x3c3,0x3c4,0x3c5,0x3c6,0x3c7,0x3c8,0x3c9,0x3ca,0x3cb,0x3cc,0x3cd,0x3ce,0x3cf,0x3d0,0x3d1,0x3d2,0x3d4,0x3d5,0x3d6,0x3d7,0x3e3}){byte[] raw=resources.Message(id);for(int i=0;i<raw.Length;i++)if(raw[i]>=129)resources.Glyph(raw[i]*256+raw[++i]);}
   foreach(char ch in "0123456789AJQK-() "){byte[] glyph=ascii(ch);if(glyph==null||glyph.Length!=8)throw new NotSupportedException("Blackjack ASCII compatibility glyph");}
   BeginRound(canvas);
  }
  void Text(byte[] c,byte[] raw,int x,int y){screen.Text(c,raw,x,y,32,56,step);Word(0x8a20,32);Word(0x8a22,56);Word(0x8a1a,screen.Cursor.XByte);Word(0x8a1c,screen.Cursor.Y);state[0x8a27]=0;state[0x8a28]=7;}
  void Msg(byte[] c,int id,int x,int y,params int[] args){Message=id;Text(c,JohnRow5BlackjackScreen.Format(resources.Message(id),args),x,y);}
  void Fmt(byte[] c,int at,int x,int y,params int[] args){Text(c,JohnRow5BlackjackScreen.Format(resources.Format(at),args),x,y);}
  void Wallet(byte[] c,int x,int qy,int ry,int fq,int fr){Fmt(c,fq,x,qy,Money/10000);Fmt(c,fr,x,ry,Money%10000);}
  void BeginRound(byte[] c){
   JohnRow5BlackjackScreen.ClearPanels(c);deck=JohnRow5BlackjackCards.Deal(random);values=new byte[8];values[0]=JohnRow5BlackjackCards.Value(deck[0]);playerCount=1;next=2;Rounds++;
   screen.Card(c,23,112,52);screen.Card(c,23,328,deck[0]);Msg(c,0x3bf,32,280,Money/10000);Msg(c,0x3c0,39,300,Money%10000);
   max=JohnRow5BlackjackCards.MaximumStake(Money);Msg(c,0x3e3,32,256,max);Msg(c,0x3c2,32,16);input=new JohnQuantityInput(max,true);quantityBefore=(byte[])c.Clone();keypad.Draw(c,input,ascii);Stage=Phase.Quantity;
  }
  void StartRestore(byte[] c,byte[] target,int x,int y,int w,int h,Phase phase,long now){restore=new JohnWindowRestore(target,x,y,w,h,(state[0xca4]&1)!=0,clock);Stage=phase;restore.Poll(c,now);}
  void PlayerDraw(byte[] c,long now){
   screen.Card(c,23+5*playerCount,328,deck[next++]);values[playerCount++]=JohnRow5BlackjackCards.Value(deck[next-1]);PlayerScore=JohnRow5BlackjackCards.Score(values,playerCount);Msg(c,0x3d2,50,300,PlayerScore);
   if(PlayerScore>21){PlayerScore=0;Dealer(c,now);return;}menu.OpenBlackjackRows(c,new[]{resources.Format(0xb534),resources.Format(0xb539)});Stage=Phase.HitStand;
  }
  void Wait(byte[] c,Phase phase,long now){indicator=new JohnWaitIndicator(ui,c,32,56,screen.Cursor.XByte,screen.Cursor.Y,clock);Stage=phase;indicator.Poll(c,now);}
  void Dealer(byte[] c,long now){
   values=new byte[8];values[0]=JohnRow5BlackjackCards.Value(deck[1]);int count=1,last=0;JohnRow5BlackjackScreen.Fill(c,32,16,26,88,7);
   while(true){screen.Card(c,23+5*count,112,deck[next]);last=next;values[count++]=JohnRow5BlackjackCards.Value(deck[next]);DealerScore=JohnRow5BlackjackCards.Score(values,count);if(DealerScore>=17){screen.Card(c,23,112,deck[1]);Msg(c,0x3d2,50,80,DealerScore);if(DealerScore>21)DealerScore=0;break;}if(count==6)break;next++;}
   var settlement=new JohnRow5BlackjackSettlement(deck,PlayerScore,playerCount,DealerScore,last,Stake,Money);deck=settlement.Deck;
   Msg(c,settlement.Message,32,16);Money=settlement.Money;Wait(c,Phase.ResultWait,now);
   // 490B begins here before the final caller wallet redraws at07FF.
  }
  void AfterRound(byte[] c,long now){
   Wallet(c,44,280,300,0xb53e,0xb543);JohnRow5BlackjackScreen.Fill(c,32,16,26,88,7);
   if(Money>=10){Msg(c,0x3d5,32,16);var cur=screen.Cursor;choice.Open(c,639,399,32,56,cur.XByte,cur.Y);Stage=Phase.Replay;}
   else{Msg(c,0x3d4,32,16);Wait(c,Phase.PoorWait,now);}
  }
  void FinishComment(byte[] c,long now){
   if(Money==0){Stage=Phase.Finished;return;}JohnRow5BlackjackScreen.Fill(c,32,16,26,88,7);
   if(Money>unchecked(entryMoney+500)){Msg(c,0x3d6,32,16);Wait(c,Phase.CommentWait,now);}
   else FinishLossComment(c,now);
  }
  void FinishLossComment(byte[] c,long now){
   if(unchecked(Money+500)<entryMoney){Msg(c,0x3d7,32,16);Wait(c,Phase.CommentWait,now);}else Stage=Phase.Finished;
  }
  public bool Key(byte[] c,int key,long now){
   if(Busy||Stage==Phase.Finished)return false;
   if(Stage==Phase.Quantity){if(!input.Key(key))return false;if(input.Confirmed&&input.Value<10){input=new JohnQuantityInput(max,true);keypad.Draw(c,input,ascii);return true;}keypad.Draw(c,input,ascii);if(input.Confirmed){Stake=input.Value;StartRestore(c,quantityBefore,504,288,136,152,Phase.QuantityRestore,now);}return true;}
   if(Stage==Phase.HitStand){poll(100);if(key==27||key==48)return false;int result;bool used=menu.KeyDeferred(c,key,out result);if(used&&result>=0){pending=result;StartRestore(c,menu.RestoreTarget(c),menu.RestoreLeft,menu.RestoreTop,menu.RestoreWidth,menu.RestoreHeight,Phase.MenuRestore,now);}return used;}
   if(Stage==Phase.Replay){poll(100);byte[] visible=(byte[])c.Clone();if(!choice.Key(c,key))return false;if(choice.Outcome==JohnPriceChoice.Result.Waiting)return true;byte[] target=(byte[])c.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)visible[y*640+x]^=7;Array.Copy(visible,c,c.Length);StartRestore(c,target,(choice.X/8)*8,choice.LogicalY+40,144,56,Phase.ReplayRestore,now);return true;}
   if(key!=13&&key!=27&&key!=48)return false;indicator.Complete(c);indicator=null;if(Stage==Phase.ResultWait)AfterRound(c,now);else if(Stage==Phase.PoorWait)FinishComment(c,now);else if(Message==0x3d6)FinishLossComment(c,now);else Stage=Phase.Finished;return true;
  }
  public bool Poll(byte[] c,long now){
   if(Stage==Phase.Quantity||Stage==Phase.Finished)return false;if(Stage==Phase.HitStand||Stage==Phase.Replay){poll(100);return false;}
   if(Stage==Phase.ResultWait){if(indicator==null){Wait(c,Phase.ResultWait,now);return true;}return indicator.Poll(c,now);}if(Stage==Phase.PoorWait||Stage==Phase.CommentWait)return indicator.Poll(c,now);
   if(Stage==Phase.DealWait){if(!clock.CompleteWait(this,now))return false;PlayerDraw(c,now);return true;}
   bool changed=restore.Poll(c,now);if(!restore.Finished)return changed;
   if(Stage==Phase.QuantityRestore){QuantityRestoreWaits=restore.Waits;restore=null;Fmt(c,0xb51c,37,256,max,Stake);JohnRow5BlackjackScreen.Fill(c,32,16,26,88,7);Msg(c,Stake<20?0x3c3:Stake>200?0x3c4:0x3c5,32,16);Money=unchecked(Money-Stake);Wallet(c,44,280,300,0xb52a,0xb52f);clock.BeginWait(this,40,now);Stage=Phase.DealWait;}
   else if(Stage==Phase.MenuRestore){MenuRestoreWaits+=restore.Waits;menu.CompleteDeferredClose(c);restore=null;if(pending==1||next==8)Dealer(c,now);else PlayerDraw(c,now);}
   else if(Stage==Phase.ReplayRestore){restore=null;if(choice.Outcome==JohnPriceChoice.Result.PostedPriceYes)BeginRound(c);else FinishComment(c,now);}return true;
  }
 }
}
