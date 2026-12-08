using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
namespace Sea2.Prototype
{
    // MENU0F row4, paid entry once, connected normal-career MENU0E four callbacks.
    // Positive item TABLE/result6F24 and enabled story-info0 are preflight limits,
    // NOT original eligibility gates. Refuse those domains before UI or payment.
    public sealed class JohnServiceVisit
    {
        public enum Phase { Wait,Menu,Restore,Appointment,Inventory,Finished }
        public Phase Stage {get;private set;}
        public bool Busy {get{return (refusal!=null&&refusal.Busy)||Stage==Phase.Restore||(appointment!=null&&appointment.Busy)||(inventory!=null&&inventory.Busy);}}
        public int MessageId {get;private set;}
        public int Selection {get{return refusal!=null?-1:inventory!=null?inventory.Selection:Stage==Phase.Appointment?appointment.Selection:menu.Selection;}}
        public int MenuId {get{return submenu?13:14;}}
        public JohnServiceAppointmentVisit AppointmentOwner {get{return appointment;}}
        public JohnInventoryGiftVisit InventoryOwner {get{return inventory;}}
        public JohnWindowRestore RestoreOwner {get;private set;}
        readonly byte[] state,ui;readonly int record;readonly bool compressed;
        readonly JohnFacility1Resources text;readonly JohnDrinkResources country;
        readonly JohnServicePresentationResources supplement;readonly JohnServiceRecipient recipient;
        readonly JohnServiceRecordScreen screen;readonly JohnFacility1MenuScreen menu;readonly JohnAppointmentResultResources appointmentResult;
        readonly JohnDriverIrqClock clock;readonly Func<int,int> random,menuRandom;readonly Func<int,byte[]> glyph;
        readonly Func<string,byte[]> loadResource;readonly Func<byte,byte[]> asciiFont;readonly bool positiveInventory;
        readonly JohnServiceRefusalVisit refusal;readonly JohnServiceStorySimple storySimple;readonly JohnServiceStoryItem storyItem;readonly JohnInventoryGiftResources storyItemNames;readonly JohnServiceStoryLocation storyLocation;readonly JohnServiceStoryRelation storyRelation;readonly JohnServiceStoryGoods storyGoods;readonly JohnServiceGoodsNames storyGoodsNames;
        public JohnServiceRefusalVisit RefusalOwner {get{return refusal;}}
        JohnInventoryGiftVisit inventory;
        JohnWaitIndicator indicator;JohnServiceAppointmentVisit appointment;
        Action<byte[]> afterWait,afterRestore;bool submenu,storyAppointment;int result;
        bool DirectStoryAppointment {get{return W(0xd74)==4||W(0xd74)==12;}}
        public byte[] State(){return inventory!=null?inventory.State():appointment==null?(byte[])state.Clone():appointment.State();}
        int W(int a){return state[a]|state[a+1]<<8;}
        byte[] Format(int id,object argument)
        {
            var b=new List<byte>();byte[] raw=storyItem!=null&&(id==0x24c||id==0x3fa||id==0x3fb)?storyItem.Message(id):storySimple!=null&&(id==0x24a||id==0x24b||id==0x24d)?storySimple.Message(id):text.Message(id);int used=0;
            for(int i=0;i<raw.Length;i++){
                if(raw[i]!=37){b.Add(raw[i]);continue;}
                if(++i==raw.Length||used++!=0)throw new NotSupportedException("Service format arguments");
                if(raw[i]==115)b.AddRange((byte[])argument);
                else if(raw[i]==100)b.AddRange(Encoding.ASCII.GetBytes(Convert.ToInt32(argument,CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)));
                else throw new NotSupportedException("Service source conversion");
            }
            if(used!=(argument==null?0:1))throw new NotSupportedException("Service unused source argument");return b.ToArray();
        }
        public JohnServiceVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,byte[] facilityBank,Func<byte,byte[]> ascii,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,Func<int,int> sharedMenuRandom=null)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||ascii==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Service owners");
            state=(byte[])ds.Clone();clock=sharedClock;random=sharedRandom;menuRandom=sharedMenuRandom??sharedRandom;loadResource=load;asciiFont=ascii;record=JohnServiceRecipient.Pointer(state);
            int actor=W(0xc2ce);if(actor>65536-50)throw new NotSupportedException("Service actor pointer");compressed=(state[actor+49]&16)!=0;
            if(JohnServiceRefusalVisit.Insufficient(state))
            {
                text=new JohnFacility1Resources(facilityBank);ui=load("john-dialogue-ui.bytes");recipient=new JohnServiceRecipient(load("john-facility-entrances.bytes"));
                glyph=delegate(int code){try{return text.Glyph(code);}catch(NotSupportedException){return recipient.Glyph(code);}};
                refusal=new JohnServiceRefusalVisit(state,load,ascii,text,clock,random);
                var upperPoor=new JohnPostedQuoteScreen(ui);byte[] page=Format(0x92,recipient.Name(state));upperPoor.DrawPortText((byte[])canvas.Clone(),page,glyph,24,ascii);
                upperPoor.DrawPortText(canvas,page,glyph,24,ascii);MessageId=0x92;
                Wait(canvas,upperPoor.LastPortCursor,delegate(byte[] c){refusal.Begin(c);MessageId=0x93;},32,56);return;
            }
            // Source-defined counts from current DS; no template/reset/eligibility forcing.
            if(new JohnFacility1ServiceGift(state,(ushort)record).Candidates.Length!=0)throw new NotSupportedException("Service positive TABLE92/item681C presentation not yet admitted");
            for(int i=0;i<20;i++){int id=state[0x2e57+i];if(id==255)continue;int at=0x8248+20*id;int type=state[at+19]&15;if(type==10||type==11)positiveInventory=true;}
            if(state[record+16]!=255&&state[record+17]==0){
                var resultGoods=new JohnServiceGoodsNames(load("john-service-goods-names.bytes"));
                appointmentResult=new JohnAppointmentResultResources(load("john-appointment-result.bytes"),load("john-appointment-result-names.bytes"),resultGoods.Name,resultGoods.Glyph,load("john-appointment-statuses.bytes"));
            }
            if(state[0xd5e]!=0&&state[0xd5f]!=0&&!DirectStoryAppointment){if(W(0xd74)==11){storyItem=new JohnServiceStoryItem(load("john-service-story-item.bytes"));storyItemNames=new JohnInventoryGiftResources(load("john-inventory-gift52.bytes"));}else if(W(0xd74)==2||W(0xd74)==6){storyGoods=new JohnServiceStoryGoods(load("john-service-story-goods.bytes"));storyGoodsNames=new JohnServiceGoodsNames(load("john-service-goods-names.bytes"));storyRelation=new JohnServiceStoryRelation(load("john-service-story-relation.bytes"));}else if(W(0xd74)==1){storyRelation=new JohnServiceStoryRelation(load("john-service-story-relation.bytes"));storyLocation=new JohnServiceStoryLocation(load("john-service-story-location.bytes"));}else if(W(0xd74)==7||W(0xd74)==8){storyLocation=new JohnServiceStoryLocation(load("john-service-story-location.bytes"));}else JohnServiceStorySimple.MessageFor(state);storySimple=new JohnServiceStorySimple(load("john-service-story-simple.bytes"));}
            // Reuse already-authenticated result-name PAT for the natural port0 name;
            // this loads presentation only, never creates a pending result.
            if((storyLocation!=null||storyGoods!=null)&&appointmentResult==null)appointmentResult=new JohnAppointmentResultResources(load("john-appointment-result.bytes"),load("john-appointment-result-names.bytes"));
            text=new JohnFacility1Resources(facilityBank);country=new JohnDrinkResources(load("john-drink-resources.bytes"));ui=load("john-dialogue-ui.bytes");
            supplement=new JohnServicePresentationResources(load("john-service-message138.bytes"),load("john-service-header.bytes"));recipient=new JohnServiceRecipient(load("john-facility-entrances.bytes"));
            glyph=delegate(int code){try{return text.Glyph(code);}catch(NotSupportedException){try{return supplement.Glyph(code);}catch(NotSupportedException){try{return recipient.Glyph(code);}catch(NotSupportedException){if(appointmentResult!=null){try{return appointmentResult.Glyph(code);}catch(NotSupportedException){}}try{return country.Glyph(code);}catch(NotSupportedException){if(storySimple!=null){try{return storySimple.Glyph(code);}catch(NotSupportedException){}}if(storyItem!=null){try{return storyItem.Glyph(code);}catch(NotSupportedException){}}if(storyGoodsNames!=null){try{return storyGoodsNames.Glyph(code);}catch(NotSupportedException){}}if(storyGoods!=null){try{return storyGoods.Glyph(code);}catch(NotSupportedException){}}if(storyRelation!=null){try{return storyRelation.Glyph(code);}catch(NotSupportedException){}}if(storyLocation!=null){try{return storyLocation.Glyph(code);}catch(NotSupportedException){}}if(storyItemNames!=null)return storyItemNames.Glyph(code);throw;}}}}};
            screen=new JohnServiceRecordScreen(ui,glyph,ascii);menu=new JohnFacility1MenuScreen(ui,delegate(int id){return text.MenuRows(id);},glyph);
            byte[] check=(byte[])canvas.Clone();
            var upper=new JohnPostedQuoteScreen(ui);upper.DrawPortText(check,Format(0x92,recipient.Name(state)),glyph,24,ascii);
            screen.Open(check,recipient.Portrait(state),supplement.Header(recipient.Name(state)),24);
            foreach(int id in new[]{0x14a,0x14b,0x18e,0x193,0x195,0x196,0x197,0x198})screen.Message(check,Format(id,null));
            screen.Message(check,Format(0x194,(int)state[record+13]));screen.Message(check,supplement.EmptyServiceGiftMessage());
            // Gift callback may introduce FF even when initial inventory is full.
            // Source type11 does not skip FF, so preflight that future name too.
            if(storyItem!=null){screen.Message(check,Format(0x24c,null));screen.Message(check,Format(0x24d,null));for(int i=0;i<20+(positiveInventory?1:0);i++){int id=i==20?255:state[0x2e57+i],mid=unchecked((byte)(id-state[0xd8c]))==246?0x3fa:id==state[0xd8c]?0x3fb:0;if(mid!=0)screen.Message(check,Format(mid,JohnServiceStoryItem.ItemName(state,id)));}}
            else if(storyGoods!=null){int id;screen.Message(check,storyRelation.Message(0x18f));screen.Message(check,storyGoods.Success(state,country,storyRelation,out id,storyGoodsNames));}
            else if(storyRelation!=null){if(JohnServiceStoryRelation.SameCity(state))screen.Message(check,storyLocation.Message(0x249));else{screen.Message(check,storyRelation.Message(0x18f));screen.Message(check,storyRelation.Success(state,country));}}
            else if(storyLocation!=null){int id;screen.Message(check,storyLocation.Page(state,country,out id));}
            else if(storySimple!=null)screen.Message(check,Format(JohnServiceStorySimple.MessageFor(state),null));
            var future=new JohnServiceAppointmentVisit(state,check,ui,text,country,screen,glyph,new JohnDriverIrqClock(),delegate(int max){throw new InvalidOperationException("Preflight must not draw");},appointmentResult);
            // Entry constructor only renders selectors/message; it never consumes random.
            if(future.Stage!=JohnServiceAppointmentVisit.Phase.Selection&&future.Stage!=JohnServiceAppointmentVisit.Phase.Wait)throw new InvalidOperationException("Appointment preflight");
            if(state[0xd5e]!=0&&state[0xd5f]!=0&&DirectStoryAppointment)new JohnServiceAppointmentVisit(state,check,ui,text,country,screen,glyph,new JohnDriverIrqClock(),delegate(int max){throw new InvalidOperationException("Story preflight must not draw");},null,true);
            screen.CompleteRestore();menu.Open(check,14,compressed,0);menu.Close(check);menu.Open(check,13,false,1);menu.Close(check);
            if(positiveInventory)new JohnInventoryGiftVisit(state,check,load,text,glyph,ascii,new JohnDriverIrqClock(),delegate(int max){throw new InvalidOperationException("Inventory preflight must not draw");});
            upper.DrawPortText(canvas,Format(0x92,recipient.Name(state)),glyph,24,ascii);MessageId=0x92;
            var cursor=upper.LastPortCursor;Wait(canvas,cursor,delegate(byte[] c){uint m=(uint)W(0x12ae)|((uint)W(0x12b0)<<16);m-=10;for(int i=0;i<4;i++)state[0x12ae+i]=(byte)(m>>(8*i));OpenRoot(c);},32,56);
        }
        void Wait(byte[] c,JohnPostedQuoteCursor cursor,Action<byte[]> done,int left,int right){indicator=new JohnWaitIndicator(ui,c,left,right,cursor.XByte,cursor.Y,clock);afterWait=done;Stage=Phase.Wait;}
        void ShowWait(byte[] c,int id,object arg,Action<byte[]> done)
        {
            MessageId=id;screen.Message(c,id==0x138?supplement.EmptyServiceGiftMessage():Format(id,arg));Wait(c,screen.Cursor,done,31,56);
        }
        void OpenRoot(byte[] c){submenu=false;menu.Open(c,14,compressed,0);Stage=Phase.Menu;}
        void OpenInformation(byte[] c,bool entry)
        {
            submenu=true;if(entry){MessageId=0x18e;screen.Message(c,Format(0x18e,null));}
            if(state[0xd5e]==0||state[0xd5f]==0){state[0xa14c]=1;state[0xa14d]=0;}
            menu.Open(c,13,false,W(0xa14c));Stage=Phase.Menu;
        }
        void OpenRecord(byte[] c){screen.Open(c,recipient.Portrait(state),supplement.Header(recipient.Name(state)),24);}
        void RestorePanel(byte[] c)
        {
            RestoreOwner=new JohnWindowRestore(screen.RestoredTarget(c),160,232,312,144,(state[0xca4]&1)!=0,clock);afterRestore=delegate(byte[] next){screen.CompleteRestore();OpenRoot(next);};Stage=Phase.Restore;
        }
        void MenuChosen(byte[] c)
        {
            menu.CompleteDeferredClose(c);state[0xa14c]=state[0xa14d]=0;
            if(submenu){
                if(result==255){RestorePanel(c);return;}
                if(result==0){if(storyGoods!=null){int id,roll=random(150);screen.Message(c,storyGoods.Page(state,country,storyRelation,roll,out id,storyGoodsNames));MessageId=id;Wait(c,screen.Cursor,delegate(byte[] next){OpenInformation(next,false);},31,56);return;}if(storyRelation!=null){int roll=JohnServiceStoryRelation.SameCity(state)?0:random(150),id;screen.Message(c,storyRelation.Page(state,country,storyLocation,roll,out id));MessageId=id;Wait(c,screen.Cursor,delegate(byte[] next){OpenInformation(next,false);},31,56);return;}if(storyLocation!=null){int id;screen.Message(c,storyLocation.Page(state,country,out id));MessageId=id;Wait(c,screen.Cursor,delegate(byte[] next){OpenInformation(next,false);},31,56);return;}if(storyItem!=null){byte[] name;MessageId=JohnServiceStoryItem.MessageFor(state,out name);screen.Message(c,Format(MessageId,name));if(MessageId==0x3fa||MessageId==0x3fb){JohnServiceStoryItem.CompleteImmediate(state,MessageId);OpenInformation(c,false);}else Wait(c,screen.Cursor,delegate(byte[] next){OpenInformation(next,false);},31,56);return;}if(DirectStoryAppointment){storyAppointment=true;appointment=new JohnServiceAppointmentVisit(state,c,ui,text,country,screen,glyph,clock,random,null,true);Stage=Phase.Appointment;return;}if(storySimple==null)throw new InvalidOperationException("Disabled source row dispatched");ShowWait(c,JohnServiceStorySimple.MessageFor(state),null,delegate(byte[] next){OpenInformation(next,false);});return;}
                var hint=result==1?JohnFacility1RelationHint.Begin27224(state,(ushort)record,random):JohnFacility1RelationHint.Begin27299(state,(ushort)record);
                Array.Copy(hint.State(),state,65536);
                ShowWait(c,hint.MessageId,hint.MessageId==0x194?(object)hint.MessageArgument:null,delegate(byte[] next){OpenInformation(next,false);});return;
            }
            if(result==255){Stage=Phase.Finished;return;}
            int code=compressed?result+2:result;
            if(code==1&&HasInventoryGift()){inventory=new JohnInventoryGiftVisit(state,c,loadResource,text,glyph,asciiFont,clock,menuRandom);Stage=Phase.Inventory;return;}
            OpenRecord(c);
            if(code==0){ShowWait(c,0x138,null,RestorePanel);return;}
            if(code==1){ShowWait(c,(state[record+18]&1)!=0?0x14a:0x14b,null,RestorePanel);return;}
            if(code==2){appointment=new JohnServiceAppointmentVisit(state,c,ui,text,country,screen,glyph,clock,random,appointmentResult);Stage=Phase.Appointment;return;}
            if(code==3){OpenInformation(c,true);return;}
            throw new InvalidOperationException("Service source row");
        }
        bool HasInventoryGift(){for(int i=0;i<20;i++){int id=state[0x2e57+i];if(id==255)continue;int type=state[0x8248+20*id+19]&15;if(type==10||type==11)return true;}return false;}
        void InventoryDone(byte[] c){if(inventory.Stage!=JohnInventoryGiftVisit.Phase.Finished)return;Array.Copy(inventory.State(),state,65536);inventory=null;OpenRoot(c);}
        void Select(byte[] c,int selected)
        {
            result=selected;RestoreOwner=new JohnWindowRestore(menu.RestoreTarget(c),480,menu.RestoreTop,menu.RestoreWidth,menu.RestoreHeight,(state[0xca4]&1)!=0,clock);afterRestore=MenuChosen;Stage=Phase.Restore;
        }
        void AppointmentDone(byte[] c)
        {
            if(appointment.Stage!=JohnServiceAppointmentVisit.Phase.Finished)return;
            Array.Copy(appointment.State(),state,65536);appointment=null;if(storyAppointment){storyAppointment=false;OpenInformation(c,false);}else RestorePanel(c);
        }
        public bool Key(byte[] c,int key)
        {
            if(refusal!=null&&refusal.MessageId!=0)return refusal.Key(c,key);
            if(Stage==Phase.Inventory){bool used=inventory.Key(c,key);InventoryDone(c);return used;}
            if(Stage==Phase.Appointment){bool used=appointment.Key(c,key);AppointmentDone(c);return used;}
            if(Stage==Phase.Menu){int selected;if(!menu.KeyDeferred(c,key,out selected))return false;if(menu.Closing)Select(c,selected);return true;}
            if(Stage!=Phase.Wait||(key!=13&&key!=27&&key!=48))return false;
            indicator.Complete(c);indicator=null;var done=afterWait;afterWait=null;done(c);return true;
        }
        public bool Click(byte[] c,int x,int y)
        {
            if(Stage==Phase.Appointment){bool used=appointment.Click(c,x,y);AppointmentDone(c);return used;}
            if(Stage!=Phase.Menu)return false;int selected;if(!menu.ClickDeferred(c,x,y,out selected))return false;if(menu.Closing)Select(c,selected);return true;
        }
        public bool Poll(byte[] c,long now)
        {
            if(refusal!=null&&refusal.MessageId!=0){bool changed=refusal.Poll(c,now);if(refusal.Finished)Stage=Phase.Finished;return changed;}
            if(Stage==Phase.Inventory){bool changed=inventory.Poll(c,now);InventoryDone(c);return changed;}
            if(Stage==Phase.Appointment){bool changed=appointment.Poll(c,now);AppointmentDone(c);return changed;}
            if(Stage==Phase.Restore){bool changed=RestoreOwner.Poll(c,now);if(RestoreOwner.Finished){var done=afterRestore;afterRestore=null;done(c);return true;}return changed;}
            return Stage==Phase.Wait&&indicator.Poll(c,now);
        }
    }
}
