using System;
namespace Sea2.Prototype
{
    // Bounded actual-roster TABLE86 selection owner. Conversation/header follows separately.
    public sealed class JohnPortChatSelection
    {
        readonly JohnPortChatTableScreen screen;
        readonly JohnDriverIrqClock clock;readonly Func<int,int> random;
        readonly byte[] state;readonly int[] actors;
        JohnWindowRestore restore;int pending;
        public bool Restoring {get{return restore!=null&&!Finished;}}
        public bool Finished {get;private set;}
        public int SelectedActor {get;private set;}
        public int RestoreWaits {get{return restore==null?0:restore.Waits;}}
        public int PollDraws {get;private set;}
        public int Selection {get{return screen.Selection;}}
        public byte[] State {get{return (byte[])state.Clone();}}
        public JohnPortChatSelection(byte[] retained,byte[] canvas,byte[] ui,JohnPortChatResources text,JohnSourceRandom sharedRandom,JohnDriverIrqClock sharedClock)
            :this(retained,canvas,ui,text,sharedRandom==null?null:new Func<int,int>(sharedRandom.Next),sharedClock){}
        public JohnPortChatSelection(byte[] retained,byte[] canvas,byte[] ui,JohnPortChatResources text,Func<int,int> sharedRandom,JohnDriverIrqClock sharedClock,bool selectFlagged=false,Func<int,byte[]> row=null,Func<int,byte[]> glyph=null)
        {
            if(sharedRandom==null||sharedClock==null||sharedClock.Busy)throw new InvalidOperationException("Shared poll/IRQ owners required");
            var roster=new JohnPortChatRoster(retained,selectFlagged);if(roster.Sentinel||roster.Count==0)throw new NotSupportedException("Source8C86 zero/FF dialogue not connected in selection owner");
            state=roster.State;actors=roster.Actors;clock=sharedClock;random=sharedRandom;screen=new JohnPortChatTableScreen(ui,text,row,glyph);
            screen.Open(canvas,actors,state[0xa162]|state[0xa163]<<8,state[0x8a25]);SelectedActor=-1;
        }
        // One original5A24 outer poll, includingkey0; no original DOS cadence claim.
        // Caller must serialize input and idle through this method, never draw twice per poll.
        public bool Poll(byte[] canvas,int key,long now)
        {
            if(Finished)return false;
            if(restore!=null){bool changed=restore.Poll(canvas,now);if(restore.Finished){screen.CompleteRestore();SelectedActor=pending==65535?-1:actors[pending];Finished=true;}return changed;}
            random(100);PollDraws++;
            int result;if(!screen.Key(canvas,key,out result))return false;
            if(result<0)return true;
            pending=result;restore=new JohnWindowRestore(screen.RestoredTarget(canvas),400,72,240,200,(state[0xca4]&1)!=0,clock);
            restore.Poll(canvas,now);return true;
        }
    }
}
