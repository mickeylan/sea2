using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    public enum JohnSaleStage { ShipTable82, CargoList, Quantity, EmptyMessage15, Cleanup796D, Reentry, Closed }
    // Image24DBF caller +24C01/24CEA. Raw TABLE indices are never ship/good IDs.
    // Renderer/input cadence are explicit owners; this class does not draw menus.
    public sealed class JohnSaleFlow
    {
        int[] rows=new int[0];
        int ship=-1,slot=-1;
        JohnQuantityInput quantity;
        public JohnPostedPurchaseSnapshot Snapshot {get;private set;}
        public JohnSaleStage Stage {get;private set;}
        public int Ship {get{return ship;}}
        public int CargoSlot {get{return slot;}}
        public int[] Rows {get{return (int[])rows.Clone();}}
        public int QuantityValue {get{Require(JohnSaleStage.Quantity);return quantity.Value;}}
        public int QuantityMaximum {get;private set;}
        public JohnSaleFlow(JohnPostedPurchaseSnapshot snapshot)
        {
            if(snapshot==null)throw new ArgumentNullException("snapshot");Snapshot=snapshot;
            byte[] s=Snapshot.State();bool any=false;
            int fleet=Fleet(s);for(int i=0;i<10;i++)if((s[fleet+9*i+8]&0x30)==0x10)any=true;
            if(!any){Stage=JohnSaleStage.Closed;return;}
            RebuildShips(true);
        }
        static int Fleet(byte[] s)
        {
            if(s[0x12e2]>=70)throw new NotSupportedException("Fleet outside source70 records");
            return 0x2e76+133*s[0x12e2]+0x2b;
        }
        void Require(JohnSaleStage expected){if(Stage!=expected)throw new InvalidOperationException("Unexpected sale stage "+Stage);}
        void PublishScratch(byte[] s){Snapshot=new JohnPostedPurchaseSnapshot(s,Snapshot.TradeLogState());}
        void RebuildShips(bool notifyEmpty)
        {
            byte[] s=Snapshot.State();int fleet=Fleet(s);var valid=new List<int>();var cargo=new List<int>();
            for(int i=0;i<10;i++)if((s[fleet+9*i+8]&0x30)==0x10)valid.Add(i);
            // 2DEA first writes the complete valid mapping;24C01 compresses in place.
            for(int i=0;i<valid.Count;i++){s[0x538+2*i]=(byte)valid[i];s[0x539+2*i]=0;}
            foreach(int i in valid)if(JohnCargoSale.HasCargo(s,i))cargo.Add(i);
            for(int i=0;i<cargo.Count;i++){s[0x538+2*i]=(byte)cargo[i];s[0x539+2*i]=0;}
            rows=cargo.ToArray();PublishScratch(s);
            Stage=rows.Length!=0?JohnSaleStage.ShipTable82:notifyEmpty?JohnSaleStage.EmptyMessage15:JohnSaleStage.Closed;
        }
        public void ChooseShip(int rawRow)
        {
            Require(JohnSaleStage.ShipTable82);
            if(rawRow==65535){Stage=JohnSaleStage.Closed;return;}
            if(rawRow<0||rawRow>=rows.Length)throw new ArgumentOutOfRangeException("rawRow");
            byte[] s=Snapshot.State();ship=s[0x538+2*rawRow];
            if(ship>=10)throw new NotSupportedException("Ship TABLE mapping outside source slots");
            RebuildCargo();
        }
        void RebuildCargo()
        {
            byte[] s=Snapshot.State();
            if(!JohnCargoSale.HasCargo(s,ship)){Stage=JohnSaleStage.EmptyMessage15;return;}
            rows=JohnCargoSale.VisibleCargoSlots(s,ship);
            for(int i=0;i<rows.Length;i++){s[0x538+2*i]=(byte)rows[i];s[0x539+2*i]=0;}
            PublishScratch(s);Stage=JohnSaleStage.CargoList;
        }
        public void ChooseCargo(int rawRow)
        {
            Require(JohnSaleStage.CargoList);
            if(rawRow==255){RebuildShips(false);return;}
            if(rawRow<0||rawRow>=rows.Length)throw new ArgumentOutOfRangeException("rawRow");
            byte[] s=Snapshot.State();slot=s[0x538+2*rawRow];
            QuantityMaximum=JohnCargoSale.QuantityMaximum(s,ship,slot);
            if(QuantityMaximum<0)throw new NotSupportedException("Source signed negative quantity domain");
            quantity=new JohnQuantityInput(QuantityMaximum);Stage=JohnSaleStage.Quantity;
        }
        public bool QuantityKey(int ascii){return QuantityKey(ascii,null);}
        internal bool QuantityKey(int ascii,Action beforePublish)
        {
            Require(JohnSaleStage.Quantity);
            if(quantity.Confirmed){if(ascii!=13)return false;}
            else if(!quantity.Key(ascii))return false;
            if(!quantity.Confirmed)return true;
            // Stage BOTH values before single-reference publication; no purchase log.
            byte[] s=JohnCargoSale.Prepare(Snapshot.State(),ship,slot,quantity.Value);
            var candidate=new JohnPostedPurchaseSnapshot(s,Snapshot.TradeLogState());
            if(beforePublish!=null)beforePublish();
            Snapshot=candidate;quantity=null;Stage=JohnSaleStage.Reentry;
            ResumeReentry();return true;
        }
        public void ResumeReentry(){Require(JohnSaleStage.Reentry);RebuildCargo();}
        // 490B's source wait accepts Enter/Esc/0, not Space; no TABLE poll here.
        public bool EmptyWaitKey(int ascii)
        {
            Require(JohnSaleStage.EmptyMessage15);if(ascii!=13&&ascii!=27&&ascii!=48)return false;
            Stage=JohnSaleStage.Cleanup796D;return true;
        }
        public void CompleteCleanup(){Require(JohnSaleStage.Cleanup796D);RebuildShips(false);}
    }
}
