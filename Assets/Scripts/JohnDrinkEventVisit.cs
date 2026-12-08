using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // 6009 positive-drink continuation: intro490B, downstream pages, one796D.
    // Special5E71 pages share this panel; unsupported dynamic glyphs refuse before payment.
    public sealed class JohnDrinkEventVisit
    {
        public enum Phase { Wait,Restore,Finished }
        public Phase Stage {get;private set;}
        public bool Busy {get{return Stage==Phase.Restore;}}
        public int Message {get;private set;}
        public JohnWindowRestore RestoreOwner {get{return restore;}}
        readonly byte[] state,ui;readonly JohnDriverIrqClock clock;readonly Func<int,int> random;
        readonly JohnDrinkDialogue screen;readonly JohnDrinkPages pages;readonly JohnFacility1EventFlow flow;
        JohnWaitIndicator indicator;JohnWindowRestore restore;Action<byte[]> afterWait;
        Queue<byte[]> pending=new Queue<byte[]>();
        int W(int at){return state[at]|state[at+1]<<8;}
        public byte[] State(){return (byte[])state.Clone();}
        public static void Preflight(byte[] ds,byte[] canvas,JohnDrinkDialogue renderer,JohnDrinkPages source,int inheritedLineStep=24)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200)throw new ArgumentException("Drink DS/canvas");
            if(ds[0xcae]!=0||ds[0x12b5]!=0||(ds[0xc2ce]|ds[0xc2cf]<<8)!=0x12b6)throw new NotSupportedException("Drink measured John0/port0 domain");
            // 6169 compares W[W[C2DC]]; newline4965 inherits W[8A1E].
            // Renderer state is separate from economic DS (see JohnPortChatVisit).
            // B5CE->869F ends888B setting18h; explicit callers must retain it.
            if((ds[0xc2dc]|ds[0xc2dd]<<8)!=0x6a80||inheritedLineStep!=24)throw new NotSupportedException("Drink measured port-scale pointer/line-step domain");
            if(renderer==null||source==null||renderer.IsOpen)throw new InvalidOperationException("Drink preflight requires fresh panel owner");
            byte[] check=(byte[])canvas.Clone();
            // Preflight all reachable presentation without shared RNG/clock/DS writes.
            renderer.Open(check,0xc000,0,source.Intro(0x24,0,ds),24);
            try {
            foreach(int id in new[]{0x84,0x85})for(int c=0;c<3;c++)renderer.Replace(check,source.Intro(id,c,ds),24);
            byte[][] special=ds[0xd5e]!=0?source.Special(ds):new byte[0][];
            if(special.Length!=0)foreach(byte[] text in special)renderer.Replace(check,text,24);
            else if(ds[0xd5e]==0&&(ds[0xd62]&3)!=0&&(ds[0xd62]&4)==0)renderer.Replace(check,source.Request(ds),24);
            else
            {
                for(int i=0;i<7;i++)renderer.Replace(check,source.ItemHint(i),24);
                for(int p=0;p<5;p++)if((ds[0x5f54+22*p+21]&16)==0)foreach(byte[] text in source.PortHint(ds,p))renderer.Replace(check,text,24);
                var categories=new HashSet<int>();for(int s=0;s<10;s++)for(int j=0;j<5;j++){int c=ds[0x52d4+30*s+22+j];if(c!=255)categories.Add(c);}
                foreach(int c in categories)for(int i=0;i<8;i++)renderer.Replace(check,source.CategoryHint(c,i),24);
            }
            } finally {renderer.CompleteRestore();}
        }
        public JohnDrinkEventVisit(byte[] ds,byte[] canvas,ushort scale,byte[] primitives,JohnDrinkDialogue renderer,JohnDrinkPages source,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,int inheritedLineStep=24)
        {
            if(renderer==null||source==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Drink event owners");
            Preflight(ds,canvas,renderer,source,inheritedLineStep);state=(byte[])ds.Clone();ui=(byte[])primitives.Clone();clock=sharedClock;random=sharedRandom;screen=renderer;pages=source;
            int scores=0x125a+14*state[0x12b5];flow=new JohnFacility1EventFlow(scale,(ushort)W(0x6a80),state[0xd5e],state[0xd62],state[W(0xc2ce)+35],new ushort[]{(ushort)W(scores),(ushort)W(scores+2),(ushort)W(scores+4)});
            int face=Draw(0x3fff)|0xc000,style=Draw(7);screen.Open(canvas,(ushort)face,style,pages.Intro(flow.IntroMessage,flow.LeadingCategory,state),24);Message=flow.IntroMessage;Wait(canvas,Route);
        }
        int Draw(int bound){int n=random(bound);if(n<0||(bound==0?n!=0:n>=bound))throw new InvalidOperationException("Drink random result");return n;}
        void Wait(byte[] c,Action<byte[]> next){indicator=new JohnWaitIndicator(ui,c,31,56,screen.Cursor.XByte,screen.Cursor.Y,clock);afterWait=next;Stage=Phase.Wait;}
        void Route(byte[] c)
        {
            flow.CompleteIntro(Draw,delegate(int i){return state[0x117a+32*i+3];});
            if(flow.Stage==JohnFacility1EventStage.Special25C01)
            {
                byte[][] special=pages.Special(state);
                if(special.Length!=0){foreach(byte[] text in special)pending.Enqueue(text);Show(c);return;}
                flow.Complete25C01(0,Draw,delegate(int i){return state[0x117a+32*i+3];});
            }
            if(flow.Stage==JohnFacility1EventStage.Special25D56){pending.Enqueue(pages.Request(state));Show(c);return;}
            if(flow.Stage==JohnFacility1EventStage.Hint25And28)pending.Enqueue(pages.ItemHint(flow.HintIndex));
            else
            {
                var route=new JohnDrinkRumorRoute(state,Draw,flow.Stage==JohnFacility1EventStage.Fallback25BA4);
                if(route.Page==JohnDrinkRumorRoute.Kind.Port)foreach(byte[] p in pages.PortHint(state,route.Port))pending.Enqueue(p);
                else if(route.Page==JohnDrinkRumorRoute.Kind.Category)pending.Enqueue(pages.CategoryHint(route.Category,route.Candidate));
            }
            Show(c);
        }
        void Show(byte[] c)
        {
            if(pending.Count>0){screen.Replace(c,pending.Dequeue(),24);Message=-1;Wait(c,Show);return;}
            if(flow.Stage==JohnFacility1EventStage.Special25D56){flow.Complete25D56(state[0xd62]);state[0xd62]=flow.D62;}
            else if(flow.Stage==JohnFacility1EventStage.Special25C01)flow.Complete25C01(1,Draw,delegate(int i){return state[0x117a+32*i+3];});
            else flow.CompleteDownstream();
            byte[] target=screen.RestoredTarget(c);restore=new JohnWindowRestore(target,160,232,312,144,(state[0xca4]&1)!=0,clock);Stage=Phase.Restore;
            if(restore.Finished){for(int y=232;y<376;y++)Array.Copy(target,y*640+160,c,y*640+160,312);Finish();}
        }
        void Finish(){screen.CompleteRestore();Stage=Phase.Finished;}
        public bool Key(byte[] canvas,int key)
        {
            if(Stage!=Phase.Wait||(key!=13&&key!=27&&key!=48))return false;
            indicator.Complete(canvas);indicator=null;Action<byte[]> done=afterWait;afterWait=null;done(canvas);return true;
        }
        public bool Poll(byte[] canvas,long now)
        {
            if(Stage==Phase.Wait)return indicator.Poll(canvas,now);
            if(Stage!=Phase.Restore)return false;bool changed=restore.Poll(canvas,now);if(restore.Finished){Finish();return true;}return changed;
        }
    }
}
