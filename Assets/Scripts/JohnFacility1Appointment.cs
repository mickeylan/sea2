using System;
namespace Sea2.Prototype
{
    public enum JohnAppointmentStage { Prompt, Category, DetailPrompt, Detail, Message, ResultPending, Drawing, Finished }
    // 26ECE/26BDC port-only result ports. No invented daily decrement or26CB4 projection.
    public sealed class JohnFacility1Appointment
    {
        byte[] state;
        readonly int record;
        readonly byte character31;
        public JohnAppointmentStage Stage {get;private set;}
        public int MessageId {get;private set;}
        public int DetailMenu {get;private set;}
        public int WaitByte {get{return state[record+0x11];}}
        public byte[] State(){return (byte[])state.Clone();}
        static void Check(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("Career DS64K");}
        public JohnFacility1Appointment(byte[] ds,ushort aeee,byte currentCharacter31,bool direct6E4C=false)
        {
            Check(ds);if(aeee==0||aeee>65536-19)throw new ArgumentOutOfRangeException("aeee");
            state=(byte[])ds.Clone();record=aeee;character31=currentCharacter31;
            //719F types4/12 call6E4C directly, not713E's existing/pending/relation gate.
            if(direct6E4C){Stage=JohnAppointmentStage.Prompt;MessageId=0x216;return;}
            if(state[record+0x10]!=255)
            {
                if(state[record+0x11]==0){Stage=JohnAppointmentStage.ResultPending;MessageId=0x21a;}
                else {Stage=JohnAppointmentStage.Message;MessageId=0x219;}
            }
            else if((character31&16)!=0||state[record+0x0f]>=80/((state[record+0x12]&1)+1))
            {Stage=JohnAppointmentStage.Prompt;MessageId=0x216;}
            else {Stage=JohnAppointmentStage.Message;MessageId=0x215;}
        }
        void Require(JohnAppointmentStage stage){if(Stage!=stage)throw new InvalidOperationException("Unexpected appointment phase "+Stage);}
        public void CompletePrompt(){Require(JohnAppointmentStage.Prompt);Stage=JohnAppointmentStage.Category;}
        public void SelectCategory(int selection)
        {
            Require(JohnAppointmentStage.Category);
            if(selection==255){Stage=JohnAppointmentStage.Finished;return;}
            if(selection<0||selection>6)throw new ArgumentOutOfRangeException("selection");
            var next=(byte[])state.Clone();next[record+0x10]=(byte)selection;state=next;
            DetailMenu=selection==6?0x2d:0x2c;MessageId=0x217;Stage=JohnAppointmentStage.DetailPrompt;
        }
        public void CompleteDetailPrompt(){Require(JohnAppointmentStage.DetailPrompt);Stage=JohnAppointmentStage.Detail;}
        public void SelectDetail(int selection,Func<int,int> random)
        {
            Require(JohnAppointmentStage.Detail);
            if(selection==255)
            {
                var canceled=(byte[])state.Clone();canceled[record+0x10]=255;state=canceled;
                Stage=JohnAppointmentStage.Finished;return; // byte11 deliberately preserved
            }
            if(selection<0||selection>2)throw new ArgumentOutOfRangeException("selection");
            if(random==null)throw new ArgumentNullException("random");
            var next=(byte[])state.Clone();next[record+0x10]|=(byte)(selection<<4);state=next;
            Stage=JohnAppointmentStage.Drawing; // source already wrote10; provider failure cannot replay RNG
            int r=random(3);if(r<0||r>=3)throw new InvalidOperationException("Source rand3 result");
            int delay=(110-state[record+0x0f])/(((character31&16)+1)*5);
            next=(byte[])state.Clone();next[record+0x11]=unchecked((byte)(r+delay));state=next;
            MessageId=0x218;Stage=JohnAppointmentStage.Message;
        }
        public void CompleteMessage(){Require(JohnAppointmentStage.Message);Stage=JohnAppointmentStage.Finished;}
        // Only actual26CB4 projection completion may consume the state. Not called
        // automatically even if a newly-created waitByte is zero.
        public void CompleteResult(byte[] returnedState)
        {
            Require(JohnAppointmentStage.ResultPending);Check(returnedState);
            var next=(byte[])returnedState.Clone();next[record+0x10]=255;next[record+0x11]=255;
            state=next;Stage=JohnAppointmentStage.Finished;
        }
    }
}
