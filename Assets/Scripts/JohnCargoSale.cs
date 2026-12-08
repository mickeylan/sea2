using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // 24C88/24CEA/24E40..24F62, from the returned read-only port packet.
    // Pure proposal only: no claim of rendered MENU6 sell or source input cadence.
    public static class JohnCargoSale
    {
        static void Check(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("Career DS64K");}
        static int W(byte[] s,int a){return s[a]|s[a+1]<<8;}
        static void W(byte[] s,int a,int v){s[a]=unchecked((byte)v);s[a+1]=unchecked((byte)(v>>8));}
        static int Detail(int ship){if(ship<0||ship>=10)throw new ArgumentOutOfRangeException("ship");return 0x52d4+30*ship;}
        static int Extended(byte[] s){return 0x6a80+37*s[0xcae];}
        public static bool HasCargo(byte[] s,int ship)
        {
            Check(s);int d=Detail(ship);
            for(int i=0;i<5;i++)if(s[d+0x16+i]!=255)return true;
            return false;
        }
        public static int[] VisibleCargoSlots(byte[] s,int ship)
        {
            Check(s);int d=Detail(ship);var slots=new List<int>();
            for(int i=0;i<5;i++)if(s[d+0x16+i]<46)slots.Add(i);
            return slots.ToArray(); // Original row -> cargo SLOT, not commodity ID.
        }
        public static int Price(byte[] s,int good)
        {
            Check(s);if(good<0||good>=46)throw new ArgumentOutOfRangeException("good");
            int e=Extended(s),group=JohnPostedPurchase.Group(good);
            bool local=good==s[e+0x1a];
            int at=local?e+0x18:0x78f4+128*s[e+0x21]+2*good;
            int result=(short)W(s,at)*(50+s[e+0x0e+group])/(local?200:100);
            return unchecked((ushort)result);
        }
        public static int QuantityMaximum(byte[] s,int ship,int slot)
        {
            Check(s);int d=Detail(ship);
            if(slot<0||slot>=5)throw new ArgumentOutOfRangeException("slot");
            if(s[d+0x16+slot]>=46)throw new InvalidOperationException("Cargo slot not displayed");
            return (short)W(s,d+0x0c+2*slot); // Source CWD, not unsigned capacity.
        }
        public static byte[] Prepare(byte[] s,int ship,int slot,int quantity)
        {
            int maximum=QuantityMaximum(s,ship,slot);
            if(quantity<0||quantity>maximum)throw new ArgumentOutOfRangeException("quantity");
            int d=Detail(ship),good=s[d+0x16+slot],e=Extended(s),g=JohnPostedPurchase.Group(good);
            var next=(byte[])s.Clone();
            uint money=(uint)W(s,0x12ae)|((uint)W(s,0x12b0)<<16);
            uint proceeds=unchecked((uint)quantity*(uint)Price(next,good));
            money=unchecked(money+proceeds);W(next,0x12ae,(int)money);W(next,0x12b0,(int)(money>>16));
            int left=unchecked((ushort)(W(next,d+0x0c+2*slot)-quantity));W(next,d+0x0c+2*slot,left);
            int denominator=unchecked((ushort)(W(next,e)+500));
            if(denominator==0)throw new NotSupportedException("Source sale market zero divisor");
            // Second price read precedes the first market write. Quotient truncates
            // to LOW16 before min10, unlike the later LOW16 product/div1000.
            uint impact=(uint)quantity*(uint)Price(next,good)/(uint)denominator;
            int delta=Math.Min(10,(int)unchecked((ushort)impact));
            next[e+0x0e+g]-=(byte)Math.Min((int)next[e+0x0e+g],delta);
            // Third price MUST observe the preceding group decrease.
            int low=unchecked((ushort)(Price(next,good)*quantity));
            int spread=Math.Min(3,low/1000);
            for(int i=0;i<10;i++)next[e+0x0e+i]-=(byte)Math.Min((int)next[e+0x0e+i],spread);
            if(left==0)next[d+0x16+slot]=255;
            // No purchase log append: original direct sell CFG has no E3E5 call.
            // Quantity zero still follows source refresh/relist; caller owns that.
            return next;
        }
    }
}
