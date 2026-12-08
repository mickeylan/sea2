using System;
namespace Sea2.Prototype
{
    public enum JohnPortReservationStage
    {
        FirstSelection, SecondSelection, Message215, Message218, Message219,
        Result26CB4, DrawingRandom, Finished
    }

    // 26ECE entry + 26BDC two-level reservation ONLY. Record offsets and
    // message/menu IDs are hexadecimal. The caller supplies the current relation
    // and char[31]; this class does not infer their DS addresses or implement
    // the unknown 26CB4 result owner, daily countdown, rendering, or sea logic.
    public sealed class JohnPortReservationFlow
    {
        readonly ushort recordPointer;
        readonly byte character31, relationship;
        byte[] state;
        public JohnPortReservationStage Stage { get; private set; }
        public byte[] State() { return (byte[])state.Clone(); }
        public int SelectionCount
        {
            get
            {
                if(Stage==JohnPortReservationStage.FirstSelection)return 7;
                Require(JohnPortReservationStage.SecondSelection);return 3;
            }
        }
        // Only the second menu ID is closed by the supplied contract.
        public int SecondMenuId
        {
            get { Require(JohnPortReservationStage.SecondSelection);return Read(0x10)==6?0x2d:0x2c; }
        }
        public int MessageId
        {
            get
            {
                if(Stage==JohnPortReservationStage.Message215)return 0x215;
                if(Stage==JohnPortReservationStage.Message218)return 0x218;
                if(Stage==JohnPortReservationStage.Message219)return 0x219;
                throw new InvalidOperationException("No reservation message pending");
            }
        }
        public JohnPortReservationFlow(byte[] ds,ushort recordPointer,byte character31,byte relationship)
        {
            Check(ds);state=(byte[])ds.Clone();this.recordPointer=recordPointer;
            this.character31=character31;this.relationship=relationship;
            if(Read(0x10)!=0xff)
            {
                Stage=Read(0x11)!=0?JohnPortReservationStage.Message219:JohnPortReservationStage.Result26CB4;
                return;
            }
            Stage=(character31&0x10)!=0||relationship>=80/((Read(0x12)&1)+1)
                ?JohnPortReservationStage.FirstSelection:JohnPortReservationStage.Message215;
        }
        public void SelectFirst(int selection)
        {
            Require(JohnPortReservationStage.FirstSelection);
            if(selection==0xff){Stage=JohnPortReservationStage.Finished;return;}
            if(selection<0||selection>=7)throw new ArgumentOutOfRangeException("selection");
            Write(0x10,(byte)selection); // Visible before entering the second menu.
            Stage=JohnPortReservationStage.SecondSelection;
        }
        // Pass the existing shared JohnRandomTimeline.Next, never a local RNG.
        public void SelectSecond(int selection,Func<int,int> next)
        {
            Require(JohnPortReservationStage.SecondSelection);
            if(selection==0xff)
            {
                Write(0x10,0xff); // Deliberately DO NOT clear record[11].
                Stage=JohnPortReservationStage.Finished;return;
            }
            if(selection<0||selection>=3)throw new ArgumentOutOfRangeException("selection");
            if(next==null)throw new ArgumentNullException("next");
            Write(0x10,(byte)(Read(0x10)|(selection<<4)));
            // A provider fault must not allow another key to replay the draw.
            Stage=JohnPortReservationStage.DrawingRandom;
            int r=next(3);
            Write(0x11,CalculateWait(relationship,character31,r));
            Stage=JohnPortReservationStage.Message218; // Even when wait is zero.
        }
        public static byte CalculateWait(byte relationship,byte character31,int random3)
        {
            if(random3<0||random3>=3)throw new InvalidOperationException("Invalid rand3 result");
            // C# signed division truncates toward zero; mask16 stays 16, NOT 1.
            int wait=random3+(110-(int)relationship)/(((character31&16)+1)*5);
            return unchecked((byte)wait); // LOW8, no minimum-one clamp.
        }
        // Explicit acknowledgement from the unknown result owner. Adopt all of
        // its actual effects first; only then perform the two source clears.
        public void Complete26CB4(byte[] returnedState)
        {
            Require(JohnPortReservationStage.Result26CB4);Adopt(returnedState);
            Write(0x10,0xff);Write(0x11,0xff);Stage=JohnPortReservationStage.Finished;
        }
        public void CompleteMessageWait(byte[] returnedState)
        {
            if(Stage!=JohnPortReservationStage.Message215&&Stage!=JohnPortReservationStage.Message218&&Stage!=JohnPortReservationStage.Message219)
                throw new InvalidOperationException("No reservation message wait pending");
            Adopt(returnedState);Stage=JohnPortReservationStage.Finished;
            // No immediate query, including after a newly written zero wait.
        }
        int Address(int offset) { return unchecked((ushort)(recordPointer+offset)); }
        byte Read(int offset) { return state[Address(offset)]; }
        void Write(int offset,byte value) { state[Address(offset)]=value; }
        static void Check(byte[] ds) { if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K"); }
        void Adopt(byte[] ds) { Check(ds);state=(byte[])ds.Clone(); }
        void Require(JohnPortReservationStage stage)
        { if(Stage!=stage)throw new InvalidOperationException("Unexpected reservation stage "+Stage); }
    }
}
