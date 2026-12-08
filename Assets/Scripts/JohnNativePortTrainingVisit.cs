using System;
using System.Collections.Generic;
using System.Globalization;
namespace Sea2.Prototype
{
    // 8993 automatic entry event, BEFORE MENU9; not a selectable business row.
    // Portrait resolution is caller-owned and must preflight without drawing RNG.
    public sealed class JohnNativePortTrainingVisit
    {
        public enum Phase { Dormant, Wait, PanelRestore, Choice, ChoiceRestore, DragRestore, Dragging, Finished }
        readonly byte[] ui; readonly JohnNativePortResources source;
        readonly Func<int,byte[]> portrait; readonly JohnGeneratedPortraits generated;
        readonly Func<int,int> random; readonly JohnDriverIrqClock clock;
        readonly Func<JohnCrewHireDialogue> dialogueFactory;
        readonly JohnPriceChoice choice; readonly int[] roster;
        byte[] state; int index,slot,actor,choiceNumber,nextPanel; bool yes;
        JohnCrewHireDialogue dialogue; JohnWaitIndicator indicator; JohnWindowRestore restore;
        public Phase Stage {get;private set;}
        public int Message {get;private set;}
        public int RestoreWaits {get;private set;}
        int grabX,grabY,dragSelection,outlineX=-1,outlineY;
        public bool Dragging {get{return Stage==Phase.Dragging;}}
        public int Selection {get{return Stage==Phase.Choice?choice.Selection:-1;}}
        // Caller samples source logical pointer coordinates at popup creation.
        public Func<int[]> PointerPosition {get;set;}
        public bool PointerCaptured {get;private set;}
        public bool Finished {get{return Stage==Phase.Finished;}}
        public bool Restoring {get{return Stage==Phase.PanelRestore||Stage==Phase.ChoiceRestore||Stage==Phase.DragRestore;}}
        public byte[] State(){return (byte[])state.Clone();}
        public static JohnNativePortTrainingVisit Create(byte[] retained,int[] actors,Func<string,byte[]> load,Func<byte,byte[]> ascii,JohnNativePortResources resources,Func<int,int> random,JohnDriverIrqClock clock)
        {
            var generated=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));
            Func<int,byte[]> face=delegate(int a)
            {
                int p=0x12b6+50*a,f=retained[p+26]|retained[p+27]<<8;
                if((f&0xc000)!=0)return generated.Portrait((ushort)f,retained[p+49]&15);
                byte[] bank;int offset;string hash;
                if(f==0||f==18||f==31){bank=load("john-slot7-ui.bytes");offset=56+136*112+(f==0?0:f==18?1:2)*5120;hash="f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9";}
                else if(f==44){bank=load("john-port-chat-portraits.bytes");offset=10;hash="1921e4a4356fef1e2b1a687ca74dde0ee037e1b5f73c134a85a3cf1ca8549e37";}
                else throw new NotSupportedException("Native training fixed portrait outside retained0/18/31/44");
                using(var h=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!=hash)throw new System.IO.InvalidDataException("Native training portrait identity");
                var pixels=new byte[5120];Array.Copy(bank,offset,pixels,0,5120);return pixels;
            };
            return new JohnNativePortTrainingVisit(retained,load("john-dialogue-ui.bytes"),resources,ascii,face,random,clock,delegate{return new JohnCrewHireDialogue(load,ascii,resources.Glyph);},new JohnPriceChoice(load("john-price-choice.bytes")),actors,generated);
        }
        public JohnNativePortTrainingVisit(byte[] retained, byte[] primitives, JohnNativePortResources resources,
            Func<byte,byte[]> ascii, Func<int,byte[]> resolvePortrait, Func<int,int> sharedRandom,
            JohnDriverIrqClock sharedClock, Func<JohnCrewHireDialogue> lowerFactory, JohnPriceChoice confirmation, int[] actors, JohnGeneratedPortraits generatedPortraits)
        {
            if(retained==null||retained.Length!=65536||primitives==null||resources==null||ascii==null||resolvePortrait==null||sharedRandom==null||sharedClock==null||sharedClock.Busy||lowerFactory==null||confirmation==null||actors==null||generatedPortraits==null)throw new ArgumentException("Training owners");
            state=(byte[])retained.Clone();ui=primitives;source=resources;portrait=resolvePortrait;generated=generatedPortraits;random=sharedRandom;clock=sharedClock;dialogueFactory=lowerFactory;choice=confirmation;roster=(int[])actors.Clone();
            // Every future message/name/portrait is checked before the entry's first draw.
            // Candidate speakers may change after refusal removes a crew member.
            var possible=new HashSet<int>();possible.Add(255);
            foreach(int a in roster){if(a<0||a>=255)throw new NotSupportedException("Training actor domain");if(state[0x12b6+50*a+43]<30)possible.Add(a);}
            for(int i=0;i<30;i++)if(state[0x2e1b+i]!=255)possible.Add(state[0x2e1b+i]);
            foreach(int a in possible)
            {
                if(a<0||a>255)throw new NotSupportedException("Training speaker domain");
                byte[] face=a>=120?generated.Portrait(0xc000,0):portrait(a);if(face==null||face.Length!=5120)throw new NotSupportedException("Training lower portrait");
                foreach(int id in new[]{0x31e,0x31f,0x320,0x321})
                {
                    for(int value=10;value<=190;value+=10)
                    {
                        byte[] page=Format(id,a==255?state[0x12b5]:a,value),scratch=new byte[307200];
                        var test=dialogueFactory();test.Open(scratch,state,false,page,a,face);
                        if(id!=0x31e){var cursor=test.Cursor;choice.Open(scratch,639,399,31,56,cursor.XByte,cursor.Y);choice.Key(scratch,27);}
                    }
                }
            }
            Stage=Phase.Dormant;
        }
        byte[] Format(int id,int named,int value)
        {
            var result=new List<byte>();byte[] raw=source.Message(id);
            for(int i=0;i<raw.Length;i++)
            {
                if(raw[i]>=128){if(i+1==raw.Length)throw new ArgumentException("Training PAT pair");result.Add(raw[i]);result.Add(raw[++i]);}
                else if(raw[i]==37)
                {
                    if(++i==raw.Length)throw new ArgumentException("Training printf");
                    if(raw[i]==100)result.AddRange(System.Text.Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture)));
                    else if(raw[i]==115){int p=0x12b6+50*named,end=Array.IndexOf(state,(byte)0,p,13);if(end<0)throw new NotSupportedException("Training actor given name exceeds13");for(int j=p;j<end;j++)result.Add(state[j]);}
                    else throw new NotSupportedException("Training format outside s/d");
                }
                else result.Add(raw[i]);
            }
            return result.ToArray();
        }
        int Draw(int bound){int n=random(bound);if(n<0||n>=bound)throw new InvalidOperationException("Training random range");return n;}
        public void Begin(byte[] retained,byte[] canvas)
        {
            if(Stage!=Phase.Dormant||retained==null||retained.Length!=65536)throw new InvalidOperationException("Training begin once");
            state=(byte[])retained.Clone();index=0;slot=0;Next(canvas);
        }
        void Next(byte[] c)
        {
            while(index<roster.Length)
            {
                actor=roster[index];int p=0x12b6+50*actor;
                if(slot==0&&(state[p+43]>=30||Draw(4-(state[p+47]&3))!=0)){index++;continue;}
                while(slot<30)
                {
                    if(state[0x2e1b+slot]==actor&&state[0x2e39+slot]<19){Open(c,actor,0x31e,true);return;}
                    slot++;
                }
                index++;slot=0;
            }
            Stage=Phase.Finished;
        }
        void Open(byte[] c,int speaker,int message,bool wait)
        {
            // Source7F06 takes its actor in AL/stack, not row3's BB38/AEEA scratch.
            // Unsigned actor>=120 uses fresh generated7E15 on every opening.
            byte[] face=speaker>=120?generated.Portrait((ushort)(Draw(0x3fff)|0xc000),Draw(7)):portrait(speaker);
            dialogue=dialogueFactory();dialogue.Open(c,state,false,Format(message,actor,(state[0x2e39+slot]+1)*10),speaker,face);Message=message;
            if(wait){indicator=new JohnWaitIndicator(ui,c,31,56,dialogue.Cursor.XByte,dialogue.Cursor.Y,clock);Stage=Phase.Wait;}
            else {var cursor=dialogue.Cursor;int[] point=PointerPosition==null?new[]{639,399}:PointerPosition();if(point==null||point.Length!=2)throw new ArgumentException("Training pointer pair");choice.Open(c,point[0],point[1],31,56,cursor.XByte,cursor.Y);Stage=Phase.Choice;}
        }
        void RestorePanel(byte[] c,int next,long now)
        {
            nextPanel=next;restore=new JohnWindowRestore(dialogue.RestoredTarget(c),160,232,312,144,(state[0xca4]&1)!=0,clock);Stage=Phase.PanelRestore;restore.Poll(c,now);
        }
        void Refuse()
        {
            for(int i=0;i<30;i++)if(state[0x2e1b+i]==actor){state[0x2e1b+i]=255;state[0x2e39+i]=0;break;}
            int p=0x12b6+50*actor;state[p+46]=0;state[p+44]=255;state[p+45]=state[0xcae];
        }
        bool CompleteChoice(byte[] c,int key,long now)
        {
            byte[] before=(byte[])c.Clone();bool used=choice.Key(c,key);if(choice.Outcome==JohnPriceChoice.Result.Waiting)return used;
            yes=choice.Outcome==JohnPriceChoice.Result.PostedPriceYes;
            byte[] target=(byte[])c.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)before[y*640+x]^=7;
            Array.Copy(before,c,c.Length);restore=new JohnWindowRestore(target,choice.X/8*8,choice.LogicalY+40,144,56,(state[0xca4]&1)!=0,clock);Stage=Phase.ChoiceRestore;restore.Poll(c,now);return true;
        }
        void Outline(byte[] c,int x,int y)
        {
            // 1FED calls four inclusive axis lines with XOR7/B33: corners
            // are visited twice and therefore unchanged, not a filled frame.
            int top=y+40,bottom=top+55;
            for(int px=x;px<x+144;px++){c[top*640+px]^=7;c[bottom*640+px]^=7;}
            for(int py=top;py<=bottom;py++){c[py*640+x]^=7;c[py*640+x+143]^=7;}
        }
        bool DragPointer(byte[] c,int x,int y,bool held)
        {
            x=unchecked((short)x);y=unchecked((short)y);
            if(outlineX>=0)Outline(c,outlineX,outlineY);
            if(held)
            {
                outlineX=(x>grabX?Math.Min((int)unchecked((ushort)(x-grabX)),496):0)&~7;
                outlineY=y>grabY?Math.Min((int)unchecked((ushort)(y-grabY)),344):0;
                Outline(c,outlineX,outlineY);return true;
            }
            // Final source sample deliberately preserves raw coordinate when
            // <=grab offset, unlike held-loop zero clamp; final X is unaligned.
            int finalX=Math.Min((int)unchecked((ushort)(x>grabX?x-grabX:x)),496);
            int finalY=Math.Min((int)unchecked((ushort)(y>grabY?y-grabY:y)),344);
            outlineX=-1;choice.OpenAt(c,finalX,finalY,dragSelection);PointerCaptured=false;Stage=Phase.Choice;return true;
        }
        // Source3EE0 inner held loop samples the hit BEFORE button release.
        // Unpressed motion is not hover; outside release starts another outer poll.
        public bool Pointer(byte[] c,int x,int logicalY,bool leftDown,bool rightDown,bool leftHeld,long now)
        {
            if(Stage==Phase.Dragging)return DragPointer(c,x,logicalY,leftHeld);
            if(Stage!=Phase.Choice)return false;
            if(!PointerCaptured)
            {
                if(!leftDown&&!rightDown)return false;Draw(100);if(rightDown)return CompleteChoice(c,27,now);PointerCaptured=true;
                if(choice.PointerTitle(x,logicalY))
                {
                    grabX=unchecked((short)x)-choice.X;grabY=unchecked((short)logicalY)-choice.LogicalY;dragSelection=choice.Selection;outlineX=-1;
                    restore=new JohnWindowRestore(choice.RelocationTarget(c),choice.X/8*8,choice.LogicalY+40,144,56,(state[0xca4]&1)!=0,clock);
                    Stage=Phase.DragRestore;restore.Poll(c,now);return true;
                }
            }
            bool changed=choice.SelectPointer(c,x,logicalY),inside=choice.PointerSelection(x,logicalY)>=0;
            if(leftHeld)return changed;
            PointerCaptured=false;return inside?CompleteChoice(c,13,now):changed;
        }
        public bool Poll(byte[] c,int key,long now)
        {
            if(Stage==Phase.Dormant||Finished||Stage==Phase.Dragging)return false;
            if(Stage==Phase.Wait){if(key!=13&&key!=27&&key!=48)return indicator.Poll(c,now);indicator.Complete(c);indicator=null;RestorePanel(c,0,now);return true;}
            if(Stage==Phase.Choice)
            {
                if(PointerCaptured)return false;
                Draw(100);return CompleteChoice(c,key,now);
            }
            bool changed=restore.Poll(c,now);if(!restore.Finished)return changed;RestoreWaits+=restore.Waits;restore=null;
            if(Stage==Phase.DragRestore){choice.DetachForRelocation();Stage=Phase.Dragging;return true;}
            if(Stage==Phase.ChoiceRestore){RestorePanel(c,yes?(choiceNumber==0?1:2):3,now);return true;}
            dialogue.CompleteRestore();dialogue=null;
            if(nextPanel==0){int peer=JohnCrewHireDialogue.ClerkActor(state);choiceNumber=0;Open(c,peer,peer==actor?0x320:0x31f,false);}
            else if(nextPanel==1){choiceNumber=1;Open(c,actor,0x321,false);}
            else {if(nextPanel==2){state[0x2e39+slot]++;state[0x12b6+50*actor+43]=30;}else Refuse();slot++;Next(c);}
            return true;
        }
    }
}
