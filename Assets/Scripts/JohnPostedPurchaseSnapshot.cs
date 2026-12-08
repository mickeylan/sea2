using System;
namespace Sea2.Prototype
{
    // Pure in-memory DS + independent C8E log value, not a UI transaction owner.
    // Publish only the returned reference; exceptions leave the prior value intact.
    public sealed class JohnPostedPurchaseSnapshot
    {
        readonly byte[] state;
        readonly byte[] log;
        public JohnPostedPurchaseSnapshot(byte[] career, byte[] tradeLog)
        {
            if(career==null||career.Length!=65536)throw new ArgumentException("Career DS64K");
            if(tradeLog==null||tradeLog.Length!=48*16)throw new ArgumentException("48x16 log owner required");
            state=(byte[])career.Clone();log=(byte[])tradeLog.Clone();
        }
        public byte[] State(){return (byte[])state.Clone();}
        public byte[] TradeLogState(){return (byte[])log.Clone();}
        public JohnPostedPurchaseSnapshot PreparePostedPurchase(int row,int ship,int quantity)
        {return PreparePostedPurchase(row,ship,quantity,null);}
        // Internal fault seam: throw after BOTH staged values exist, before return.
        // Never called for quantity zero; no callback or mutable buffer is public.
        internal JohnPostedPurchaseSnapshot PreparePostedPurchase(int row,int ship,int quantity,Action beforePublish)
        {
            return PreparePurchaseAtPrice(row,ship,quantity,JohnPostedPurchase.Price(state,row),beforePublish);
        }
        internal JohnPostedPurchaseSnapshot PreparePurchaseAtPrice(int row,int ship,int quantity,int price,Action beforePublish)
        {
            byte[] next=JohnPostedPurchase.PrepareAtPrice(state,row,ship,quantity,price);
            if(quantity==0)return this;
            var nextLog=new JohnTradeLog(log);
            nextLog.AppendPostedPurchase(state,JohnPostedPurchase.Good(state,row),price,quantity);
            var candidate=new JohnPostedPurchaseSnapshot(next,nextLog.State());
            if(beforePublish!=null)beforePublish();
            return candidate;
        }
    }
}
