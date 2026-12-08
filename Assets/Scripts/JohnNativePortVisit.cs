using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // Connected8993: automatic training precedes hint/MENU9. The factory
    // preflights the entire supported roster before entry mutation/shared RNG.
    // Missing presentation domains refuse atomically, never skip valid events.
    public sealed class JohnNativePortVisit
    {
        readonly byte[] state;
        readonly JohnNativePortResources source;
        readonly JohnPostedQuoteScreen text;
        readonly JohnFacility1MenuScreen menu;
        JohnWaitIndicator hintIndicator;
        readonly byte[] uiBank;readonly JohnDriverIrqClock entryClock;
        JohnNativePortTrainingVisit training;
        public bool TrainingOpen {get{return training!=null;}}
        public bool TrainingWaiting {get{return training!=null&&training.Stage==JohnNativePortTrainingVisit.Phase.Wait;}}
        public bool TrainingRestoring {get{return training!=null&&training.Restoring;}}
        public int HintToggles {get{return hintIndicator==null?0:hintIndicator.Toggles;}}
        public bool WaitingHint { get; private set; }
        public bool Finished { get; private set; }
        public int Selection { get { return training!=null?training.Selection:menu.Selection; } }
        public int DisabledMask { get { return menu.DisabledMask; } }
        public int RosterCount { get; private set; }
        static int W(byte[] s,int a){return s[a&65535]|s[(a+1)&65535]<<8;}
        static void P(byte[] s,int a,int n){s[a&65535]=(byte)n;s[(a+1)&65535]=(byte)(n>>8);}
        static List<int> Roster(byte[] s)
        {
            var list=new List<int>();int actor=s[0x12b5];bool captain=false;
            for(int i=0;i<10;i++)if(s[0x52d4+30*i+0x1b]==actor){captain=true;break;}
            if(!captain)list.Add(actor);
            for(int i=0;i<30;i++){int id=s[0x2e1b+i];if(id!=255&&s[0x12b6+50*id+0x2e]>2)list.Add(id);}
            return list;
        }
        public JohnNativePortVisit(byte[] retained,byte[] canvas,byte[] ui,JohnNativePortResources resources,Func<int,int> random,JohnDriverIrqClock sharedClock=null,Func<byte[],int[],JohnNativePortTrainingVisit> createTraining=null)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(resources==null||random==null)throw new ArgumentNullException();
            if(retained[0xcae]!=0)throw new NotSupportedException("Native port0 only; other port handlers unclosed");
            var roster=Roster(retained);
            bool needsTraining=false;foreach(int actor in roster)if(retained[0x12b6+50*actor+0x2b]<30)needsTraining=true;
            if(needsTraining&&createTraining==null)throw new NotSupportedException("Native training roster requires original lower56EE portrait owner");
            // Validate the real request stream and menu before any source draw.
            source=resources;uiBank=ui;entryClock=sharedClock;text=new JohnPostedQuoteScreen(ui);
            menu=new JohnFacility1MenuScreen(ui,delegate(int id){if(id!=9)throw new NotSupportedException("Native MENU9 only");return source.MenuRows();},source.Glyph);
            state=(byte[])retained.Clone();if(needsTraining)training=createTraining(state,roster.ToArray());
            int country=state[0x5f54+0x15]&7,actorAt=W(state,0xc2ce);
            bool hint=state[0xd5e]==0&&(state[0xd62]&3)!=0&&(state[0xd62]&4)==0&&((country^state[(actorAt+0x31)&65535])&15)==0;
            byte[] c=(byte[])canvas.Clone();
            if(hint)
            {
                if(sharedClock==null)throw new NotSupportedException("Original hint490B requires shared driver F1 owner");
                text.DrawPortText(c,source.Message(0x199),source.Glyph,24,null);text.AppendPortText(c,source.Message(0x19a+(state[(actorAt+0x31)&65535]&15)),source.Glyph,24,null);text.AppendPortText(c,source.Message(0x1a0),source.Glyph,24,null);
            }
            else if(W(state,0xde6)==0&&W(state,0xd5c)==0)text.DrawPortText(c,source.Message(0x38),source.Glyph,24,null);
            int hour=state[0x535];
            if(hour<=18||hour>=54)
            {
                int draw=random(3);if(draw<0||draw>=3)throw new InvalidOperationException("Source random3 range");
                if(draw==0&&country<6)
                {
                    int currentActor=0x12b6+50*state[0x12b5],fleetGroup=state[currentActor+0x2c]/10;
                    if((state[(0x117a+32*country+0x12+fleetGroup)&65535]&0x10)!=0)
                        for(int i=0;i<4;i++){int from=0x904+2*(i==3?4:i),to=0xcc8+3*i;state[to]=i==2?(byte)255:unchecked((byte)(state[from]+2));state[to+1]=i==2?(byte)255:unchecked((byte)(state[from+1]+1));state[to+2]=(byte)i;}
                }
            }
            RosterCount=roster.Count;for(int i=0;i<roster.Count;i++)P(state,0x538+2*i,roster[i]);
            if(training!=null){Array.Copy(canvas,c,c.Length);training.Begin(state,c);Array.Copy(training.State(),state,65536);if(training.Finished){training=null;BeginHintOrMenu(c);}}
            else BeginHintOrMenu(c);
            Array.Copy(c,canvas,c.Length);
        }
        void BeginHintOrMenu(byte[] c)
        {
            int actorAt=W(state,0xc2ce),country=state[0x5f54+0x15]&7;
            WaitingHint=state[0xd5e]==0&&(state[0xd62]&3)!=0&&(state[0xd62]&4)==0&&((country^state[(actorAt+0x31)&65535])&15)==0;
            if(WaitingHint){text.DrawPortText(c,source.Message(0x199),source.Glyph,24,null);text.AppendPortText(c,source.Message(0x19a+(state[(actorAt+0x31)&65535]&15)),source.Glyph,24,null);text.AppendPortText(c,source.Message(0x1a0),source.Glyph,24,null);hintIndicator=new JohnWaitIndicator(uiBank,c,32,56,text.LastPortCursor.XByte,text.LastPortCursor.Y,entryClock);}
            else {if(W(state,0xde6)==0&&W(state,0xd5c)==0)text.DrawPortText(c,source.Message(0x38),source.Glyph,24,null);OpenMenu(c);}
        }
        public bool TrainingPointerCaptured {get{return training!=null&&training.PointerCaptured;}}
        public bool TrainingChoice {get{return training!=null&&(training.Stage==JohnNativePortTrainingVisit.Phase.Choice||training.Dragging);}}
        public bool PointerTraining(byte[] c,int x,int logicalY,bool down,bool right,bool held,long now)
        {
            if(training==null)return false;bool changed=training.Pointer(c,x,logicalY,down,right,held,now);Array.Copy(training.State(),state,65536);return changed;
        }
        public bool PollTraining(byte[] c,int key,long now)
        {
            if(training==null)return false;bool changed=training.Poll(c,key,now);Array.Copy(training.State(),state,65536);
            if(training.Finished){training=null;BeginHintOrMenu(c);return true;}return changed;
        }
        void OpenMenu(byte[] c)
        {
            bool capital=false;for(int country=0;country<6;country++)if(state[0x117a+32*country+0xa]==state[0xcae])capital=true;
            if(!capital)P(state,0xa14c,4);
            int count=0,ship=(W(state,0xc2d4)+0x2b)&65535;
            for(int i=0;i<10;i++)if((state[(ship+9*i+8)&65535]&0x30)==0x10)P(state,0x538+2*count++,i);
            if(count==0)state[0xa14c]|=3;
            menu.Open(c,9,false,W(state,0xa14c));
        }
        public bool PollHint(byte[] c,long now){return WaitingHint&&hintIndicator.Poll(c,now);}
        public byte[] State(){return (byte[])state.Clone();}
        public bool Key(byte[] c,int key,out int row,long now=0)
        {
            row=-1;if(Finished||TrainingRestoring)return false;
            if(training!=null)return PollTraining(c,key,now);
            if(WaitingHint){if(key!=13&&key!=27&&key!=48&&key!=32)return false;hintIndicator.Complete(c);state[0xd62]|=2;WaitingHint=false;OpenMenu(c);return true;}
            if(!menu.Key(c,key,out row))return false;
            if(row>=0){P(state,0xa14c,0);if(row==255)Finished=true;}
            return true;
        }
        public bool Click(byte[] c,int x,int y,out int row)
        {
            row=-1;if(Finished||WaitingHint||TrainingOpen)return false;
            if(!menu.Click(c,x,y,out row))return false;
            if(row>=0){P(state,0xa14c,0);if(row==255)Finished=true;}return true;
        }
        public void ResumeMenu(byte[] c,byte[] retained)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Callback retainedDS");
            if(Finished||WaitingHint||menu.IsOpen)throw new InvalidOperationException("Native menu callback owner");
            Array.Copy(retained,state,65536);OpenMenu(c);
        }
        public void ResumeMenu(byte[] c){if(Finished||WaitingHint||menu.IsOpen)throw new InvalidOperationException("Native menu callback owner");OpenMenu(c);}
    }
}
