using System;
namespace Sea2.Prototype
{
    // Normalized item view: Item12/13 are source byte offsets 0x12/0x13.
    // Null slots mean absent in this model, NOT a guessed career DS encoding.
    public sealed class JohnGiftItem
    {
        public int ItemId { get; private set; }
        public byte Item12 { get; private set; }
        public byte Item13 { get; private set; }
        public JohnGiftItem(int itemId, byte item12, byte item13)
        {
            if(itemId<0)throw new ArgumentOutOfRangeException("itemId");
            ItemId=itemId;Item12=item12;Item13=item13;
        }
    }

    public enum JohnGiftStage
    {
        EmptyInventoryPending, Selection, Confirmation, ResponsePending,
        MatchedHighRelationWait, Message145, CommonWait, Finished
    }

    // 26A64 business ports only. Inventory layout/deletion compaction and unknown
    // messages/menu rendering are NOT inferred. No career DS adapter or Player wiring.
    public sealed class JohnFacility1GiftFlow
    {
        readonly JohnGiftItem[] rows;
        readonly byte recipientType;
        JohnGiftItem[] inventory;
        int selectedRow=-1;
        public JohnGiftStage Stage { get; private set; }
        public byte Relation { get; private set; }
        public int Gain { get; private set; }
        public bool Matches { get; private set; }
        public int Count { get { return rows.Length; } }
        public int ConsumedSlot { get; private set; }
        public int? MessageId { get { return Stage==JohnGiftStage.Message145?(int?)0x145:null; } }
        public JohnGiftItem[] Inventory() { return (JohnGiftItem[])inventory.Clone(); }
        public JohnGiftItem Row(int row)
        {
            if(row<0||row>=Count)throw new ArgumentOutOfRangeException("row");
            return rows[row];
        }
        public JohnFacility1GiftFlow(byte relation, byte type, JohnGiftItem[] slots)
        {
            if(type>3)throw new ArgumentOutOfRangeException("type", "Explicit decoded recipient type0..3 required");
            if(slots==null||slots.Length!=20)throw new ArgumentException("Exactly20 normalized inventory slots required");
            Relation=relation;recipientType=type;inventory=(JohnGiftItem[])slots.Clone();ConsumedSlot=-1;
            int count=0;
            for(int i=0;i<20;i++)if(IsGift(inventory[i]))count++;
            rows=new JohnGiftItem[count];int row=0;
            for(int i=0;i<20;i++)if(IsGift(inventory[i]))rows[row++]=inventory[i];
            Stage=count==0?JohnGiftStage.EmptyInventoryPending:JohnGiftStage.Selection;
        }
        static bool IsGift(JohnGiftItem item)
        {return item!=null&&((item.Item13&15)==10||(item.Item13&15)==11);}
        void Require(JohnGiftStage expected)
        {if(Stage!=expected)throw new InvalidOperationException("Unexpected26A64 phase "+Stage);}
        public void CompleteEmptyInventory()
        {Require(JohnGiftStage.EmptyInventoryPending);Stage=JohnGiftStage.Finished;}
        public void CancelSelection()
        {Require(JohnGiftStage.Selection);Stage=JohnGiftStage.Finished;}
        public void Select(int row)
        {
            Require(JohnGiftStage.Selection);Row(row);selectedRow=row;
            Stage=JohnGiftStage.Confirmation;
        }
        public void Confirm(bool yes)
        {
            Require(JohnGiftStage.Confirmation);
            if(!yes){selectedRow=-1;Stage=JohnGiftStage.Selection;return;}
            JohnGiftItem item=rows[selectedRow];int category=item.Item13&15;
            Matches=recipientType==3||(recipientType==0&&category==10)||(recipientType==1&&category==11);
            Gain=Math.Min((int)item.Item12,10)*(Matches?2:1);
            Stage=Matches&&Relation>=80?JohnGiftStage.MatchedHighRelationWait:JohnGiftStage.ResponsePending;
        }
        // Actual response owners acknowledge their work; unknown text stays pending.
        // High-relation match MUST finish its first wait before MSG145 can be shown.
        public void CompleteMatchedHighRelationWait()
        {Require(JohnGiftStage.MatchedHighRelationWait);Stage=JohnGiftStage.Message145;}
        public void CompleteResponse()
        {
            if(Stage!=JohnGiftStage.ResponsePending&&Stage!=JohnGiftStage.Message145)
                throw new InvalidOperationException("Response not active: "+Stage);
            Stage=JohnGiftStage.CommonWait;
        }
        public void CompleteCommonWait()
        {
            Require(JohnGiftStage.CommonWait);
            int itemId=rows[selectedRow].ItemId,first=-1;
            for(int i=0;i<20;i++)if(inventory[i]!=null&&inventory[i].ItemId==itemId){first=i;break;}
            if(first<0)throw new InvalidOperationException("Selected itemId no longer in inventory");
            // Source ordering: common wait, cap relation, then remove FIRST id,
            // not the selected duplicate's slot. Zero gain/capped relation still consume.
            Relation=(byte)Math.Min(100,(int)Relation+Gain);
            var next=(JohnGiftItem[])inventory.Clone();next[first]=null;
            inventory=next;ConsumedSlot=first;Stage=JohnGiftStage.Finished;
        }
    }
}
