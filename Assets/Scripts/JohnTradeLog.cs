using System;
namespace Sea2.Prototype
{
    // Source 1E285/1E1FF independent C8E heap, not cargo average cost.
    // Entry buffer must come from the owning initialization, never a guessed save.
    public sealed class JohnTradeLog
    {
        readonly byte[] bytes;
        public JohnTradeLog(byte[] entry)
        {if(entry==null||entry.Length!=48*16)throw new ArgumentException("48x16 log owner required");bytes=(byte[])entry.Clone();}
        // 16990..169B1 fills the independent heap [0,300h) byte-for-byte FF.
        public static JohnTradeLog BeginNewGame()
        {
            var entry=new byte[48*16];
            for(int i=0;i<entry.Length;i++)entry[i]=255;
            return new JohnTradeLog(entry);
        }
        public byte[] State(){return(byte[])bytes.Clone();}
        static void Word(byte[] b,int a,int n){b[a]=(byte)n;b[a+1]=(byte)(n>>8);}
        public void AppendPostedPurchase(byte[] ds,int good,int price,int quantity)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            if(good<0||good>255||price<0||price>65535||quantity<1||quantity>65535)throw new ArgumentOutOfRangeException("purchase");
            int slot=0;while(slot<48&&(bytes[slot*16]!=255||bytes[slot*16+1]!=255))slot++;
            if(slot==48){Array.Copy(bytes,16,bytes,0,47*16);slot=47;}
            int a=16*slot;
            Word(bytes,a,unchecked((ushort)((12*ds[0x532]+ds[0x533])*31+ds[0x534])));
            Word(bytes,a+2,good);Word(bytes,a+4,price>>16);Word(bytes,a+6,12);Word(bytes,a+8,price);Word(bytes,a+10,quantity);
            // a+C..F retain prior heap bytes, including after a full-table shift.
        }
    }
}
