using System;
namespace Sea2.Prototype
{
    public enum JohnFacility1FifthStage
    {
        Refused, Message92Pending, Wait490B92Pending, Message93Pending,
        Wait490B93Pending, SubmenuPending, SelectionPending,
        Display7EACPending, CallbackPending, Restore796DPending, Finished
    }

    // 27337 control ports ONLY: caller supplies the real menu mapping and completes
    // original display/wait/callback owners. No DS layout, UI or business is guessed.
    public sealed class JohnFacility1FifthFlow
    {
        readonly byte[] maps, originalCodes;
        bool insufficientExit;
        public JohnFacility1FifthStage Stage { get; private set; }
        public uint Money { get; private set; }
        public int ChargeCount { get; private set; }
        public int OriginalCode { get; private set; }
        public byte[] Maps() { return (byte[])maps.Clone(); }

        public JohnFacility1FifthFlow(ushort aeee, byte character31, uint money, byte[] maps, byte[] originalCodes)
        {
            if(maps==null||maps.Length<4)throw new ArgumentException("At least four explicit menu map flags required");
            if(originalCodes==null||originalCodes.Length!=4)throw new ArgumentException("Four explicit display-row to original-code mappings required");
            for(int i=0;i<4;i++)if(originalCodes[i]==0xff)throw new ArgumentException("FF is the input cancel sentinel, not an original code");
            this.maps=(byte[])maps.Clone();this.originalCodes=(byte[])originalCodes.Clone();
            Money=money;OriginalCode=-1;
            if(aeee==0){Stage=JohnFacility1FifthStage.Refused;return;}
            for(int i=0;i<4;i++)this.maps[i]=0;
            // bit10 is the hexadecimal mask 0x10, not bit index 10.
            if((character31&0x10)!=0){this.maps[2]=1;this.maps[3]=1;}
            Stage=JohnFacility1FifthStage.Message92Pending;
        }
        void Require(JohnFacility1FifthStage expected)
        {if(Stage!=expected)throw new InvalidOperationException("Unexpected 27337 phase: "+Stage);}

        public void CompleteMessage92()
        {Require(JohnFacility1FifthStage.Message92Pending);Stage=JohnFacility1FifthStage.Wait490B92Pending;}
        public void CompleteWait490B92()
        {
            Require(JohnFacility1FifthStage.Wait490B92Pending);
            short high=unchecked((short)(Money>>16));ushort low=(ushort)(Money&0xffffu);
            if(high<0||(high==0&&low<10))
            {insufficientExit=true;Stage=JohnFacility1FifthStage.Message93Pending;return;}
            // Literal SUB low,10 / SBB high,0. No second charge on callback reinput.
            ushort nextLow=unchecked((ushort)(low-10));
            ushort nextHigh=unchecked((ushort)((ushort)(Money>>16)-(low<10?1:0)));
            Money=((uint)nextHigh<<16)|nextLow;ChargeCount=1;
            Stage=JohnFacility1FifthStage.SubmenuPending;
        }
        public void CompleteMessage93()
        {Require(JohnFacility1FifthStage.Message93Pending);Stage=JohnFacility1FifthStage.Wait490B93Pending;}
        public void CompleteWait490B93()
        {Require(JohnFacility1FifthStage.Wait490B93Pending);Stage=JohnFacility1FifthStage.Restore796DPending;}
        public void CompleteSubmenu()
        {Require(JohnFacility1FifthStage.SubmenuPending);Stage=JohnFacility1FifthStage.SelectionPending;}
        // Input is a displayed row; NEVER dispatch by the row number itself.
        public void CompleteSelection(byte row)
        {
            Require(JohnFacility1FifthStage.SelectionPending);
            if(row==0xff){Stage=JohnFacility1FifthStage.Finished;return;}
            if(row>=4)throw new ArgumentOutOfRangeException("row");
            if(maps[row]!=0)throw new InvalidOperationException("Disabled submenu row");
            OriginalCode=originalCodes[row];
            Stage=OriginalCode==1?JohnFacility1FifthStage.CallbackPending:JohnFacility1FifthStage.Display7EACPending;
        }
        public void CompleteDisplay7EAC()
        {Require(JohnFacility1FifthStage.Display7EACPending);Stage=JohnFacility1FifthStage.CallbackPending;}
        // This is an acknowledgement from the real downstream owner, NOT a
        // business implementation. Without that owner the flow stays pending.
        public void CompleteCallback()
        {
            Require(JohnFacility1FifthStage.CallbackPending);
            if(OriginalCode==1)Reinput();else Stage=JohnFacility1FifthStage.Restore796DPending;
        }
        public void CompleteRestore796D()
        {
            Require(JohnFacility1FifthStage.Restore796DPending);
            if(insufficientExit)Stage=JohnFacility1FifthStage.Finished;else Reinput();
        }
        void Reinput(){OriginalCode=-1;Stage=JohnFacility1FifthStage.SelectionPending;}
    }
}
