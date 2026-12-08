using System;
namespace Sea2.Prototype
{
    // Source24399/24BD9 admission and147AB intro wait. No transaction/RNG.
    public sealed class JohnBuyEntry
    {
        readonly byte[] state;
        public int Message { get; private set; }
        public bool WaitingIntro { get; private set; }
        public bool GoodsPending { get; private set; }
        public JohnBuyEntry(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");
            state=(byte[])ds.Clone();int fleet=0x2e76+133*state[0x12e2],eligible=0;
            for(int i=0;i<10;i++)if((state[fleet+0x2b+9*i+8]&0x30)==0x10)eligible++;
            if(eligible==0)throw new InvalidOperationException("No actual eligible ships.");
            int block=ReentryBlockMessage(state);
            if(block!=0)throw new NotSupportedException("Buy admission requires source MESSAGE"+block.ToString("X4"));
            Message=JohnPostedPurchase.IntroMessage(state);WaitingIntro=true;
        }
        // 24399 recheck after244FD return; does not replay introductory02FB/02FA.
        public static int ReentryBlockMessage(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");
            int bits=0;
            for(int i=0;i<10;i++)if((ds[0x52d4+30*i+0x1b]&0x80)==0)bits|=JohnPostedPurchase.ShipGate(ds,i);
            if(bits!=3)return bits==1?0x1b:0x1a;
            return (ds[0x12ae]|ds[0x12af]|ds[0x12b0]|ds[0x12b1])==0?0x1c:0;
        }
        public byte[] State(){return(byte[])state.Clone();}
        public bool AdvanceIntro(int ascii)
        {
            if(!WaitingIntro||(ascii!=13&&ascii!=27&&ascii!=48))return false;
            WaitingIntro=false;GoodsPending=true;return true;
        }
    }
}
