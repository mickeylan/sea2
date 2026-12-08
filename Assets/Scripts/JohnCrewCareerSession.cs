using System;
namespace Sea2.Prototype
{
    // DS adapter for the returned 2591F/259CE contract, NOT a facility dispatcher.
    // Admission dialogue/low-E confirmation and actual source UI remain caller-owned.
    // The entry factor and protagonist rank must come from that admitted caller.
    public sealed class JohnCrewCareerSession
    {
        byte[] state;
        readonly JohnCrewFlow flow;
        readonly int fleet;
        public JohnCrewStage Stage { get { return flow.Stage; } }
        public int Remaining { get { return flow.Remaining; } }
        public int QuantityMaximum { get { return flow.QuantityMaximum; } }
        public int MessageId { get { return flow.MessageId; } }
        public int MessageArgument { get { return flow.MessageArgument; } }
        public byte[] State(){return (byte[])state.Clone();}
        static int W(byte[] s,int a){return s[a]|s[a+1]<<8;}
        static void W(byte[] s,int a,int value){s[a]=unchecked((byte)value);s[a+1]=unchecked((byte)(value>>8));}
        static uint Money(byte[] s){return (uint)W(s,0x12ae)|((uint)W(s,0x12b0)<<16);}
        static int Ship(int fleet,int i){return 0x2e76+133*fleet+0x2b+9*i;}
        static JohnCrewSnapshot Read(byte[] ds,int fleet)
        {
            var crew=new ushort[10];var cap=new ushort[10];var status=new byte[10];var valid=new bool[10];
            for(int i=0;i<10;i++)
            {
                int ship=Ship(fleet,i);valid[i]=(ds[ship+8]&0x30)==0x10;
                if(!valid[i])continue; // Never dereference a released descriptor index.
                crew[i]=(ushort)W(ds,ship);
                cap[i]=(ushort)W(ds,0x5892+22*ds[ship+7]+0x12);
                status[i]=ds[0x52d4+30*i+0x1c];
            }
            return new JohnCrewSnapshot(crew,cap,status,Money(ds),ds[0xcb0],valid);
        }
        public static JohnCrewCareerSession BeginDistribution(byte[] ds)
        {return new JohnCrewCareerSession(ds,false,0,0,0);}
        public static JohnCrewCareerSession BeginHire(byte[] ds,byte entryFactor,byte rank,ushort count)
        {return new JohnCrewCareerSession(ds,true,entryFactor,rank,count);}
        JohnCrewCareerSession(byte[] ds,bool hiring,byte factor,byte rank,ushort count)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");
            // Known ordinary fleet domain only; do not follow an arbitrary pointer.
            fleet=ds[0x12e2];if(fleet>=70)throw new NotSupportedException("Fleet domain not closed");
            state=(byte[])ds.Clone();var owner=Read(state,fleet);
            if(!hiring){flow=JohnCrewFlow.BeginDistribution(owner);return;}
            if(count==0){flow=JohnCrewFlow.BeginHire(owner,0,0);return;}
            if((state[0xcb0]&1)!=0)throw new InvalidOperationException("Daily hire item disabled");
            int scale=W(ds,0x6a80+37*ds[0xcae]),freeTotal=0;bool any=false,space=false;
            ushort[] crew=owner.Crew(),capacity=owner.Capacity();bool[] valid=owner.Valid();
            for(int i=0;i<10;i++)if(valid[i])
            {
                any=true;int free=unchecked((ushort)(capacity[i]-crew[i]));space|=free!=0;
                freeTotal=unchecked((ushort)(freeTotal+free));
            }
            if(!any||!space||owner.Money<10)throw new InvalidOperationException("Hiring admission failed; source dialogue still required");
            int max=unchecked((short)JohnCrewArithmetic.Maximum(factor,(ushort)scale,rank,owner.Money,(ushort)freeTotal));
            if(count>max)throw new ArgumentOutOfRangeException("count");
            int cost=JohnCrewArithmetic.CostWord((ushort)scale,count);
            if(cost<0)throw new NotSupportedException("Abnormal signed payment domain not closed");
            if(owner.Money<(uint)cost)throw new NotSupportedException("Ignored source payment failure not closed");
            // Actual payment is separate from later per-ship writes/refund, as source.
            uint money=owner.Money-(uint)cost;
            W(state,0x12ae,(int)money);W(state,0x12b0,(int)(money>>16));
            owner=new JohnCrewSnapshot(crew,capacity,owner.State(),money,owner.Cb0,valid);
            flow=JohnCrewFlow.BeginHire(owner,count,(ushort)scale);
        }
        void Publish()
        {
            var next=(byte[])state.Clone();var owner=flow.Snapshot;
            ushort[] crew=owner.Crew();byte[] status=owner.State();bool[] valid=owner.Valid();
            for(int i=0;i<10;i++)if(valid[i])
            {
                W(next,Ship(fleet,i),crew[i]);next[0x52d4+30*i+0x1c]=status[i];
            }
            W(next,0x12ae,(int)owner.Money);W(next,0x12b0,(int)(owner.Money>>16));
            next[0xcb0]=owner.Cb0;state=next;
        }
        public void CompleteShipSelection(int mappedShip){flow.CompleteShipSelection(mappedShip);Publish();}
        public bool CompleteQuantity(int value){bool result=flow.CompleteQuantity(value);Publish();return result;}
        public void CompleteYesNo(bool yes){flow.CompleteYesNo(yes);Publish();}
        public void CompleteHireDisplayWait(){flow.CompleteHireDisplayWait();Publish();}
    }
}
