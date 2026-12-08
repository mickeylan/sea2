using System;
namespace Sea2.Prototype
{
 // Source7701 nonzero-cash picture/selector/cancel lifecycle. Game rounds remain separate owners.
 public sealed class JohnFacility1Row5Visit
 {
  public enum Phase { EntryBlack,EntryPicture,Menu,MenuRestore,Opening,ExitBlack,ExitPicture,PoorWait,PoorRestore,Finished,Limit }
  public Phase Stage {get;private set;}public string Blocker {get;private set;}
  readonly JohnRow5GameData gameData;public byte[] GameData {get{return gameData==null?null:gameData.Snapshot;}}
  JohnCrewHireDialogue poorDialogue;JohnWaitIndicator poorIndicator;public int PoorRestoreWaits {get;private set;}public int PoorIndicatorToggles {get{return poorIndicator==null?0:poorIndicator.Toggles;}}
  readonly byte[] saved;byte[] state;readonly JohnFacility1Row5Resources resources;readonly JohnFacility1MenuScreen menu;
  readonly Func<int,byte[]> font;readonly JohnDriverIrqClock clock;readonly Func<int,int> random,sourceRandom;readonly Func<string,byte[]> load;JohnRow5OpeningVisit opening;JohnPaletteTransition palette;JohnWindowRestore restore;int pending;
  public bool Busy {get{return Stage==Phase.Opening?opening.Busy:Stage!=Phase.Menu&&Stage!=Phase.PoorWait&&Stage!=Phase.Finished&&Stage!=Phase.Limit;}}
  public int Selection {get{return opening==null?(menu==null?-1:menu.Selection):opening.Selection;}}public JohnRow5OpeningVisit OpeningOwner {get{return opening;}}public int DeclinedGames {get;private set;}public int MenuRestoreWaits {get;private set;}
  public bool Numeric {get{return opening!=null&&(opening.DiceOwner!=null?opening.DiceOwner.Numeric:opening.RoundOwner!=null&&opening.RoundOwner.Stage==JohnRow5BlackjackVisit.Phase.Quantity);}}
  public bool ReleaseInput(byte[] canvas,bool released,long now){if(Stage!=Phase.Opening)return false;bool changed=opening.ReleaseInput(canvas,released,now);if(changed)state=opening.State;return changed;}
  public byte[] State {get{return (byte[])state.Clone();}}
  public JohnFacility1Row5Visit(byte[] retained,byte[] canvas,Func<string,byte[]> load,JohnDriverIrqClock sharedClock,Func<int,int> pollRandom,Func<int,int> gameRandom=null,Func<int,byte[]> asciiGlyph=null)
  {
   if(retained==null||retained.Length!=65536||canvas==null||canvas.Length!=307200||load==null||sharedClock==null||sharedClock.Busy||pollRandom==null)throw new ArgumentException("Row5 retained owners");
   this.load=load;font=asciiGlyph;sourceRandom=gameRandom;state=(byte[])retained.Clone();saved=(byte[])canvas.Clone();clock=sharedClock;random=pollRandom;resources=new JohnFacility1Row5Resources(load("john-row5-resources.bytes"));
   if((state[0x12ae]|state[0x12af]|state[0x12b0]|state[0x12b1])==0){
    if(sourceRandom==null||font==null)throw new NotSupportedException("Row5 zero-cash shared game RNG/font owner missing");var portraits=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));byte[] message=resources.Message(0x3f2),ui=load("john-dialogue-ui.bytes");poorDialogue=new JohnCrewHireDialogue(load,c=>font(c),resources.Glyph);
    // Preflight the complete lower panel before consuming source7E15's two draws.
    byte[] scratch=(byte[])canvas.Clone();poorDialogue.Open(scratch,state,false,message,255,portraits.Portrait(0xc000,0));poorDialogue.CompleteRestore();ushort face=(ushort)(sourceRandom(0x3fff)|0xc000);int style=sourceRandom(7);poorDialogue.Open(canvas,state,false,message,255,portraits.Portrait(face,style));poorIndicator=new JohnWaitIndicator(ui,canvas,31,56,poorDialogue.Cursor.XByte,poorDialogue.Cursor.Y,clock);Stage=Phase.PoorWait;return;
   }
   gameData=new JohnRow5GameData(resources);
   menu=new JohnFacility1MenuScreen(load("john-dialogue-ui.bytes"),id=>resources.MenuRows(),resources.Glyph);
   // Prevalidate source labels and geometry on a private canvas before any IRQ/palette ownership.
   byte[] test=(byte[])canvas.Clone();resources.DrawPicture(test);menu.OpenRow5Rows(test,resources.MenuRows());menu.Close(test);
   palette=new JohnPaletteTransition(state,new byte[48],clock);Stage=Phase.EntryBlack;
  }
  void Fade(byte[] target,Phase phase){palette=new JohnPaletteTransition(state,target,clock);Stage=phase;}
  byte[] Target(){var target=new byte[48];Array.Copy(state,0x8c36,target,0,48);return target;}
  public bool Poll(byte[] canvas,long now)
  {
   if(Stage==Phase.PoorWait)return poorIndicator.Poll(canvas,now);
   if(Stage==Phase.PoorRestore){bool changed=restore.Poll(canvas,now);PoorRestoreWaits=restore.Waits;if(restore.Finished){poorDialogue.CompleteRestore();poorDialogue=null;restore=null;Stage=Phase.Finished;}return changed;}
   if(Stage==Phase.Opening){bool changed=opening.Poll(canvas,now);state=opening.State;if(opening.Stage==JohnRow5OpeningVisit.Phase.Limit){Blocker=opening.Blocker;Stage=Phase.Limit;return true;}if(opening.Stage==JohnRow5OpeningVisit.Phase.Finished){if(opening.RoundOwner==null&&opening.DiceOwner==null)DeclinedGames++;opening=null;Fade(new byte[48],Phase.EntryBlack);return true;}return changed;}
   if(Stage==Phase.Menu){random(100);return false;}
   if(Stage==Phase.MenuRestore){bool changed=restore.Poll(canvas,now);MenuRestoreWaits=restore.Waits;if(!restore.Finished)return changed;menu.CompleteDeferredClose(canvas);restore=null;
    if(pending!=255){if(sourceRandom==null){Blocker="Row5 game shared RNG owner missing";Stage=Phase.Limit;return true;}opening=new JohnRow5OpeningVisit(state,canvas,pending,load,clock,sourceRandom,random,font,gameData);state=opening.State;Stage=Phase.Opening;return true;}
    Fade(new byte[48],Phase.ExitBlack);return true;
   }
   if(!Busy)return false;
   palette.Poll(now);state=palette.State();if(!palette.Finished)return true;
   if(Stage==Phase.EntryBlack){resources.DrawPicture(canvas);Fade(Target(),Phase.EntryPicture);return true;}
   if(Stage==Phase.EntryPicture){palette=null;menu.OpenRow5Rows(canvas,resources.MenuRows());Stage=Phase.Menu;return true;}
   if(Stage==Phase.ExitBlack){Array.Copy(saved,canvas,saved.Length);Fade(Target(),Phase.ExitPicture);return true;}
   if(Stage==Phase.ExitPicture){palette=null;Stage=Phase.Finished;return true;}return false;
  }
  public bool Key(byte[] canvas,int key,long now)
  {
   if(Stage==Phase.PoorWait){if(key!=13&&key!=27&&key!=48)return false;poorIndicator.Complete(canvas);poorIndicator=null;restore=new JohnWindowRestore(poorDialogue.RestoredTarget(canvas),160,232,312,144,(state[0xca4]&1)!=0,clock);Stage=Phase.PoorRestore;Poll(canvas,now);return true;}
   if(Stage==Phase.Opening){bool handled=opening.Key(canvas,key,now);state=opening.State;return handled;}
   if(Stage!=Phase.Menu)return false;random(100);int result;bool used=menu.KeyDeferred(canvas,key,out result);if(!used||result<0)return used;
   pending=result;restore=new JohnWindowRestore(menu.RestoreTarget(canvas),480,menu.RestoreTop,menu.RestoreWidth,menu.RestoreHeight,(state[0xca4]&1)!=0,clock);Stage=Phase.MenuRestore;restore.Poll(canvas,now);MenuRestoreWaits=restore.Waits;return true;
  }
 }
}
