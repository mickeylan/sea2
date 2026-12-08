using System;
namespace Sea2.Prototype
{
    // Source20 pure posted-price calculation. No UI, RNG or transaction-log owner.
    // Prepare returns a proposal only; callers must not publish it without source log.
    public static class JohnPostedPurchase
    {
        static readonly byte[] Thresholds={6,10,17,21,26,31,33,36,40,46};
        static int W(byte[] s,int a){return s[a]|s[a+1]<<8;}
        static void W(byte[] s,int a,int v){s[a]=(byte)v;s[a+1]=(byte)(v>>8);}
        static uint Money(byte[] s){return (uint)W(s,0x12ae)|((uint)W(s,0x12b0)<<16);}
        static void Check(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("Career DS64K");}
        public static int Group(int good)
        {if(good<0||good>255)throw new ArgumentOutOfRangeException("good");for(int i=0;i<10;i++)if(good<Thresholds[i])return i;return 0;}
        public static int Occupied(byte[] s,int ship)
        {
            Check(s);if(ship<0||ship>=10)throw new ArgumentOutOfRangeException("ship");int d=0x52d4+30*ship;
            int n=(short)W(s,d+2)/10+W(s,d+4)+W(s,d+6)+(short)W(s,d)/10;
            for(int j=0;j<5;j++)if(s[d+0x16+j]!=255)n+=W(s,d+0x0c+2*j);return n;
        }
        static int Ship(byte[] s,int ship){return 0x2e76+133*s[0x12e2]+0x2b+9*ship;}
        public static int Capacity(byte[] s,int ship)
        {Check(s);if(ship<0||ship>=10)throw new ArgumentOutOfRangeException("ship");return (short)W(s,0x5892+22*s[Ship(s,ship)+7]+0x14);}
        public static int ShipGate(byte[] s,int ship)
        {
            int occupied=Occupied(s,ship),bits=Capacity(s,ship)>occupied?1:0,d=0x52d4+30*ship;
            for(int j=0;j<5;j++)if(s[d+0x16+j]==255){bits|=2;break;}return bits;
        }
        static int Extended(byte[] s){return 0x6a80+37*s[0xcae];}
        public static int Good(byte[] s,int row)
        {
            Check(s);if(row<0||row>9)throw new ArgumentOutOfRangeException("row");int e=Extended(s),sector=0x78f4+128*s[e+0x21];
            int g=row==9?s[e+0x1a]:s[sector+0x6e+row];
            int threshold=row==9?s[e+0x1b]:s[sector+0x77+row];
            if(g==255||10*threshold>W(s,e)||(row==9&&s[e+0x0e+Group(g)]>=90))throw new InvalidOperationException("Unavailable market row");return g;
        }
        public static bool HasPricePrivilege(byte[] s)
        {
            Check(s);int nation=s[0x5f54+22*s[0xcae]+0x15]&7;
            if(nation<6)for(int i=0;i<20;i++)if(unchecked((byte)(s[0x2e57+i]-nation))==0x23)return true;
            return false;
        }
        // 24BE5 CMP1/SBB/AND1/ADD2FA: the non-privileged branch is 02FB.
        public static int IntroMessage(byte[] s){return HasPricePrivilege(s)?0x2fa:0x2fb;}
        public static int Price(byte[] s,int row)
        {
            int good=Good(s,row),e=Extended(s),sector=0x78f4+128*s[e+0x21];
            // 244AF/244D3 IMUL signed word, then3722 signed32 division.
            int basePrice=(short)W(s,row==9?e+0x18:sector+0x5c+2*row);
            int p=basePrice*(s[e+0x0e+Group(good)]+50)/100;
            return unchecked((ushort)(p*(HasPricePrivilege(s)?10:12)))/10;
        }
        public static int Maximum(byte[] s,int row,int ship)
        {return MaximumAtPrice(s,row,ship,Price(s,row));}
        public static int MaximumAtPrice(byte[] s,int row,int ship,int price)
        {
            Check(s);if(ship<0||ship>=10)throw new ArgumentOutOfRangeException("ship");
            if(price<0||price>65535)throw new ArgumentOutOfRangeException("price");
            Good(s,row);
            if((s[Ship(s,ship)+8]&0x30)!=0x10||(s[0x52d4+30*ship+0x1b]&0x80)!=0||ShipGate(s,ship)!=3)throw new InvalidOperationException("Ship not admitted for buy");
            if(price==0)throw new NotSupportedException("Zero-price division");
            return (int)Math.Min(Money(s)/(uint)price,(uint)(Capacity(s,ship)-Occupied(s,ship)));
        }
        public static byte[] Prepare(byte[] s,int row,int ship,int quantity)
        {return PrepareAtPrice(s,row,ship,quantity,Price(s,row));}
        public static byte[] PrepareAtPrice(byte[] s,int row,int ship,int quantity,int price)
        {
            int max=MaximumAtPrice(s,row,ship,price);if(quantity<0||quantity>max)throw new ArgumentOutOfRangeException("quantity");
            var next=(byte[])s.Clone();if(quantity==0)return next;
            int good=Good(s,row),d=0x52d4+30*ship,j=0;
            while(j<5&&s[d+0x16+j]!=255&&s[d+0x16+j]!=good)j++;
            if(j==5)throw new InvalidOperationException("No cargo slot");
            uint cost=(uint)quantity*(uint)price,money=Money(s)-cost;W(next,0x12ae,(int)money);W(next,0x12b0,(int)(money>>16));
            next[d+0x16+j]=(byte)good;W(next,d+0x0c+2*j,W(s,d+0x0c+2*j)+quantity);
            int e=Extended(s),low=(ushort)cost,den=(ushort)(W(s,e)+500);if(den==0)throw new NotSupportedException("Source market zero denominator");
            int group=Group(good),d1=Math.Min(10,low/den),d2=Math.Min(3,low/1000);
            next[e+0x0e+group]=(byte)Math.Min(100,next[e+0x0e+group]+d1);
            for(int i=0;i<10;i++)next[e+0x0e+i]=(byte)Math.Min(100,next[e+0x0e+i]+d2);
            return next;
        }
    }
}
