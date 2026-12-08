using System;
namespace Sea2.Prototype
{
    // Conditional semantic adapter for authenticated group0/0 port0 slot1.
    // DOS handles/heap segments/seed/window stacks are NOT synthesized here.
    public sealed class JohnOrdinarySlot1Entry
    {
        readonly byte[] state;
        public int DisabledMask { get; private set; }
        public bool PortraitGreeting { get; private set; }
        public int PublicCursor { get { return 0x3dd; } }
        public int JohnCursor { get { return 0x3cc; } }
        public byte[] State(){return (byte[])state.Clone();}
        static int W(byte[] s,int p){return s[p&65535]|s[(p+1)&65535]<<8;}
        static void P(byte[] s,int p,int v){s[p&65535]=(byte)v;s[(p+1)&65535]=(byte)(v>>8);}
        public JohnOrdinarySlot1Entry(byte[] publicBank,byte[] retained,byte time)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("DS64K");
            var s=(byte[])retained.Clone();
            if(s[0x12b5]!=0||s[0xcae]!=0||s[0xd5e]!=0||s[0xd5f]!=0||s[0xcd4]!=0||s[0xcd5]!=0||(s[0xca4]&0x40)==0)
                throw new NotSupportedException("Slot1 requires real John/port0/enabled group0/0");
            if(time>=12&&time<24)throw new NotSupportedException("Slot1 closed hours");
            if((s[0xcd6]&0x23)!=0x23)throw new NotSupportedException("John first slot1 record needs dialogue, not ordinary handler");
            int t=s[0x1267],m=Math.Max(W(s,0x125a),Math.Max(W(s,0x125c),W(s,0x125e)));
            int q=(500*(t+1)*(t+1))&65535;
            if(t<=8&&q<=m)throw new NotSupportedException("Public alternate branch unsupported; retained state unchanged");
            int actor=W(s,0xc2ce),fleet=W(s,0xc2d4);
            if(actor!=0x12b6||fleet+0x85>=65536||W(s,0xc2dc)!=0x6a80)
                throw new NotSupportedException("Initial actor/fleet/city pointer contract not retained");
            int culture=s[0x5f69]&7;
            if(culture!=6&&s[0x125a+6+culture]<80)throw new NotSupportedException("Original low-affinity RNG/dialogue branch unsupported");
            // First public selector is wildcard306; first John selector296 shadows7F9.
            // Execute against actual retained bytes, never a new template.
            P(s,0xcba,W(s,0xcba)+1);s[0x535]=time;
            var common=new JohnFirstTradeEvent(publicBank,s);common.ExecutePublic();s=common.State();
            if(common.PublicReturn==0||W(s,0xde6)!=0)throw new NotSupportedException("Public owner blocks ordinary entry");
            // 55C2/5546 post23/2B six-node path; D5C clear is original entry write,
            // not an eligibility patch. No flag/variable/business opcode on this path.
            P(s,0xd5c,0);s[0xb876]=1;
            int a=0,b=0;
            for(int i=0;i<30;i++)
            {
                int r=0x2bde+19*i,f=s[r+0x12];if(s[r+0xe]!=s[0xcae]||(f&8)==0)continue;
                if((f&0x40)!=0){if(a==0&&(s[actor+0x31]&0x10)==0)a=r;}
                else if(b==0)b=r;
            }
            if(b!=0&&(s[actor+0x31]&0x10)!=0&&(s[(W(s,0xaeee)+0x12)&65535]&1)==0)b=0;
            s[0xaee8]=(byte)(s[actor+0x22]/3);P(s,0xaeec,a);P(s,0xaeee,b);
            // Exact natural initial pair is not zero. 788F returns immediately
            // when actor bit10 is clear, so AEEE does not imply an extra message.
            if((a!=0&&a!=0x2bde)||(b!=0&&b!=0x2bf1)||(b!=0&&(s[actor+0x31]&0x10)!=0))
                throw new NotSupportedException("Unclosed ordinary qualifier/extra dialogue branch");
            PortraitGreeting=a!=0;
            int n=0;for(int i=0;i<10;i++)if((s[fleet+0x2b+9*i+8]&0x30)==0x10){P(s,0x538+2*n,i);n++;}
            DisabledMask=((s[0xcb0]&1)!=0?1:0)|(b==0?0x10:0)|(n==0?3:0);
            state=s;
        }
    }
}
