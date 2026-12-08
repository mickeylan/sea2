using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
namespace Sea2.Prototype
{
    // 1FD9:713E appointment presentation within caller-owned7EAC.
    // Ready6F24 delegates its bounded projection, without advancing days.
    public sealed class JohnServiceAppointmentVisit
    {
        public enum Phase { Selection,Restore,Wait,Finished }
        public Phase Stage {get;private set;}
        public bool Busy {get{return Stage==Phase.Restore;}}
        public int MessageId {get;private set;}
        public int Selection {get{return menu.Selection;}}
        public int RowCount {get{return menu.RowCount;}}
        public JohnWindowRestore RestoreOwner {get;private set;}
        readonly JohnFacility1Appointment business;readonly JohnFacility1Resources text;
        readonly JohnServiceRecordScreen screen;readonly JohnFacility1MenuScreen menu;
        readonly JohnDriverIrqClock clock;readonly Func<int,int> random;
        readonly byte[][] countries;readonly byte[] ui;
        JohnWaitIndicator indicator;int selected;bool detail;JohnServiceAppointmentResultVisit resultVisit;
        public JohnServiceAppointmentResultVisit ResultOwner {get{return resultVisit;}}
        public byte[] State(){byte[] ds=resultVisit==null?business.State():resultVisit.State();if(selectorCleared)ds[0xa14c]=ds[0xa14d]=0;return ds;}
        static byte[] Format(byte[] raw,int number)
        {
            var result=new List<byte>();int count=0;
            for(int i=0;i<raw.Length;i++){
                if(raw[i]!=37){result.Add(raw[i]);continue;}
                if(++i>=raw.Length||raw[i]!=100||count++!=0)throw new NotSupportedException("Appointment source formatter");
                result.AddRange(Encoding.ASCII.GetBytes(number.ToString(CultureInfo.InvariantCulture)));
            }
            if(count!=1)throw new NotSupportedException("Appointment218 requires one source argument");return result.ToArray();
        }
        public JohnServiceAppointmentVisit(byte[] ds,byte[] canvas,byte[] primitives,JohnFacility1Resources resources,JohnDrinkResources countrySource,JohnServiceRecordScreen recordScreen,Func<int,byte[]> glyph,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,JohnAppointmentResultResources resultResources=null,bool direct6E4C=false)
        {
            if(ds==null||canvas==null||primitives==null||resources==null||countrySource==null||recordScreen==null||!recordScreen.IsOpen||glyph==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Appointment presentation owners");
            int at=JohnServiceRecipient.Pointer(ds),actor=ds[0xc2ce]|ds[0xc2cf]<<8;
            if(actor>65536-50)throw new NotSupportedException("Appointment actor pointer");
            business=new JohnFacility1Appointment(ds,(ushort)at,ds[actor+49],direct6E4C);
            ui=(byte[])primitives.Clone();text=resources;screen=recordScreen;clock=sharedClock;random=sharedRandom;
            menu=new JohnFacility1MenuScreen(ui,delegate(int id){return text.MenuRows(id);},glyph);
            byte[] ptr=countrySource.SourceData(0x8de);if(ptr.Length!=14)throw new NotSupportedException("All seven country pointers required");
            countries=new byte[7][];for(int i=0;i<7;i++)countries[i]=countrySource.SourceString(ptr[2*i]|ptr[2*i+1]<<8);
            if(business.Stage==JohnAppointmentStage.ResultPending){
                if(resultResources==null)throw new NotSupportedException("Appointment result6F24 resources required");
                resultVisit=new JohnServiceAppointmentResultVisit(ds,canvas,ui,text,countrySource,resultResources,screen,clock);MessageId=resultVisit.MessageId;Stage=Phase.Wait;return;
            }
            // Every future source string/menu is rendered privately before UI/RNG/DS publication.
            byte[] check=(byte[])canvas.Clone();
            foreach(int id in new[]{0x215,0x216,0x217,0x219})screen.Message(check,text.PlainMessage(id));
            for(int n=0;n<256;n++)screen.Message(check,Format(text.Message(0x218),n));
            menu.OpenAppointmentRows(check,countries);menu.Close(check);
            foreach(int id in new[]{0x2c,0x2d}){menu.OpenAppointmentRows(check,text.MenuRows(id));menu.Close(check);}
            Begin(canvas);
        }
        void Show(byte[] c,int id,bool argument)
        {
            MessageId=id;screen.Message(c,argument?Format(text.Message(id),business.WaitByte):text.PlainMessage(id));
        }
        void Begin(byte[] c)
        {
            if(business.Stage==JohnAppointmentStage.Prompt){Show(c,0x216,false);business.CompletePrompt();detail=false;menu.OpenAppointmentRows(c,countries);Stage=Phase.Selection;return;}
            Show(c,business.MessageId,business.MessageId==0x218);Wait(c);
        }
        void Wait(byte[] c)
        {
            var cursor=screen.Cursor;indicator=new JohnWaitIndicator(ui,c,31,56,cursor.XByte,cursor.Y,clock);Stage=Phase.Wait;
        }
        void Chosen(byte[] c)
        {
            menu.CompleteDeferredClose(c);
            // Selector's A14C word-clear must be preserved without replacing business state.
            selectorCleared=true;
            if(!detail){
                business.SelectCategory(selected);
                if(business.Stage==JohnAppointmentStage.Finished){Stage=Phase.Finished;return;}
                Show(c,0x217,false);business.CompleteDetailPrompt();detail=true;menu.OpenAppointmentRows(c,text.MenuRows(business.DetailMenu));Stage=Phase.Selection;
            }else{
                business.SelectDetail(selected,random);
                if(business.Stage==JohnAppointmentStage.Finished){Stage=Phase.Finished;return;}
                Show(c,0x218,true);Wait(c);
            }
        }
        bool selectorCleared;
        void Restore(byte[] c,int result)
        {
            selected=result;RestoreOwner=new JohnWindowRestore(menu.RestoreTarget(c),480,menu.RestoreTop,menu.RestoreWidth,menu.RestoreHeight,(business.State()[0xca4]&1)!=0,clock);Stage=Phase.Restore;
            if(RestoreOwner.Finished){byte[] target=menu.RestoreTarget(c);Array.Copy(target,c,c.Length);Chosen(c);}
        }
        public bool Key(byte[] c,int key)
        {
            if(resultVisit!=null){bool used=resultVisit.Key(c,key);MessageId=resultVisit.MessageId;if(resultVisit.Finished){if(Stage!=Phase.Finished)business.CompleteResult(resultVisit.State());Stage=Phase.Finished;}return used;}
            if(Stage==Phase.Selection){int result;if(!menu.KeyDeferred(c,key,out result))return false;if(menu.Closing)Restore(c,result);return true;}
            if(Stage!=Phase.Wait||!(key==13||key==27||key==48))return false;
            indicator.Complete(c);indicator=null;business.CompleteMessage();Stage=Phase.Finished;return true;
        }
        public bool Click(byte[] c,int x,int y)
        {
            if(Stage!=Phase.Selection)return false;int result;if(!menu.ClickDeferred(c,x,y,out result))return false;if(menu.Closing)Restore(c,result);return true;
        }
        public bool Poll(byte[] c,long now)
        {
            if(resultVisit!=null)return resultVisit.Poll(c,now);
            if(Stage==Phase.Restore){bool changed=RestoreOwner.Poll(c,now);if(RestoreOwner.Finished){Chosen(c);return true;}return changed;}
            return Stage==Phase.Wait&&indicator.Poll(c,now);
        }
    }
}
