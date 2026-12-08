using System;
namespace Sea2.Prototype
{
 // Source1FD9:6B6F/6A9C/6270 same-fleet branch. Others explicitly remain limits.
 public sealed class JohnFacility1Row3Visit
 {
  readonly Func<string,byte[]> load;readonly Func<byte,byte[]> font;readonly Func<int,int> random;readonly JohnDriverIrqClock clock;
  readonly JohnFacility1Row3Resources resources;readonly JohnPortChatResources chat;readonly byte[] ui;
  readonly System.Collections.Generic.Dictionary<int,byte[]> generatedFaces=new System.Collections.Generic.Dictionary<int,byte[]>();
  JohnRow3GreetingResources greeting;JohnFacility1Resources otherMenus;JohnRow3PaidResources paidText;JohnDrinkResources priceText;JohnPortChatInformation information;JohnPortChatHiringScreen hiringScreen;JohnPriceChoice hiringChoice;
  JohnFacility1MenuScreen otherMenu;JohnRow3PaidVisit paid;JohnPortChatHiringVisit hiring;int otherPhase,pendingRow;bool otherFleet;
  public bool OtherMenuOpen {get{return otherMenu!=null&&otherPhase==2;}}public int OtherSelection {get{return OtherMenuOpen?otherMenu.Selection:-1;}}
  bool emptyExit;byte[] state;JohnPortChatSelection table;JohnCrewHireDialogue dialogue;JohnWindowRestore restore;JohnWaitIndicator indicator;
  public int IndicatorToggles {get{return indicator==null?0:indicator.Toggles;}}
  public bool Finished {get;private set;}public bool Waiting {get{return otherPhase==0?dialogue!=null&&restore==null:otherPhase==1||otherPhase==7||otherPhase==8||otherPhase==4||otherPhase==5||otherPhase==6&&(hiring.Stage==JohnPortChatHiringVisit.Phase.PlayerWait||hiring.Stage==JohnPortChatHiringVisit.Phase.ResponseWait);}}
  public bool Restoring {get{return restore!=null||(table!=null&&table.Restoring)||otherPhase==6&&(hiring.Stage==JohnPortChatHiringVisit.Phase.PlayerRestore||hiring.Stage==JohnPortChatHiringVisit.Phase.ChoiceRestore);}}
  public int MessageId {get;private set;}public int SelectedActor {get;private set;}
  public int Replies {get;private set;}public bool TableOpen {get{return table!=null&&!table.Finished;}}
  public byte[] State {get{return (byte[])state.Clone();}}
  public JohnFacility1Row3Visit(byte[] retained,byte[] canvas,Func<string,byte[]> loader,Func<byte,byte[]> ascii,Func<int,int> sharedRandom,JohnDriverIrqClock sharedClock)
  {
   if(retained==null||retained.Length!=65536||loader==null||sharedRandom==null||sharedClock==null||sharedClock.Busy)throw new ArgumentException("Row3 shared state/clock");
   state=(byte[])retained.Clone();load=loader;font=ascii;random=sharedRandom;clock=sharedClock;SelectedActor=-1;
   chat=new JohnPortChatResources(load("john-port-chat.bytes"));resources=new JohnFacility1Row3Resources(load("john-row3-samefleet.bytes"),chat);ui=load("john-dialogue-ui.bytes");
   var roster=new JohnPortChatRoster(state,true);if(roster.Sentinel||roster.Count==0){state=roster.State;OpenEmpty(canvas);return;}
   int player=state[0xc2ce]|state[0xc2cf]<<8;if(player<0x12b6||player>0x12b6+119*50)throw new NotSupportedException("Row3 player pointer");
   JohnGeneratedPortraits generated=null;
   foreach(int actor in roster.Actors){int p=0x12b6+50*actor,face=state[p+26]|state[p+27]<<8;if(state[p+44]!=state[player+44]){if(state[p+44]>=160&&state[p+44]!=255)throw new NotSupportedException("Row3 ordinary DS08DE index16..25 is an implementation limit");PreflightOther(actor);}resources.TableRow(state,actor);
    // Original7D39 dispatches by face high bits;7C95 uses actor+31h style, no rand7.
    if((face&0xc000)!=0){if(generated==null)generated=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));generatedFaces.Add(actor,generated.Portrait((ushort)face,state[p+0x31]&15));}
    else if(face!=31)generatedFaces.Add(actor,FixedPortrait(face));}
   NewTable(canvas);
  }
  void PreflightOther(int actor)
  {
   if(otherMenus==null){otherMenus=new JohnFacility1Resources(load("../Facility1Resources/facility1-resources.bytes"));paidText=new JohnRow3PaidResources(load("john-row3-paid.bytes"));priceText=new JohnDrinkResources(load("john-drink-resources.bytes"));information=new JohnPortChatInformation(load("john-port-chat-information.bytes"));hiringScreen=new JohnPortChatHiringScreen(ui,load("john-port-chat-hiring.bytes"),load("john-facility-entrances.bytes"));hiringScreen.LoadLoyaltyGate(load("john-row3-hiring-gate.bytes"),font);hiringChoice=new JohnPriceChoice(load("john-price-choice.bytes"));greeting=new JohnRow3GreetingResources(load("john-row3-greeting.bytes"),load("john-city-npc-remaining.bytes"));}
   byte[] trial=(byte[])state.Clone();int p=0x12b6+50*actor;trial[0xaeea]=(byte)p;trial[0xaeeb]=(byte)(p>>8);trial[0xbb38]=(byte)actor;trial[0xaef0]=1;trial[0xaef1]=0;
   JohnRow3PaidVisit.Preflight(trial,actor);information.Preflight(trial,actor);JohnPortChatHiringVisit.Preflight(trial,actor,hiringScreen,font);
   var scratch=new byte[307200];var m=new JohnFacility1MenuScreen(ui,otherMenus);m.OpenRow3Rows(scratch,otherMenus.MenuRows(12));
   // All possible paid pages preflight before shared RNG/canvas publication.
   var page=new JohnCrewHireDialogue(load,font,OtherGlyph);byte[] face=FixedPortrait(31);page.Open(scratch,trial,false,chat.Message(0x35b),actor,face);page.Replace(scratch,chat.Message(0x35c));foreach(int id in new[]{0x4c,0x2c,0x2d,0x35d})page.Replace(scratch,paidText.Message(id));for(int i=0;i<5;i++)page.Replace(scratch,paidText.Hint(i));if(state[p+44]<60||state[p+44]>=70){page.Replace(scratch,greeting.Message(0x29));page.Replace(scratch,greeting.Description(state,actor,otherMenus.MenuRows(11)));}
  }
  byte[] OtherGlyph(int code){try{return paidText.Glyph(code);}catch(NotSupportedException){try{return chat.Glyph(code);}catch(NotSupportedException){try{return information.Glyph(code);}catch(NotSupportedException){try{return greeting.Glyph(code);}catch(NotSupportedException){try{return otherMenus.Glyph(code);}catch(NotSupportedException){return resources.Glyph(code);}}}}}}
  void OtherWait(byte[] canvas){indicator=new JohnWaitIndicator(ui,canvas,31,56,dialogue.Cursor.XByte,dialogue.Cursor.Y,clock);}
  void OpenOtherMenu(byte[] canvas){otherMenu=new JohnFacility1MenuScreen(ui,otherMenus);otherMenu.OpenRow3Rows(canvas,otherMenus.MenuRows(12));otherPhase=2;}
  void OuterRestore(byte[] canvas,long now){otherPhase=0;otherMenu=null;restore=new JohnWindowRestore(dialogue.RestoredTarget(canvas),160,232,312,144,(state[0xca4]&1)!=0,clock);restore.Poll(canvas,now);if(restore.Finished)CompletePanel(canvas);}
  bool PollOther(byte[] canvas,int key,long now)
  {
   if(otherPhase==1||otherPhase==7||otherPhase==8||otherPhase==4||otherPhase==5){if(key!=13&&key!=27&&key!=48)return indicator.Poll(canvas,now);indicator.Complete(canvas);indicator=null;
    if(otherPhase==7){MessageId=state[0x12b6+50*SelectedActor+44]==255?0x2b:0x2a;dialogue.Replace(canvas,greeting.Description(state,SelectedActor,otherMenus.MenuRows(11)));OtherWait(canvas);otherPhase=8;return true;}
    if(otherPhase==1){state[0xaef0]=1;state[0xaef1]=0;OpenOtherMenu(canvas);return true;}
    if(otherPhase==4){paid.Acknowledge(key);state=paid.State;if(!paid.Finished){MessageId=paid.MessageId;dialogue.Replace(canvas,paid.Page);OtherWait(canvas);return true;}paid=null;}
    OpenOtherMenu(canvas);return true;
   }
   if(otherPhase==2){random(100);int row;if(key!=13&&key!=27&&key!=48)return otherMenu.Key(canvas,key,out row);
    if(key==13){if(otherMenu.Selection==0)JohnRow3PaidVisit.Preflight(state,SelectedActor);else if(otherMenu.Selection==1)information.Preflight(state,SelectedActor);else JohnPortChatHiringVisit.Preflight(state,SelectedActor,hiringScreen,font);}
    otherMenu.KeyDeferred(canvas,key,out pendingRow);restore=new JohnWindowRestore(otherMenu.RestoreTarget(canvas),otherMenu.RestoreLeft,otherMenu.RestoreTop,otherMenu.RestoreWidth,otherMenu.RestoreHeight,(state[0xca4]&1)!=0,clock);otherPhase=3;restore.Poll(canvas,now);return true;
   }
   if(otherPhase==3){bool changed=restore.Poll(canvas,now);if(!restore.Finished)return changed;otherMenu.CompleteDeferredClose(canvas);otherMenu=null;restore=null;
    // Original4556 cleanup applies even to selectorFF/cancellation.
    state[0xa14c]=state[0xa14d]=0;state[0xa15e]=16;state[0xa15f]=0;state[0x8a28]=15;
    if(pendingRow==255){OuterRestore(canvas,now);return true;}
    if(pendingRow==0){paid=new JohnRow3PaidVisit(state,SelectedActor,paidText,priceText);state=paid.State;if(paid.MessageId!=0x4c)JohnMoneyDisplay.Draw(canvas,BitConverter.ToUInt32(state,0x12ae),font);MessageId=paid.MessageId;dialogue.Replace(canvas,paid.Page);OtherWait(canvas);otherPhase=4;}
    else if(pendingRow==1){int port=information.ChoosePort(random);dialogue.Replace(canvas,information.FormatForPort(state,port));OtherWait(canvas);otherPhase=5;}
    else {hiring=new JohnPortChatHiringVisit(state,canvas,ui,SelectedActor,hiringScreen,hiringChoice,font,random,clock,true);state=hiring.State();otherPhase=6;}return true;
   }
   bool used=hiring.Poll(canvas,key,now);state=hiring.State();if(hiring.Finished){bool exit=hiring.Hired;hiring=null;if(exit)OuterRestore(canvas,now);else OpenOtherMenu(canvas);}return used;
  }
  byte[] FixedPortrait(int face)
  {
   byte[] bank,pixels=new byte[5120];int offset;string identity;
   if(face==0||face==18||face==31){bank=load("john-slot7-ui.bytes");identity="f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9";offset=56+136*112+(face==0?0:face==18?1:2)*5120;}
   else if(face==44){bank=load("john-port-chat-portraits.bytes");identity="1921e4a4356fef1e2b1a687ca74dde0ee037e1b5f73c134a85a3cf1ca8549e37";offset=10;}
   else throw new NotSupportedException("Row3 fixed portrait outside retained0/18/31/44 is an implementation limit");
   using(var h=System.Security.Cryptography.SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!=identity)throw new System.IO.InvalidDataException("Row3 fixed portrait source identity");
   Array.Copy(bank,offset,pixels,0,5120);return pixels;
  }
  void OpenEmpty(byte[] canvas)
  {
   // Source6B00: sentinel OR zero count;26/27 ends the visit, never rebuilds3048.
   emptyExit=true;resources.LoadEmpty(load("john-row3-empty.bytes"));MessageId=state[0xaee8]>=50?0x26:0x27;
   int actor=MessageId==0x26?255:JohnCrewHireDialogue.ClerkActor(state);byte[] face=null;JohnGeneratedPortraits generated=null;
   if(actor==255)generated=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));
   else {int p=0x12b6+50*actor,f=state[p+26]|state[p+27]<<8;if((f&0xc000)!=0)face=new JohnGeneratedPortraits(load("john-generated-portraits.bytes")).Portrait((ushort)f,state[p+0x31]&15);else if(f!=31)face=FixedPortrait(f);}
   dialogue=new JohnCrewHireDialogue(load,font,resources.Glyph);
   if(actor==255){ushort f=(ushort)(random(0x3fff)|0xc000);int style=random(7);face=generated.Portrait(f,style);}
   dialogue.Open(canvas,state,false,resources.Message(MessageId),actor,face);indicator=new JohnWaitIndicator(ui,canvas,31,56,dialogue.Cursor.XByte,dialogue.Cursor.Y,clock);
  }
  void CompletePanel(byte[] canvas){dialogue.CompleteRestore();dialogue=null;restore=null;if(emptyExit)Finished=true;else NewTable(canvas);}
  void NewTable(byte[] canvas){table=new JohnPortChatSelection(state,canvas,ui,chat,random,clock,true,a=>resources.TableRow(state,a),resources.Glyph);state=table.State;SelectedActor=-1;MessageId=0;}
  public bool Poll(byte[] canvas,int key,long now)
  {
   if(Finished)return false;
   if(otherPhase!=0)return PollOther(canvas,key,now);
   if(restore!=null){bool changed=restore.Poll(canvas,now);if(restore.Finished){CompletePanel(canvas);}return changed;}
   if(dialogue!=null){if(key!=13&&key!=27&&key!=48)return indicator.Poll(canvas,now);indicator.Complete(canvas);indicator=null;restore=new JohnWindowRestore(dialogue.RestoredTarget(canvas),160,232,312,144,(state[0xca4]&1)!=0,clock);restore.Poll(canvas,now);if(restore.Finished){CompletePanel(canvas);}return true;}
   bool drew=table.Poll(canvas,key,now);if(!table.Finished)return drew;
   state=table.State;SelectedActor=table.SelectedActor;if(SelectedActor<0){Finished=true;return true;}
   int pointer=0x12b6+50*SelectedActor;state[0xaeea]=(byte)pointer;state[0xaeeb]=(byte)(pointer>>8);state[0xbb38]=(byte)SelectedActor;state[0xaef0]=0;state[0xaef1]=0;
   int playerPointer=state[0xc2ce]|state[0xc2cf]<<8;otherFleet=state[pointer+44]!=state[playerPointer+44];bool ordinaryGreeting=otherFleet&&(state[pointer+44]<60||state[pointer+44]>=70);MessageId=otherFleet?(ordinaryGreeting?0x29:0x35b+random(2)):0x86+random(3);dialogue=new JohnCrewHireDialogue(load,font,otherFleet?new Func<int,byte[]>(OtherGlyph):resources.Glyph);byte[] face;generatedFaces.TryGetValue(SelectedActor,out face);dialogue.Open(canvas,state,false,otherFleet?(ordinaryGreeting?greeting.Message(MessageId):chat.Message(MessageId)):resources.Message(MessageId),SelectedActor,face);if(otherFleet)otherPhase=ordinaryGreeting?7:1;indicator=new JohnWaitIndicator(ui,canvas,31,56,dialogue.Cursor.XByte,dialogue.Cursor.Y,clock);table=null;Replies++;return true;
  }
 }
}
