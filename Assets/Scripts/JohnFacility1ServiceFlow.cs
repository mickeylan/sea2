using System;
namespace Sea2.Prototype
{
    public enum JohnFacility1ServiceStage { EntryMessage92, InsufficientMessage93, Selection, RecordDisplay, Callback, Cleanup796D, Finished }
    // 27337 caller contract only. Original messages/menu rendering and each
    // far callback remain explicit external owners, NOT invented services.
    public sealed class JohnFacility1ServiceFlow
    {
        static readonly int[] Callbacks={0x26941,0x26a64,0x26ece,0x272c5};
        readonly int[] mapping;
        byte[] state;
        JohnFacility1Gift gift;
        JohnFacility1ServiceGift serviceGift;
        JohnFacility1Appointment appointment;
        JohnFacility1InformationMenu information;
        public JohnFacility1ServiceStage Stage {get;private set;}
        public int SelectedCode {get;private set;}
        public int Count {get{return mapping.Length;}}
        public ushort RecordPointer {get;private set;}
        public int CallbackAddress {get{if(Stage!=JohnFacility1ServiceStage.Callback)throw new InvalidOperationException("Callback not active");return Callbacks[SelectedCode];}}
        public byte[] State(){return (byte[])state.Clone();}
        public int OriginalCode(int row){if(row<0||row>=Count)throw new ArgumentOutOfRangeException("row");return mapping[row];}
        public JohnFacility1ServiceFlow(byte[] ds,ushort aeee,byte currentCharacter31)
        {
            Check(ds);if(aeee==0)throw new InvalidOperationException("Fifth item disabled: AEEE is zero");
            state=(byte[])ds.Clone();RecordPointer=aeee;
            mapping=(currentCharacter31&0x10)==0?new[]{0,1,2,3}:new[]{2,3};
            SelectedCode=-1;Stage=JohnFacility1ServiceStage.EntryMessage92;
        }
        static void Check(byte[] ds){if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");}
        static uint Money(byte[] s){return (uint)s[0x12ae]|(uint)s[0x12af]<<8|(uint)s[0x12b0]<<16|(uint)s[0x12b1]<<24;}
        void Require(JohnFacility1ServiceStage stage){if(Stage!=stage)throw new InvalidOperationException("Unexpected service stage "+Stage);}
        // Complete source MSG92 +490B first, then inspect the current money owner.
        // Returned DS permits actual dialogue effects; this does not imply pure UI.
        public void CompleteEntryWait(byte[] returnedState)
        {
            Require(JohnFacility1ServiceStage.EntryMessage92);Check(returnedState);
            var next=(byte[])returnedState.Clone();uint money=Money(next);
            bool enough=unchecked((int)money)>=10;
            if(!enough){state=next;Stage=JohnFacility1ServiceStage.InsufficientMessage93;return;}
            money-=10;
            for(int i=0;i<4;i++)next[0x12ae+i]=(byte)(money>>(8*i));
            state=next;Stage=JohnFacility1ServiceStage.Selection;
        }
        public void CompleteInsufficientWait(byte[] returnedState)
        {Require(JohnFacility1ServiceStage.InsufficientMessage93);Adopt(returnedState);Stage=JohnFacility1ServiceStage.Cleanup796D;}
        public void Select(int visibleRow)
        {
            Require(JohnFacility1ServiceStage.Selection);
            if(visibleRow==0xff){Stage=JohnFacility1ServiceStage.Finished;return;}
            SelectedCode=OriginalCode(visibleRow);
            Stage=SelectedCode==1?JohnFacility1ServiceStage.Callback:JohnFacility1ServiceStage.RecordDisplay;
        }
        public void CompleteRecordDisplay(byte[] returnedState)
        {Require(JohnFacility1ServiceStage.RecordDisplay);Adopt(returnedState);Stage=JohnFacility1ServiceStage.Callback;}
        public void CompleteCallback(byte[] returnedState)
        {
            Require(JohnFacility1ServiceStage.Callback);Adopt(returnedState);
            if(SelectedCode==1){SelectedCode=-1;Stage=JohnFacility1ServiceStage.Selection;}
            else Stage=JohnFacility1ServiceStage.Cleanup796D;
        }
        public void CompleteCleanup(byte[] returnedState)
        {
            Require(JohnFacility1ServiceStage.Cleanup796D);Adopt(returnedState);
            bool entryFailed=SelectedCode<0;SelectedCode=-1;
            Stage=entryFailed?JohnFacility1ServiceStage.Finished:JohnFacility1ServiceStage.Selection;
        }
        // Closed callbacks are composed with this same paid-entry owner. Unknown
        // callbacks still stay pending; no successful no-op or second entrance fee.
        public JohnFacility1ServiceGift BeginServiceGift()
        {
            Require(JohnFacility1ServiceStage.Callback);
            if(SelectedCode!=0||serviceGift!=null)throw new InvalidOperationException("Service gift callback not available");
            serviceGift=new JohnFacility1ServiceGift(state,RecordPointer);return serviceGift;
        }
        public void FinishServiceGift()
        {
            if(serviceGift==null||serviceGift.Stage!=JohnServiceGiftStage.Finished)throw new InvalidOperationException("Service gift not completed");
            CompleteCallback(serviceGift.State());serviceGift=null;
        }
        public JohnFacility1Gift BeginGift(Func<int,byte[]> items)
        {
            Require(JohnFacility1ServiceStage.Callback);
            if(SelectedCode!=1||gift!=null)throw new InvalidOperationException("Gift callback not available");
            gift=new JohnFacility1Gift(state,RecordPointer,items);return gift;
        }
        public void FinishGift()
        {
            if(gift==null||gift.Stage!=JohnGiftDsStage.Finished)throw new InvalidOperationException("Gift not completed");
            CompleteCallback(gift.State());gift=null;
        }
        public JohnFacility1Appointment BeginAppointment(byte currentCharacter31)
        {
            Require(JohnFacility1ServiceStage.Callback);
            if(SelectedCode!=2||appointment!=null)throw new InvalidOperationException("Appointment callback not available");
            appointment=new JohnFacility1Appointment(state,RecordPointer,currentCharacter31);return appointment;
        }
        public void FinishAppointment()
        {
            if(appointment==null||appointment.Stage!=JohnAppointmentStage.Finished)throw new InvalidOperationException("Appointment not completed");
            CompleteCallback(appointment.State());appointment=null;
        }
        public JohnFacility1InformationMenu BeginInformation()
        {
            Require(JohnFacility1ServiceStage.Callback);
            if(SelectedCode!=3||information!=null)throw new InvalidOperationException("Information callback not available");
            information=new JohnFacility1InformationMenu(state,RecordPointer);return information;
        }
        public void FinishInformation()
        {
            if(information==null||information.Stage!=JohnInformationStage.Finished)throw new InvalidOperationException("Information menu not completed");
            CompleteCallback(information.State());information=null;
        }
        void Adopt(byte[] returnedState){Check(returnedState);state=(byte[])returnedState.Clone();}
    }
}
