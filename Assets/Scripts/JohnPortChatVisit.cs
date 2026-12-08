using System;
namespace Sea2.Prototype
{
    // Admitted original FF-fleet conversation/exit and bounded6710 information.
    // Optional connected6978 hiring; unsupported story branches are not source gates.
    public sealed class JohnPortChatVisit
    {
        public enum Phase { Selection,GreetingWait,Menu,MenuRestore,InformationWait,Hiring,PanelRestore,Finished }
        // B5CE->8894->869F ends888B setting18h. 4EE7/4ECF only
        // own mouse nesting, NOT text-state snapshots. Replica retained DS does
        // not model those renderer stores; never use its zero8A1E as line pitch.
        const int SourceLineStep=24;
        readonly byte[] ui;readonly JohnPortChatResources text;readonly JohnPortChatPortraits faces;
        readonly Func<int,int> random;readonly JohnDriverIrqClock clock;
        byte[] state;JohnPortChatSelection selector;JohnPortChatConversationScreen panel;
        JohnWaitIndicator wait;JohnFacility1MenuScreen menu;JohnWindowRestore restore;
        public Phase Stage {get;private set;}
        public bool Finished {get{return Stage==Phase.Finished;}}
        public int SelectedActor {get;private set;}
        public int Selection {get{return Stage==Phase.Selection?selector.Selection:menu==null?-1:menu.Selection;}}
        JohnPortChatInformation information;int pendingMenu=255;bool sameFleet;
        public int GreetingMessage {get;private set;}
        JohnPortChatHiringScreen hiringScreen;JohnPortChatHiringVisit hiring;JohnPriceChoice hiringChoice;Func<byte,byte[]> hiringAscii;
        public JohnPortChatHiringVisit Hiring {get{return hiring;}}
        public void ConnectHiring(byte[] bank,byte[] entranceBank,byte[] choiceBank,Func<byte,byte[]> ascii){var next=new JohnPortChatHiringScreen(ui,bank,entranceBank);next.Preflight(ascii);hiringChoice=new JohnPriceChoice(choiceBank);hiringScreen=next;hiringAscii=ascii;}
        public int InformationPort {get;private set;}
        public void ConnectInformation(byte[] bank){information=new JohnPortChatInformation(bank);}
        public int UnsupportedBusinessRow {get;private set;}
        public int TableRestoreWaits {get;private set;}
        public int MenuRestoreWaits {get;private set;}
        public int PanelRestoreWaits {get;private set;}
        public byte[] State(){return (byte[])state.Clone();}
        public JohnPortChatVisit(byte[] retained,byte[] canvas,byte[] primitives,JohnPortChatResources source,JohnPortChatPortraits portraits,JohnSourceRandom sharedRandom,JohnDriverIrqClock sharedClock)
            :this(retained,canvas,primitives,source,portraits,sharedRandom==null?null:new Func<int,int>(sharedRandom.Next),sharedClock){}
        public JohnPortChatVisit(byte[] retained,byte[] canvas,byte[] primitives,JohnPortChatResources source,JohnPortChatPortraits portraits,Func<int,int> sharedRandom,JohnDriverIrqClock sharedClock)
        {
            if(retained==null||retained.Length!=65536||canvas==null||canvas.Length!=307200||sharedRandom==null||sharedClock==null)throw new ArgumentException("Chat visit inputs");
            var roster=new JohnPortChatRoster(retained);if(roster.Count==0||roster.Sentinel)throw new NotSupportedException("8C86 no-candidate message path not connected");
            int player=retained[0xc2ce]|retained[0xc2cf]<<8;if(player<0||player+44>=65536||retained[player+44]==255)throw new NotSupportedException("Unclosed same-fleet conversation");
            // Implementation boundary only, never change fleets/candidates to admit.
            foreach(int actor in roster.Actors){portraits.Portrait(actor);int fleet=retained[0x12b6+50*actor+44];if(fleet!=255&&fleet!=retained[player+44])throw new NotSupportedException("Other-fleet 8CEB branch not connected");}
            ui=(byte[])primitives.Clone();text=source;faces=portraits;random=sharedRandom;clock=sharedClock;state=(byte[])retained.Clone();
            // Validate future panel/messages/menu before the selector publishes.
            var trial=new JohnPortChatConversationScreen(ui,text,faces);byte[] scratch=(byte[])canvas.Clone();trial.Open(scratch,roster.Actors[0],SourceLineStep);trial.AfterGreeting(scratch);
            var trialMenu=new JohnFacility1MenuScreen(ui,text.MenuRows,text.Glyph);trialMenu.Open(scratch,3,false,0);
            SelectedActor=-1;UnsupportedBusinessRow=-1;BeginSelection(canvas);
        }
        void BeginSelection(byte[] canvas){selector=new JohnPortChatSelection(state,canvas,ui,text,random,clock);state=selector.State;Stage=Phase.Selection;}
        // Exactly one caller poll. Selection delegates zero-key retries/shared RNG.
        public bool Poll(byte[] canvas,int key,long now)
        {
            if(Finished)return false;
            if(Stage==Phase.Selection){
                bool used=selector.Poll(canvas,key,now);if(!selector.Finished)return used;
                TableRestoreWaits+=selector.RestoreWaits;SelectedActor=selector.SelectedActor;state=selector.State;
                if(SelectedActor<0){Stage=Phase.Finished;return true;}
                state[0xb0a2]=(byte)SelectedActor;int p=0x12b6+50*SelectedActor;state[0xbd8c]=(byte)p;state[0xbd8d]=(byte)(p>>8);
                int player=state[0xc2ce]|state[0xc2cf]<<8;sameFleet=state[p+44]==state[player+44];GreetingMessage=sameFleet?0x45+random(3):0x48;
                panel=new JohnPortChatConversationScreen(ui,text,faces);panel.OpenMessage(canvas,SelectedActor,SourceLineStep,GreetingMessage);
                var c=panel.Cursor;wait=new JohnWaitIndicator(ui,canvas,31,56,c.XByte,c.Y,clock);Stage=Phase.GreetingWait;return true;
            }
            if(Stage==Phase.GreetingWait){
                if(key==13||key==27||key==48){wait.Complete(canvas);wait=null;if(sameFleet){StartPanelRestore(canvas,now);return true;}panel.AfterGreeting(canvas);menu=new JohnFacility1MenuScreen(ui,text.MenuRows,text.Glyph);menu.Open(canvas,3,false,0);Stage=Phase.Menu;return true;}
                return wait.Poll(canvas,now);
            }
            if(Stage==Phase.Hiring){bool used=hiring.Poll(canvas,key,now);state=hiring.State();if(hiring.Finished)StartPanelRestore(canvas,now);return used;}
            if(Stage==Phase.InformationWait){
                if(key!=13&&key!=27&&key!=48)return wait.Poll(canvas,now);
                wait.Complete(canvas);wait=null;StartPanelRestore(canvas,now);return true;
            }
            if(Stage==Phase.Menu){
                // Both far pointers are source-proven; only row0's ordinary6710
                // port0 branch is connected. Preflight BEFORE modal/RNG mutation.
                if(key==13){if(menu.Selection==0){if(information==null){UnsupportedBusinessRow=0;return false;}information.Preflight(state,SelectedActor);}else {if(hiringScreen==null){UnsupportedBusinessRow=1;return false;}JohnPortChatHiringVisit.Preflight(state,SelectedActor,hiringScreen,hiringAscii);}}
                if(key!=13&&key!=27&&key!=48){int ignored;return menu.Key(canvas,key,out ignored);}
                pendingMenu=key==13?menu.Selection:255;
                byte[] before=(byte[])canvas.Clone();int result;menu.Key(canvas,key,out result);byte[] target=(byte[])canvas.Clone();Array.Copy(before,canvas,canvas.Length);
                byte[][] rows=text.MenuRows(3);int max=Math.Max(rows[0].Length,rows[1].Length);
                restore=new JohnWindowRestore(target,480,144,(max+5)*8,76,(state[0xca4]&1)!=0,clock);Stage=Phase.MenuRestore;restore.Poll(canvas,now);return true;
            }
            bool changed=restore.Poll(canvas,now);if(!restore.Finished)return changed;
            if(Stage==Phase.MenuRestore){
                MenuRestoreWaits+=restore.Waits;state[0xa14c]=state[0xa14d]=0;state[0xa15e]=16;state[0xa15f]=0;state[0x8a28]=15;
                if(pendingMenu==1){hiring=new JohnPortChatHiringVisit(state,canvas,ui,SelectedActor,hiringScreen,hiringChoice,hiringAscii,random,clock);state=hiring.State();Stage=Phase.Hiring;return true;}
                if(pendingMenu==0){
                    state[0xbb38]=(byte)SelectedActor;int p=0x12b6+50*SelectedActor;state[0xaeea]=(byte)p;state[0xaeeb]=(byte)(p>>8);
                    InformationPort=information.ChoosePort(random);var cursor=information.Draw(canvas,information.FormatForPort(state,InformationPort),SourceLineStep);
                    wait=new JohnWaitIndicator(ui,canvas,31,56,cursor.XByte,cursor.Y,clock);restore=null;Stage=Phase.InformationWait;return true;
                }
                StartPanelRestore(canvas,now);return true;
            }
            PanelRestoreWaits+=restore.Waits;panel.CompleteRestore();panel=null;restore=null;BeginSelection(canvas);return true;
        }
        void StartPanelRestore(byte[] canvas,long now){restore=new JohnWindowRestore(panel.RestoredTarget(canvas),160,232,312,144,(state[0xca4]&1)!=0,clock);Stage=Phase.PanelRestore;restore.Poll(canvas,now);}
    }
}
