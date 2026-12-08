using System;
namespace Sea2.Prototype
{
    // Explicitly mapped values, NOT a guessed DS layout or normal Player owner.
    // The caller owns admission, hire payment, TABLE mapping and original UI/RNG.
    public sealed class JohnCrewSnapshot
    {
        readonly ushort[] crew, capacity;
        readonly byte[] state;
        readonly bool[] valid;
        public uint Money { get; private set; }
        public byte Cb0 { get; private set; }
        public JohnCrewSnapshot(ushort[] crew, ushort[] capacity, byte[] state, uint money, byte cb0, bool[] valid)
        {
            if(crew==null||capacity==null||state==null||crew.Length!=10||capacity.Length!=10||state.Length!=10)
                throw new ArgumentException("Ten mapped ship slots required");
            if(valid==null||valid.Length!=10)throw new ArgumentException("Ten explicit ship eligibility values required");
            this.valid=(bool[])valid.Clone();
            if(money>600000000u)throw new NotSupportedException("Unclosed money domain");
            this.crew=(ushort[])crew.Clone();this.capacity=(ushort[])capacity.Clone();this.state=(byte[])state.Clone();
            Money=money;Cb0=cb0;
        }
        public bool[] Valid(){return (bool[])valid.Clone();}
        public ushort[] Crew(){return (ushort[])crew.Clone();}
        public ushort[] Capacity(){return (ushort[])capacity.Clone();}
        public byte[] State(){return (byte[])state.Clone();}
    }

    public enum JohnCrewStage { ShipSelection, Quantity, CancelConfirmation, ReductionConfirmation, HireDisplayWait, Finished }

    // 257D6 interaction core only. Complete* methods consume results from the
    // original UI ports; no messages, ship eligibility, key polls or RNG are faked.
    public sealed class JohnCrewFlow
    {
        readonly bool hiring;
        readonly ushort portScale;
        readonly ushort[] entryCrew;
        readonly byte[] entryState;
        ushort selectedOld, pendingCrew;
        public JohnCrewSnapshot Snapshot { get; private set; }
        public JohnCrewStage Stage { get; private set; }
        public ushort Initial { get; private set; }
        public ushort Remaining { get; private set; }
        public bool Entered { get; private set; }
        public int SelectedShip { get; private set; }
        public int RangeRestarts { get; private set; }
        int maximum;
        public int QuantityStart { get { Require(JohnCrewStage.Quantity);return 0; } }
        public int QuantityMaximum { get { Require(JohnCrewStage.Quantity);return maximum; } }
        public int MessageId
        {
            get
            {
                if(Stage==JohnCrewStage.CancelConfirmation)return 0x23;
                if(Stage==JohnCrewStage.ReductionConfirmation)return 0x35a;
                throw new InvalidOperationException("Not waiting for a YesNo message");
            }
        }
        public int MessageArgument
        {get { Require(JohnCrewStage.ReductionConfirmation);return selectedOld-pendingCrew; } }

        // Hire begins AFTER admission/payment. Quantity zero never enters 257D6.
        public static JohnCrewFlow BeginHire(JohnCrewSnapshot owner, ushort hireCount, ushort portScale)
        {return new JohnCrewFlow(owner,true,hireCount,portScale);}
        public static JohnCrewFlow BeginDistribution(JohnCrewSnapshot owner)
        {return new JohnCrewFlow(owner,false,0,0);}
        JohnCrewFlow(JohnCrewSnapshot owner, bool hiring, ushort count, ushort scale)
        {
            if(owner==null)throw new ArgumentNullException("owner");
            Snapshot=owner;this.hiring=hiring;portScale=scale;
            entryCrew=owner.Crew();entryState=owner.State();Initial=Remaining=count;SelectedShip=-1;
            Entered=!hiring||count!=0;Stage=Entered?JohnCrewStage.ShipSelection:JohnCrewStage.Finished;
        }
        void Require(JohnCrewStage stage)
        {if(Stage!=stage)throw new InvalidOperationException("Unexpected crew interaction stage: "+Stage);}

        // Caller passes a mapped ship slot, not a filtered TABLE row. -1 cancels.
        public void CompleteShipSelection(int ship)
        {
            Require(JohnCrewStage.ShipSelection);
            if(ship==-1)
            {
                if(hiring&&Remaining>0)Stage=JohnCrewStage.CancelConfirmation;
                else Finish();
                return;
            }
            if(ship<0||ship>=10)throw new ArgumentOutOfRangeException("ship");
            if(!Snapshot.Valid()[ship])throw new InvalidOperationException("Ship is not eligible");
            ushort old=Snapshot.Crew()[ship];
            ushort pool=hiring?unchecked((ushort)(Remaining+old)):old;
            maximum=unchecked((short)Math.Min(pool,Snapshot.Capacity()[ship])); // unsigned min, THEN sign extend
            SelectedShip=ship;selectedOld=old;Remaining=pool;Stage=JohnCrewStage.Quantity;
        }
        // Direct 592A result port: start0, reject/restart outside [0, signed max].
        // A negative maximum has no accepted nonnegative quantity, not max=32767.
        public bool CompleteQuantity(int value)
        {
            Require(JohnCrewStage.Quantity);
            if(value<0||value>maximum){RangeRestarts++;return false;}
            ushort next=(ushort)value;
            if(!hiring&&next!=selectedOld)
            {pendingCrew=next;Stage=JohnCrewStage.ReductionConfirmation;return true;}
            WriteCrew(next);return true;
        }
        public void CompleteYesNo(bool yes)
        {
            if(Stage==JohnCrewStage.CancelConfirmation)
            {
                if(yes)Finish();else Rechoose();
                return;
            }
            Require(JohnCrewStage.ReductionConfirmation);
            if(yes)WriteCrew(pendingCrew);else Rechoose();
        }
        void WriteCrew(ushort next)
        {
            ushort[] crews=Snapshot.Crew();crews[SelectedShip]=next;
            var candidate=new JohnCrewSnapshot(crews,Snapshot.Capacity(),Snapshot.State(),Snapshot.Money,Snapshot.Cb0,Snapshot.Valid());
            // One immutable publication. State weighting is deferred until exit.
            Snapshot=candidate;Remaining=unchecked((ushort)(Remaining-next));
            if(hiring)Stage=JohnCrewStage.HireDisplayWait;else Rechoose();
        }
        public void CompleteHireDisplayWait()
        {
            Require(JohnCrewStage.HireDisplayWait);
            if(Remaining==0)Finish();else Rechoose();
        }
        void Rechoose(){SelectedShip=-1;Stage=JohnCrewStage.ShipSelection;}
        void Finish()
        {
            ushort[] crews=Snapshot.Crew();byte[] states=Snapshot.State();
            for(int i=0;i<10;i++)
            {
                if(!Snapshot.Valid()[i])continue;
                if(hiring)states[i]=JohnCrewArithmetic.StateAfterHiring(entryState[i],entryCrew[i],crews[i]);
                else if(crews[i]==0)states[i]=0;
            }
            uint money=hiring?JohnCrewArithmetic.Refund(Snapshot.Money,Initial,Remaining,portScale):Snapshot.Money;
            byte cb0=hiring?(byte)(Snapshot.Cb0|1):Snapshot.Cb0;
            var candidate=new JohnCrewSnapshot(crews,Snapshot.Capacity(),states,money,cb0,Snapshot.Valid());
            // Refund/state exceptions leave the current owner and pending stage intact.
            Snapshot=candidate;SelectedShip=-1;Stage=JohnCrewStage.Finished;
        }
    }
}
