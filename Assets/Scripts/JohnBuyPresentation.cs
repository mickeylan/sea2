using System;
namespace Sea2.Prototype
{
    // Real widget orchestration: goods -> market147AB -> quote -> GRAPH0 ->
    // explicitTABLE -> MESSAGE9/directquantity -> atomicDS+log -> goods redraw.
    // No synthetic production font/implicitRNG: host polls13D90 only for Goods,
    // PriceChoice and visibleTABLE, never MarketWait or directquantity.
    public sealed class JohnBuyPresentation
    {
        readonly JohnGoodsScreen goods;
        readonly JohnMarketComment comment;
        readonly JohnPostedQuoteScreen quote;
        readonly JohnPriceChoice choice;
        readonly JohnShipTableScreen ships;
        readonly JohnQuantityScreen quantity;
        bool shipVisible;
        Func<int,byte[]> portText,portGlyph;
        bool blockVisible;
        public void EnablePortMessages(Func<int,byte[]> text,Func<int,byte[]> glyph)
        {
            if(text==null||glyph==null)throw new ArgumentNullException("Port source providers");
            portText=text;portGlyph=glyph;
        }
        public void EnableSimpleHaggling()
        {
            if(portText==null)throw new InvalidOperationException("Load source port messages first");
            Flow.EnableSimpleHaggling();
        }
        byte[] quantityUnderlay;
        byte[] offerUnderlay;
        public void ContinueHagglingControls()
        {
            if(!opened||Flow.Stage!=JohnBuyFlowStage.HagglingPending)throw new InvalidOperationException("Not awaiting offer presentation");
            // Stage the original prompt and numeric overlay before changing input ownership.
            var next=(byte[])canvas.Clone();quote.DrawHagglingPrompt(next,lineStep);
            var saved=(byte[])next.Clone();quantity.DrawValue(next,0,Flow.QuotedPrice,rom);
            Flow.BeginHagglingOffer();offerUnderlay=saved;Array.Copy(next,canvas,307200);
        }
        JohnPostedPurchaseSnapshot displayedEconomicOwner;
        readonly Func<int,byte[]> rom;
        readonly int lineStep;
        readonly byte[] canvas;
        readonly byte[] goodsUnderlay;
        JohnPostedQuoteCursor cursor;
        public JohnBuyFlow Flow { get; private set; }
        public byte[] Canvas { get { return (byte[])canvas.Clone(); } }
        public bool GenericPollRequired { get { return Flow.Stage==JohnBuyFlowStage.Goods||Flow.Stage==JohnBuyFlowStage.PriceChoice||(Flow.Stage==JohnBuyFlowStage.ShipTable&&shipVisible); } }
        public JohnBuyPresentation(JohnPostedPurchaseSnapshot snapshot,Func<string,byte[]> load,Func<int,byte[]> verifiedRom,int inheritedLineStep)
        {
            if(load==null)throw new ArgumentNullException("load");
            if(verifiedRom==null)throw new NotSupportedException("Verified original ROM glyph owner required");
            if(inheritedLineStep<0||inheritedLineStep>400)throw new ArgumentOutOfRangeException("inheritedLineStep");
            // Freeze every ASCII used by these widgets before constructing any view
            // state. A flaky/mutating provider cannot corrupt half a later frame.
            var glyphs=new System.Collections.Generic.Dictionary<int,byte[]>();
            foreach(int ch in new[]{32,45,48,49,50,51,52,53,54,55,56,57})
            {
                byte[] g=verifiedRom(ch);if(g==null||g.Length!=8)throw new ArgumentException("Expected original ROM8bytes");
                glyphs.Add(ch,(byte[])g.Clone());
            }
            rom=delegate(int ch){byte[] g;if(!glyphs.TryGetValue(ch,out g))throw new NotSupportedException("Unverified ASCII character");return(byte[])g.Clone();};
            lineStep=inheritedLineStep;
            byte[] ui=load("john-dialogue-ui.bytes"),catalog=load("john-posted-quote-catalog.bytes");
            Flow=new JohnBuyFlow(snapshot,new JohnPostedQuote(catalog));displayedEconomicOwner=snapshot;
            goods=new JohnGoodsScreen(load("john-goods-grid.bytes"),ui);
            comment=new JohnMarketComment(ui,load("john-market-comment.bytes"));comment.LoadMarketVariants(load("john-market-variants.bytes"));
            quote=new JohnPostedQuoteScreen(ui,catalog);choice=new JohnPriceChoice(load("john-price-choice.bytes"));
            quote.LoadQuantityPrompt(load("john-quantity-prompt.bytes"));
            quote.LoadHagglingPrompt(load("john-haggling-prompt.bytes"));
            ships=new JohnShipTableScreen(ui,load("john-shiptable-text.bytes"));
            quantity=new JohnQuantityScreen(load("john-quantity-screen.bytes"));
            canvas=new byte[307200];goodsUnderlay=new byte[307200];
        }
        // Explicit caller canvas instead of silently replacing the city/facility.
        public void Open(byte[] underlying)
        {
            if(underlying==null||underlying.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(opened)throw new InvalidOperationException("Presentation already opened");
            var next=(byte[])underlying.Clone();goods.Draw(next,new JohnGoodsGrid(Flow.Snapshot.State()),rom);
            Array.Copy(underlying,goodsUnderlay,307200);Array.Copy(next,canvas,307200);opened=true;
        }
        bool opened;
        // Explicit next-render boundary after Yes. Never consumes the Yes key a
        // second time as a ship choice. The host must await its next input poll.
        public void ContinuePostedControls()
        {
            if(!opened||Flow.Stage!=JohnBuyFlowStage.ShipTable||shipVisible)throw new InvalidOperationException("Not awaiting ship presentation");
            ships.Open(canvas,Flow.Snapshot.State(),rom);shipVisible=true;
        }
        public void ResumeReentry()
        {
            if(!opened)throw new InvalidOperationException("Open presentation first");
            Flow.ResumeReentry();FinishPostedView();
        }
        void FinishPostedView()
        {
            if(Flow.Stage==JohnBuyFlowStage.Goods)
                goods.Draw(canvas,new JohnGoodsGrid(Flow.Snapshot.State()),rom);
            if(Flow.Stage==JohnBuyFlowStage.BlockMessagePending&&portText!=null)
            {
                quote.DrawPortText(canvas,portText(Flow.BlockMessage),portGlyph,lineStep,delegate(byte ch){return rom(ch);});
                blockVisible=true;
            }
            // ReentryPending still preserves the committed owner if a retained
            // catalog changed; no fabricated refiltering fallback.
        }
        public bool Key(int ascii)
        {
            if(!opened)throw new InvalidOperationException("Open presentation first");
            if(Flow.Stage==JohnBuyFlowStage.HagglingResponse)
            {
                if(!Flow.HagglingResponseKey(ascii))return false;
                if(Flow.Stage==JohnBuyFlowStage.HagglingPending)ContinueHagglingControls();
                else
                {
                    quote.Draw(canvas,JohnPostedPurchase.Good(Flow.Snapshot.State(),Flow.SourceRow),(ushort)Flow.QuotedPrice,lineStep,delegate(byte ch){return rom(ch);});
                    // 24833 MESSAGE96 goes directly to244FD, without YesNo.
                }
                return true;
            }
            if(Flow.Stage==JohnBuyFlowStage.BlockMessagePending&&blockVisible)
            {
                if(!Flow.CompleteBlockMessage(ascii))return false;
                blockVisible=false;Array.Copy(goodsUnderlay,canvas,307200);return true;
            }
            if(Flow.Stage==JohnBuyFlowStage.Goods)
            {
                if(ascii==27||ascii==48){Flow.CancelGoods();Array.Copy(goodsUnderlay,canvas,307200);return true;}
                if(ascii==13)
                {
                    byte[] ds=Flow.Snapshot.State();
                    // Portrait coverage is checked BEFORE mutating the flow's stage.
                    if(JohnTradeSpeaker.Select(ds)!=69)throw new NotSupportedException("Uncovered speaker portrait");
                    Flow.ChooseGoods();comment.OpenMarketFromRoster(canvas,ds,Flow.Market);return true;
                }
                // The view and flow use the same source directions, not separate
                // synthetic selection values. Render a matching selection from DS.
                if(!Flow.MoveGoods(ascii))return false;
                var grid=new JohnGoodsGrid(Flow.Snapshot.State());
                for(int i=0;i<Flow.Selection/2;i++)grid.Move(31);
                if((Flow.Selection&1)!=0)grid.Move(28);
                goods.Draw(canvas,grid,rom);return true;
            }
            if(Flow.Stage==JohnBuyFlowStage.MarketWait)
            {
                if(!comment.CompleteWait(canvas,ascii))return false;
                cursor=quote.Draw(canvas,JohnPostedPurchase.Good(Flow.Snapshot.State(),Flow.SourceRow),(ushort)Flow.QuotedPrice,lineStep,delegate(byte ch){return rom(ch);});
                choice.Open(canvas,639,399,32,56,cursor.XByte,cursor.Y);
                if(!Flow.MarketWaitKey(ascii))throw new InvalidOperationException("Wait owner disagreement");
                return true;
            }
            if(Flow.Stage==JohnBuyFlowStage.PriceChoice)
            {
                if(!choice.Key(canvas,ascii))return false;
                if(choice.Outcome!=JohnPriceChoice.Result.Waiting)Flow.CompletePriceChoice(choice.Outcome);
                return true;
            }
            if(Flow.Stage==JohnBuyFlowStage.ShipTable&&shipVisible)
            {
                int mappedShip;if(!ships.Choose(canvas,ascii,out mappedShip))return false;
                shipVisible=false;
                // Verified one-candidate TABLE only: renderer already maps538,
                // while controller consumes RAW list index0 (FFFF for cancel).
                try { Flow.CompleteShipTable(mappedShip<0?0xffff:0); }
                finally
                {
                    // Maximum's unsupported-state guard can refuse AFTER TABLE
                    // restored. Keep the still-waiting selection visible/pollable;
                    // propagate the refusal without silently advancing economics.
                    if(Flow.Stage==JohnBuyFlowStage.ShipTable)ContinuePostedControls();
                }
                if(Flow.Stage==JohnBuyFlowStage.ShipTable)return true;
                if(Flow.Stage==JohnBuyFlowStage.Quantity)
                {
                    // 24539 MESSAGE9 -> direct592A, no extra C7/YesNo/RNG.
                    quote.DrawQuantityPrompt(canvas,lineStep);quantityUnderlay=(byte[])canvas.Clone();
                    quantity.DrawValue(canvas,Flow.QuantityValue,Flow.QuantityMaximum,rom);
                }
                else FinishPostedView();
                return true;
            }
            if(Flow.Stage==JohnBuyFlowStage.HagglingOffer&&offerUnderlay!=null)
            {
                bool consumed;
                try { consumed=Flow.OfferKey(ascii); }
                finally
                {
                    if(Flow.Stage!=JohnBuyFlowStage.HagglingOffer&&offerUnderlay!=null)
                    {Array.Copy(offerUnderlay,canvas,307200);offerUnderlay=null;}
                }
                if(Flow.Stage==JohnBuyFlowStage.HagglingOffer)
                    quantity.DrawValue(canvas,Flow.OfferValue,Flow.OfferMaximum,rom);
                else if(Flow.Stage==JohnBuyFlowStage.HagglingResponse)
                    quote.DrawPortText(canvas,portText(Flow.HagglingResponseMessage),portGlyph,lineStep,delegate(byte ch){return rom(ch);});
                else FinishPostedView();
                return consumed;
            }
            if(Flow.Stage==JohnBuyFlowStage.Quantity&&quantityUnderlay!=null)
            {
                bool consumed;
                try { consumed=Flow.QuantityKey(ascii); }
                finally
                {
                    // Reentry may throw AFTER atomic publication. Remove the
                    // numeric overlay even on that path; never leave a visible
                    // confirmed input inviting another Enter/purchase.
                    if(Flow.Stage!=JohnBuyFlowStage.Quantity&&quantityUnderlay!=null)
                    {
                        Array.Copy(quantityUnderlay,canvas,307200);quantityUnderlay=null;
                        if(!object.ReferenceEquals(displayedEconomicOwner,Flow.Snapshot))
                        {
                            // Positive trade calls8894 at246B7;8894 invokes869F
                            // for both original pages. One palette canvas needs
                            // one money-only repaint; zero/cancel invoke neither.
                            byte[] state=Flow.Snapshot.State();
                            uint money=(uint)(state[0x12ae]|state[0x12af]<<8|state[0x12b0]<<16|state[0x12b1]<<24);
                            JohnMoneyDisplay.Draw(canvas,money,delegate(byte ch){return rom(ch);});
                            JohnMoneyDisplay.Draw(goodsUnderlay,money,delegate(byte ch){return rom(ch);});
                            displayedEconomicOwner=Flow.Snapshot;
                        }
                    }
                }
                if(!consumed)return false;
                if(Flow.Stage==JohnBuyFlowStage.Quantity)
                    quantity.DrawValue(canvas,Flow.QuantityValue,Flow.QuantityMaximum,rom);
                else FinishPostedView();
                return true;
            }
            return false; // No invisible ship choice or haggling cancellation.
        }
    }
}
