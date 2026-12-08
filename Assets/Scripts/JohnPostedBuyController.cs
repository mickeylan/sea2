using System;
namespace Sea2.Prototype
{
    public enum JohnPostedBuyStage { ShipTable, Quantity, GoodsPending }

    // Starts AFTER posted-price Yes. Pure bounded caller, not normal UI wiring.
    // TABLE polls/render/restore and their RNG remain caller-owned; quantity has no RNG.
    public sealed class JohnPostedBuyController
    {
        readonly int row;
        readonly int price;
        readonly int candidate;
        JohnQuantityInput quantity;
        public JohnPostedPurchaseSnapshot Snapshot { get; private set; }
        public JohnPostedBuyStage Stage { get; private set; }
        public int SelectedShip { get; private set; }
        public int RechooseCount { get; private set; }
        public int QuantityMaximum { get { RequireQuantity();return quantity.Maximum; } }
        public int QuantityValue { get { RequireQuantity();return quantity.Value; } }
        public int RangeRestarts { get { RequireQuantity();return quantity.RangeRestarts; } }

        public JohnPostedBuyController(JohnPostedPurchaseSnapshot snapshot,int sourceRow)
            : this(snapshot,sourceRow,JohnPostedPurchase.Price(snapshot.State(),sourceRow)) {}
        public JohnPostedBuyController(JohnPostedPurchaseSnapshot snapshot,int sourceRow,int agreedPrice)
        {
            if(agreedPrice<=0||agreedPrice>65535)throw new ArgumentOutOfRangeException("agreedPrice");
            price=agreedPrice;
            if(snapshot==null)throw new ArgumentNullException("snapshot");
            byte[] ds=snapshot.State();JohnPostedPurchase.Good(ds,sourceRow);
            // Match the verified one-candidate TABLE contract without filtering ShipGate.
            int fleet=0x2e76+133*ds[0x12e2],count=0,ship=-1;
            for(int i=0;i<10;i++)if((ds[fleet+0x2b+9*i+8]&0x30)==0x10){ship=i;count++;}
            if(count!=1||(ds[0x538]|ds[0x539]<<8)!=ship)
                throw new NotSupportedException("Only verified one-candidate TABLE mapping covered");
            row=sourceRow;candidate=ship;Snapshot=snapshot;SelectedShip=-1;Stage=JohnPostedBuyStage.ShipTable;
        }
        void RequireQuantity()
        {if(Stage!=JohnPostedBuyStage.Quantity)throw new InvalidOperationException("Not in direct quantity entry");}

        // RAW AX84 TABLE result, NOT JohnShipTableScreen.Choose's already-mapped ship.
        // The view must restore before delivering this result. FFFF is TABLE cancel.
        public void CompleteShipTable(int tableIndex)
        {
            if(Stage!=JohnPostedBuyStage.ShipTable)throw new InvalidOperationException("Not waiting for TABLE");
            if(tableIndex==0xffff){Stage=JohnPostedBuyStage.GoodsPending;return;}
            if(tableIndex!=0)throw new ArgumentOutOfRangeException("tableIndex");
            byte[] ds=Snapshot.State();int ship=ds[0x538+2*tableIndex]|ds[0x539+2*tableIndex]<<8;
            if(ship!=candidate)throw new InvalidOperationException("TABLE mapping changed");
            // 244FD/24524: map538, call24340, CMP3/JNE24511 to request TABLE again.
            if(JohnPostedPurchase.ShipGate(ds,ship)!=3){RechooseCount++;return;}
            // Preserve Maximum's conservative unsupported-state refusals (including bit80).
            var input=new JohnQuantityInput(JohnPostedPurchase.MaximumAtPrice(ds,row,ship,price));
            quantity=input;SelectedShip=ship;Stage=JohnPostedBuyStage.Quantity;
            // Caller may display MSG9 here, then direct592A: no extra wait/YesNo.
        }
        public bool QuantityKey(int ascii){return QuantityKey(ascii,null);}
        // Internal fault seam forwarded to the snapshot AFTER both DS and log are staged.
        internal bool QuantityKey(int ascii,Action beforePublish)
        {
            if(Stage!=JohnPostedBuyStage.Quantity)return false;
            // A failed publication retains the confirmed input; only Enter may retry it.
            if(quantity.Confirmed){if(ascii!=13)return false;}
            else if(!quantity.Key(ascii))return false;
            if(!quantity.Confirmed)return true;
            var next=Snapshot.PreparePurchaseAtPrice(row,SelectedShip,quantity.Value,price,beforePublish);
            Snapshot=next; // The only economic publication: one immutable DS+log reference.
            Stage=JohnPostedBuyStage.GoodsPending;return true;
        }
    }
}
