using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    public enum JohnGiftDsStage { Selection, ItemDisplay, Confirmation, Response, ExtraWait, CommonWait, EmptyWait, Finished }
    // 26A64 result ports. Item records are explicitly supplied by their owner;
    // no guessed 5CDE layout, source text, or source input RNG cadence.
    public sealed class JohnFacility1Gift
    {
        byte[] state;
        readonly int record,type;
        readonly Func<int,byte[]> itemRecord;
        readonly int[] candidates;
        int selected,gain;
        bool extra;
        public JohnGiftDsStage Stage {get;private set;}
        public int Count {get{return candidates.Length;}}
        public int MatchMessage {get;private set;}
        public int EmptyMessage {get;private set;}
        public int Item(int row){return candidates[row];}
        public byte[] State(){return (byte[])state.Clone();}
        static void Check(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");}
        byte[] ItemRecord(int id){byte[] data=itemRecord(id);if(data==null||data.Length<20)throw new ArgumentException("Item record needs bytes12/13");return data;}
        public JohnFacility1Gift(byte[] ds,ushort aeee,Func<int,byte[]> itemRecord)
        {
            Check(ds);if(aeee==0||aeee>65536-19)throw new ArgumentOutOfRangeException("aeee");
            if(itemRecord==null)throw new ArgumentNullException("itemRecord");
            state=(byte[])ds.Clone();record=aeee;type=(state[record+18]&48)>>4;this.itemRecord=itemRecord;
            var list=new List<int>();
            for(int i=0;i<20;i++){int id=state[0x2e57+i];if(id==255)continue;int category=ItemRecord(id)[19]&15;if(category==10||category==11)list.Add(id);}
            candidates=list.ToArray();Stage=Count==0?JohnGiftDsStage.EmptyWait:JohnGiftDsStage.Selection;
            EmptyMessage=(state[record+18]&1)!=0?0x14a:0x14b;
        }
        void Require(JohnGiftDsStage phase){if(Stage!=phase)throw new InvalidOperationException("Gift stage "+Stage);}
        void Adopt(byte[] s){Check(s);state=(byte[])s.Clone();}
        public void Select(int row)
        {
            Require(JohnGiftDsStage.Selection);
            if(row==65535){Stage=JohnGiftDsStage.Finished;return;}
            if(row<0||row>=Count)throw new ArgumentOutOfRangeException("row");
            selected=candidates[row];Stage=JohnGiftDsStage.ItemDisplay;
        }
        public void CompleteItemDisplay(byte[] returnedState){Require(JohnGiftDsStage.ItemDisplay);Adopt(returnedState);Stage=JohnGiftDsStage.Confirmation;}
        public void Confirm(bool yes)
        {
            Require(JohnGiftDsStage.Confirmation);
            if(!yes){Stage=JohnGiftDsStage.Selection;return;}
            byte[] item=ItemRecord(selected);int category=item[19]&15;
            bool match=type==3||(type==0&&category==10)||(type==1&&category==11);
            gain=Math.Min(10,(int)item[18])*(match?2:1);
            MatchMessage=!match?0:type==0?0x142:type==1?0x143:0x144;
            extra=match&&state[record+15]>=80;
            Stage=JohnGiftDsStage.Response; // MSG141 then optional MatchMessage, before any commit.
        }
        public void CompleteResponse()
        {Require(JohnGiftDsStage.Response);Stage=extra?JohnGiftDsStage.ExtraWait:JohnGiftDsStage.CommonWait;}
        public void CompleteExtraWait(byte[] returnedState)
        {Require(JohnGiftDsStage.ExtraWait);Adopt(returnedState);Stage=JohnGiftDsStage.CommonWait;} // MSG145 follows this wait
        public void CompleteCommonWait(byte[] returnedState)
        {
            Require(JohnGiftDsStage.CommonWait);Check(returnedState);var next=(byte[])returnedState.Clone();
            next[record+15]=(byte)Math.Min(100,next[record+15]+gain);
            for(int i=0;i<20;i++)if(next[0x2e57+i]==selected){next[0x2e57+i]=255;break;}
            state=next;Stage=JohnGiftDsStage.Finished; // Inventory callback owns one796D; outer75A7 skips7EAC/796D for code1. No extra charge.
        }
        public void CompleteEmptyWait(byte[] returnedState){Require(JohnGiftDsStage.EmptyWait);Adopt(returnedState);Stage=JohnGiftDsStage.Finished;}
    }
}
