using System;
namespace Sea2.Prototype
{
    public enum JohnBuyFlowStage { Goods, MarketWait, PriceChoice, ShipTable, Quantity, HagglingPending, ReentryPending, BlockMessagePending, Closed, HagglingOffer, HagglingResponse }

    // Bounded caller from the post-intro goods screen through repeat purchases.
    // Views must draw/wait/restore before delivering completion callbacks. This is
    // not permission to bypass missing original ROM glyphs in the normal Player.
    public sealed class JohnBuyFlow
    {
        JohnGoodsGrid grid;
        JohnPostedBuyController posted;
        JohnQuantityInput offer;
        bool simpleHaggling;
        int offeredPrice;
        public int HagglingResponseMessage { get; private set; }
        public void EnableSimpleHaggling(){simpleHaggling=true;}
        public bool HagglingResponseKey(int ascii)
        {
            Require(JohnBuyFlowStage.HagglingResponse);
            if(ascii!=13&&ascii!=27&&ascii!=48)return false;
            if(HagglingResponseMessage==11){Stage=JohnBuyFlowStage.HagglingPending;return true;}
            var next=new JohnPostedBuyController(Snapshot,SourceRow,offeredPrice);
            posted=next;QuotedPrice=offeredPrice;Stage=JohnBuyFlowStage.ShipTable;return true;
        }
        public int OfferValue { get { Require(JohnBuyFlowStage.HagglingOffer);return offer.Value; } }
        public int OfferMaximum { get { Require(JohnBuyFlowStage.HagglingOffer);return offer.Maximum; } }
        // Bounded246C2 MSG6 -> direct592A. Only the zero-offer return is closed;
        // positive bargaining still needs the original response/RNG branches.
        public void BeginHagglingOffer()
        {
            Require(JohnBuyFlowStage.HagglingPending);
            offer=new JohnQuantityInput(QuotedPrice);Stage=JohnBuyFlowStage.HagglingOffer;
        }
        public bool OfferKey(int ascii)
        {
            Require(JohnBuyFlowStage.HagglingOffer);
            // Refuse BEFORE confirming so the caller may clear and offer zero.
            // Do not turn a positive offer into an invented discount or cancel.
            if(ascii==13&&offer.Value>0&&offer.Value<=offer.Maximum)
            {
                if(!simpleHaggling)throw new NotSupportedException("Positive haggling response/RNG not covered");
                byte[] ds=Snapshot.State();int person=ds[0x12b5];
                int nation=ds[0x5f54+22*ds[0xcae]+0x15]&7;
                int rank=((nation^ds[0x12b6+50*person+0x31])&15)==0?ds[0x125a+14*person+13]:0;
                int floor=unchecked((ushort)(QuotedPrice*unchecked((ushort)(19-rank))))/20;
                int threshold=unchecked((ushort)(QuotedPrice-(unchecked((ushort)(QuotedPrice-floor))>>1)));
                if(offer.Value<threshold&&(unchecked((ushort)(threshold-floor))&0xfffe)!=0)
                    throw new NotSupportedException("Counteroffer/person intervention rendering not covered");
                offeredPrice=offer.Value;HagglingResponseMessage=offer.Value>=threshold?10:11;
                offer=null;Stage=JohnBuyFlowStage.HagglingResponse;return true;
            }
            bool consumed=offer.Key(ascii);
            if(offer.Confirmed)
            {
                offer=null;SourceRow=-1;quoteBytes=null;
                Stage=JohnBuyFlowStage.ReentryPending;ResumeReentry();
            }
            return consumed;
        }
        readonly JohnPostedQuote quote;
        internal Action BeforeReentry { get; set; } // Fault seam AFTER economic publication, never a renderer hook.
        public JohnPostedPurchaseSnapshot Snapshot { get; private set; }
        public JohnBuyFlowStage Stage { get; private set; }
        public int Selection { get { return grid.Selection; } }
        public int Count { get { return grid.Count; } }
        public int SourceRow { get; private set; }
        public int Speaker { get; private set; }
        public int Market { get; private set; }
        public int CommentMessage { get; private set; }
        public int QuotedPrice { get; private set; }
        public int BlockMessage { get; private set; }
        byte[] quoteBytes;
        public byte[] QuoteBytes { get { return quoteBytes==null?null:(byte[])quoteBytes.Clone(); } }
        public int QuantityMaximum { get { Require(JohnBuyFlowStage.Quantity);return posted.QuantityMaximum; } }
        public int QuantityValue { get { Require(JohnBuyFlowStage.Quantity);return posted.QuantityValue; } }
        public JohnBuyFlow(JohnPostedPurchaseSnapshot snapshot,JohnPostedQuote sourceQuote)
        {
            if(snapshot==null)throw new ArgumentNullException("snapshot");
            if(sourceQuote==null)throw new ArgumentNullException("sourceQuote");
            byte[] ds=snapshot.State();
            // Validate this post-intro caller independently; do not trust an arbitrary snapshot.
            new JohnBuyEntry(ds);
            var admittedGrid=new JohnGoodsGrid(ds);
            if(admittedGrid.Count==0)throw new NotSupportedException("No verified available goods");
            Snapshot=snapshot;quote=sourceQuote;grid=admittedGrid;
            Stage=JohnBuyFlowStage.Goods;SourceRow=-1;Speaker=255;
        }
        void Require(JohnBuyFlowStage stage)
        {if(Stage!=stage)throw new InvalidOperationException("Buy phase does not own this input");}
        public bool MoveGoods(int ascii)
        {Require(JohnBuyFlowStage.Goods);return grid.Move(ascii);}
        public void CancelGoods()
        {Require(JohnBuyFlowStage.Goods);Stage=JohnBuyFlowStage.Closed;}
        public void ChooseGoods()
        {
            Require(JohnBuyFlowStage.Goods);
            byte[] ds=Snapshot.State();int row=grid.SourceRow(grid.Selection),good=grid.Good(grid.Selection),price=grid.Price(grid.Selection);
            uint money=(uint)(ds[0x12ae]|ds[0x12af]<<8)|((uint)(ds[0x12b0]|ds[0x12b1]<<8)<<16);
            // Source affordability uses half price only as admission, not discount.
            // Its rejection dialogue is not yet supplied: do not enter another branch.
            if(price==0||money<(uint)(price/2))throw new NotSupportedException("Zero price or insufficient-money dialogue not covered");
            byte[] text=quote.FormatGoodWord(good,(ushort)price);
            int speaker=JohnTradeSpeaker.Select(ds),ext=0x6a80+37*ds[0xcae];
            int market=ds[ext+0x0e+JohnPostedPurchase.Group(good)];
            SourceRow=row;Speaker=speaker;Market=market;CommentMessage=market<=40?0x17:market<=60?0x19:0x18;
            QuotedPrice=price;quoteBytes=text;Stage=JohnBuyFlowStage.MarketWait;
        }
        public bool MarketWaitKey(int ascii)
        {
            Require(JohnBuyFlowStage.MarketWait);
            if(ascii!=13&&ascii!=27&&ascii!=48)return false;
            Stage=JohnBuyFlowStage.PriceChoice;return true;
        }
        public void CompletePriceChoice(JohnPriceChoice.Result result)
        {
            Require(JohnBuyFlowStage.PriceChoice);
            if(result==JohnPriceChoice.Result.Waiting)throw new ArgumentException("Choice has not restored", "result");
            if(result==JohnPriceChoice.Result.HagglingPending){Stage=JohnBuyFlowStage.HagglingPending;return;}
            if(result!=JohnPriceChoice.Result.PostedPriceYes)throw new ArgumentOutOfRangeException("result");
            var next=new JohnPostedBuyController(Snapshot,SourceRow);
            posted=next;Stage=JohnBuyFlowStage.ShipTable;
        }
        public void CompleteShipTable(int rawIndex)
        {
            Require(JohnBuyFlowStage.ShipTable);posted.CompleteShipTable(rawIndex);SyncPosted();
        }
        public bool QuantityKey(int ascii){return QuantityKey(ascii,null);}
        internal bool QuantityKey(int ascii,Action beforePublish)
        {
            Require(JohnBuyFlowStage.Quantity);
            bool consumed=posted.QuantityKey(ascii,beforePublish);SyncPosted();return consumed;
        }
        void SyncPosted()
        {
            if(posted.Stage==JohnPostedBuyStage.ShipTable){Stage=JohnBuyFlowStage.ShipTable;return;}
            if(posted.Stage==JohnPostedBuyStage.Quantity){Stage=JohnBuyFlowStage.Quantity;return;}
            // The controller has already committed BOTH DS and log. Publish its one
            // immutable owner before any fallible redraw/admission work. A failure
            // must never expose stale money or leave Enter able to buy twice.
            Snapshot=posted.Snapshot;posted=null;SourceRow=-1;quoteBytes=null;
            Stage=JohnBuyFlowStage.ReentryPending;
            ResumeReentry();
        }
        public bool CompleteBlockMessage(int ascii)
        {
            Require(JohnBuyFlowStage.BlockMessagePending);
            if(ascii!=13&&ascii!=27&&ascii!=48)return false;
            Stage=JohnBuyFlowStage.Closed;return true;
        }
        public void ResumeReentry()
        {
            Require(JohnBuyFlowStage.ReentryPending);
            if(BeforeReentry!=null)BeforeReentry();
            byte[] ds=Snapshot.State();
            int block=JohnBuyEntry.ReentryBlockMessage(ds);
            var nextGrid=block==0?new JohnGoodsGrid(ds):null;
            // Source24917 reuses the original local list, not a newly filtered list.
            // Until retained-row pricing is covered, refuse changed lists explicitly.
            bool changed=false;
            if(nextGrid!=null)
            {
                changed=nextGrid.Count!=grid.Count;
                if(!changed)for(int i=0;i<grid.Count;i++)if(nextGrid.SourceRow(i)!=grid.SourceRow(i)){changed=true;break;}
            }
            BlockMessage=block;
            if(block!=0){Stage=JohnBuyFlowStage.BlockMessagePending;return;}
            if(changed){Stage=JohnBuyFlowStage.ReentryPending;return;}
            grid=nextGrid;Stage=JohnBuyFlowStage.Goods;
        }
    }
}
