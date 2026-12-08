using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // 6CD4 positive TABLE8D/95B0/47FC/7EAC owner. No681C/COLONY substitution.
    public sealed class JohnInventoryGiftVisit
    {
        public enum Phase {Table,Choice,Wait,Restore,Finished}
        public Phase Stage {get;private set;}
        public bool Busy {get{return Stage==Phase.Restore;}}
        public int MessageId {get;private set;}
        public int Selection {get{return Stage==Phase.Choice?choice.Selection:table.Selection;}}
        public JohnWindowRestore RestoreOwner {get;private set;}
        public JohnPriceChoice ChoiceOwner {get{return choice;}}
        readonly byte[] state,ui;readonly int record;readonly int[] ids;
        readonly JohnFacility1Gift business;readonly JohnInventoryGiftTableScreen table;
        readonly JohnInventoryGiftDetailScreen detail;readonly JohnServiceRecordScreen screen;
        readonly JohnPriceChoice choice;readonly JohnFacility1Resources text;
        readonly JohnServiceRecipient recipient;readonly JohnServicePresentationResources supplement;
        readonly JohnDriverIrqClock clock;readonly Func<int,int> pollRandom;
        JohnWaitIndicator indicator;Action<byte[]> afterRestore,afterWait;int selected;
        public byte[] State(){return (byte[])state.Clone();}
        int W(int at){return state[at]|state[at+1]<<8;}
        public JohnInventoryGiftVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,JohnFacility1Resources facility,Func<int,byte[]> glyph,Func<byte,byte[]> ascii,JohnDriverIrqClock sharedClock,Func<int,int> menuRandom)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||facility==null||glyph==null||ascii==null||sharedClock==null||sharedClock.Busy||menuRandom==null)throw new ArgumentException("Inventory gift owners");
            state=(byte[])ds.Clone();record=JohnServiceRecipient.Pointer(state);clock=sharedClock;pollRandom=menuRandom;ui=load("john-dialogue-ui.bytes");text=facility;
            business=new JohnFacility1Gift(state,(ushort)record,delegate(int id){byte[] raw=new byte[20];Array.Copy(state,0x8248+20*id,raw,0,20);return raw;});
            if(business.Count<1||business.Count>10)throw new NotSupportedException("Positive gift TABLE visible domain");ids=new int[business.Count];for(int i=0;i<ids.Length;i++)ids[i]=business.Item(i);
            var resources=new JohnInventoryGiftResources(load("john-inventory-gift52.bytes"));foreach(int id in ids)resources.ValidateItem(state,id);
            table=new JohnInventoryGiftTableScreen(ui,resources);detail=new JohnInventoryGiftDetailScreen(load("john-goods-grid.bytes"),resources,ascii);
            screen=new JohnServiceRecordScreen(ui,glyph,ascii);recipient=new JohnServiceRecipient(load("john-facility-entrances.bytes"));supplement=new JohnServicePresentationResources(load("john-service-message138.bytes"),load("john-service-header.bytes"));choice=new JohnPriceChoice(load("john-price-choice.bytes"));
            // Preflight every future text/geometry on private pixels before publishing scratch/UI/RNG.
            byte[] check=(byte[])canvas.Clone();table.Open(check,state,ids,W(0xa162),state[0x8a25]);table.CompleteRestore();detail.Draw(check,state,ids[0]);var cursor=detail.Cursor;choice.Open(check,639,399,30,53,cursor.XByte,cursor.Y);choice.Key(check,27);
            screen.Open(check,recipient.Portrait(state),supplement.Header(recipient.Name(state)),24);
            var response=new List<byte>(text.Message(0x141));response.AddRange(text.Message(0x144));screen.Message(check,response.ToArray());screen.Message(check,text.Message(0x145));screen.CompleteRestore();
            for(int i=0;i<ids.Length;i++){state[0x538+2*i]=(byte)ids[i];state[0x539+2*i]=0;}
            OpenTable(canvas);
        }
        void OpenTable(byte[] c){table.Open(c,state,ids,W(0xa162),state[0x8a25]);Stage=Phase.Table;}
        void Restore(byte[] c,byte[] target,int x,int y,int width,int height,Action<byte[]> done)
        {RestoreOwner=new JohnWindowRestore(target,x,y,width,height,(state[0xca4]&1)!=0,clock);afterRestore=done;Stage=Phase.Restore;}
        void TableDone(byte[] c)
        {
            table.CompleteRestore();if(selected==65535){business.Select(65535);Stage=Phase.Finished;return;}
            business.Select(selected);business.CompleteItemDisplay(state);detail.Draw(c,state,ids[selected]);var cursor=detail.Cursor;
            choice.Open(c,639,399,30,53,cursor.XByte,cursor.Y);Stage=Phase.Choice;
        }
        void Confirmed(byte[] c)
        {
            bool yes=choice.Outcome==JohnPriceChoice.Result.PostedPriceYes;business.Confirm(yes);if(!yes){OpenTable(c);return;}
            screen.Open(c,recipient.Portrait(state),supplement.Header(recipient.Name(state)),24);
            var response=new List<byte>(text.Message(0x141));if(business.MatchMessage!=0)response.AddRange(text.Message(business.MatchMessage));MessageId=0x141;screen.Message(c,response.ToArray());business.CompleteResponse();
            Wait(c,delegate(byte[] next){if(business.Stage==JohnGiftDsStage.ExtraWait){business.CompleteExtraWait(state);MessageId=0x145;screen.Message(next,text.Message(0x145));Wait(next,Commit);}else Commit(next);});
        }
        void Wait(byte[] c,Action<byte[]> done){indicator=new JohnWaitIndicator(ui,c,31,56,screen.Cursor.XByte,screen.Cursor.Y,clock);afterWait=done;Stage=Phase.Wait;}
        void Commit(byte[] c)
        {
            business.CompleteCommonWait(state);Array.Copy(business.State(),state,65536);
            Restore(c,screen.RestoredTarget(c),160,232,312,144,delegate(byte[] next){screen.CompleteRestore();Stage=Phase.Finished;});
        }
        public bool Key(byte[] c,int key)
        {
            if(Stage==Phase.Table){pollRandom(100);int row;if(!table.Key(c,key,out row))return false;if(row<0)return true;selected=row;Restore(c,table.RestoredTarget(c),480,152,160,200,TableDone);return true;}
            if(Stage==Phase.Choice){pollRandom(100);byte[] visible=(byte[])c.Clone();if(!choice.Key(c,key))return false;if(choice.Outcome==JohnPriceChoice.Result.Waiting)return true;byte[] target=(byte[])c.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)visible[y*640+x]^=7;Array.Copy(visible,c,c.Length);Restore(c,target,(choice.X/8)*8,choice.LogicalY+40,144,56,Confirmed);return true;}
            if(Stage!=Phase.Wait||(key!=13&&key!=27&&key!=48))return false;indicator.Complete(c);indicator=null;var done=afterWait;afterWait=null;done(c);return true;
        }
        public bool Poll(byte[] c,long now)
        {
            if(Stage==Phase.Restore){bool changed=RestoreOwner.Poll(c,now);if(RestoreOwner.Finished){var done=afterRestore;afterRestore=null;done(c);return true;}return changed;}
            if(Stage==Phase.Table||Stage==Phase.Choice){pollRandom(100);return false;}
            return Stage==Phase.Wait&&indicator.Poll(c,now);
        }
    }
}
