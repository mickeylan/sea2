using System;
namespace Sea2.Prototype
{
    // Actual7A1D AX0 ->6978 ->682D/6898. Outer chat owns final panel796D.
    public sealed class JohnPortChatHiringVisit
    {
        public enum Phase { PlayerWait,PlayerRestore,ResponseWait,Choice,ChoiceRestore,Finished }
        readonly byte[] state,ui;readonly bool loyaltyGate;readonly int actor;readonly Func<int,int> random;readonly Func<byte,byte[]> ascii;readonly JohnDriverIrqClock clock;readonly JohnPortChatHiringScreen screen;readonly JohnPriceChoice choice;
        JohnWaitIndicator wait;JohnWindowRestore restore;int candidateWeight,pendingChoice;
        public Phase Stage {get;private set;}
        public int Message {get;private set;}
        public int Share {get;private set;}
        public bool Hired {get;private set;}
        public int PlayerRestoreWaits {get;private set;}
        public int ChoiceRestoreWaits {get;private set;}
        public int ChoiceSelection {get{return choice.Selection;}}
        public bool Finished {get{return Stage==Phase.Finished;}}
        public byte[] State(){return (byte[])state.Clone();}
        public static void Preflight(byte[] ds,int selected,JohnPortChatHiringScreen screen,Func<byte,byte[]> ascii)
        {
            if(ds==null||ds.Length!=65536||selected<0||selected>=120)throw new ArgumentException("Hiring DS/actor");
            if(ds[0x12b5]!=0||(ds[0xc2ce]|ds[0xc2cf]<<8)!=0x12b6)throw new NotSupportedException("Only actualJohn/player0 hiring portrait connected");
            int type=ds[0xd74]|ds[0xd75]<<8;if(ds[0xd5e]!=0&&ds[0xd8a]==selected&&(type==11||(type==5&&(ds[0xd8c]|ds[0xd8d]<<8)!=0)))throw new NotSupportedException("Hiring story63BF/64B6 not connected");
            screen.Preflight(ascii);
        }
        public JohnPortChatHiringVisit(byte[] retained,byte[] canvas,byte[] primitives,int selected,JohnPortChatHiringScreen presentation,JohnPriceChoice confirmation,Func<byte,byte[]> compatibilityAscii,Func<int,int> sharedRandom,JohnDriverIrqClock sharedClock,bool requireLoyalty=false)
        {
            if(presentation==null||confirmation==null||sharedRandom==null||sharedClock==null||sharedClock.Busy)throw new ArgumentException("Hiring owners");Preflight(retained,selected,presentation,compatibilityAscii);
            if(requireLoyalty)presentation.PreflightLoyaltyGate(compatibilityAscii);loyaltyGate=requireLoyalty;
            state=(byte[])retained.Clone();ui=(byte[])primitives.Clone();actor=selected;screen=presentation;choice=confirmation;ascii=compatibilityAscii;random=sharedRandom;clock=sharedClock;
            state[0xbb38]=(byte)actor;int p=0x12b6+50*actor;state[0xaeea]=(byte)p;state[0xaeeb]=(byte)(p>>8);
            screen.OpenPlayer(canvas);Message=48;StartWait(canvas,true);Stage=Phase.PlayerWait;
        }
        void StartWait(byte[] c,bool player){var cursor=screen.Cursor;wait=new JohnWaitIndicator(ui,c,player?24:31,player?49:56,cursor.XByte,cursor.Y,clock);}
        void Response(byte[] c,int message){screen.DrawResponse(c,message,Share,ascii);Message=message;StartWait(c,false);Stage=Phase.ResponseWait;}
        bool Animated {get{return (state[0xca4]&1)!=0;}}
        void Qualified(byte[] c)
        {
            int p=0x12b6+50*actor;if(state[p+46]!=0){Response(c,49);return;}
            bool free=false;for(int i=0;i<30;i++)if(state[0x2e1b+i]==255)free=true;if(!free){Response(c,140);return;}
            // Original682D checks mode AFTER job and free-slot refusal; unsigned byte JA30 skips8D.
            if(loyaltyGate&&state[p+43]<=30){Response(c,141);return;}
            int best=0,max=0;for(int i=0;i<7;i++)if(state[p+28+i]>max){best=i;max=state[p+28+i];}
            candidateWeight=unchecked((short)((state[p+36]+state[p+37])*state[p+28+best]));
            int player=0x12b6,baseWeight=unchecked((short)((state[player+36]+state[player+37])*state[player+28+best]));
            int weighted=unchecked((short)(baseWeight*state[0x125a+dsPlayerIndex()*14+13]));
            int threshold=unchecked((ushort)(baseWeight+weighted/10));
            if(unchecked((ushort)(random(20)+candidateWeight))>=threshold){Response(c,145);return;}
            int value=unchecked((ushort)(candidateWeight/400+random(3)+1));Share=Math.Min(value,20)*10;
            screen.DrawResponse(c,142,Share,ascii);Message=142;var cursor=screen.Cursor;choice.Open(c,639,399,31,56,cursor.XByte,cursor.Y);Stage=Phase.Choice;
        }
        int dsPlayerIndex(){return state[0x12b5];}
        void PublishHire()
        {
            int p=0x12b6+50*actor;state[p+45]=255;state[p+44]=state[0x12b6+44];state[p+46]=6;state[p+43]=(byte)Math.Min(100,state[p+43]+10);
            for(int i=0;i<30;i++)if(state[0x2e1b+i]==255){state[0x2e1b+i]=(byte)actor;state[0x2e39+i]=(byte)(Share/10);Hired=true;return;}
            throw new InvalidOperationException("Original682D admitted roster no longer has slot");
        }
        public bool Poll(byte[] c,int key,long now)
        {
            if(Finished)return false;
            if(Stage==Phase.PlayerWait||Stage==Phase.ResponseWait){
                if(key!=13&&key!=27&&key!=48)return wait.Poll(c,now);
                wait.Complete(c);wait=null;
                if(Stage==Phase.PlayerWait){restore=new JohnWindowRestore(screen.PlayerRestoredTarget(c),104,56,312,144,Animated,clock);Stage=Phase.PlayerRestore;restore.Poll(c,now);return true;}
                if(Message==144)PublishHire();Stage=Phase.Finished;return true;
            }
            if(Stage==Phase.Choice){
                random(100);byte[] before=(byte[])c.Clone();bool used=choice.Key(c,key);if(choice.Outcome==JohnPriceChoice.Result.Waiting)return used;
                pendingChoice=choice.Outcome==JohnPriceChoice.Result.PostedPriceYes?1:0;byte[] target=(byte[])c.Clone();
                //442D removes the active selection before47FC calls796D.
                for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)before[y*640+x]^=7;
                Array.Copy(before,c,c.Length);
                restore=new JohnWindowRestore(target,(choice.X/8)*8,choice.LogicalY+40,144,56,Animated,clock);Stage=Phase.ChoiceRestore;restore.Poll(c,now);return true;
            }
            bool changed=restore.Poll(c,now);if(!restore.Finished)return changed;
            if(Stage==Phase.PlayerRestore){PlayerRestoreWaits=restore.Waits;screen.CompletePlayerRestore();restore=null;Qualified(c);return true;}
            ChoiceRestoreWaits=restore.Waits;restore=null;Response(c,pendingChoice==1?144:143);return true;
        }
    }
}
