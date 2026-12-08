using System;
namespace Sea2.Prototype
{
    public enum JohnInformationStage { Entry18E, Selection, Callback, Finished }
    // 272C5 retains all three rows; source mask assignment is not list compression.
    public sealed class JohnFacility1InformationMenu
    {
        byte[] state;
        JohnFacility1RelationHint hint;
        static readonly int[] Addresses={0x26f2f,0x27224,0x27299};
        public JohnInformationStage Stage {get;private set;}
        public int Selection {get;private set;}
        public int DisabledMask {get;private set;}
        readonly ushort record;
        public byte[] State(){return (byte[])state.Clone();}
        public int CallbackAddress {get{Require(JohnInformationStage.Callback);return Addresses[Selection];}}
        public JohnFacility1InformationMenu(byte[] ds,ushort aeee)
        {Check(ds);if(aeee==0||aeee>65536-19)throw new ArgumentOutOfRangeException("aeee");state=(byte[])ds.Clone();record=aeee;Selection=-1;Stage=JohnInformationStage.Entry18E;}
        static void Check(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");}
        void Require(JohnInformationStage stage){if(Stage!=stage)throw new InvalidOperationException("Information menu phase "+Stage);}
        void RefreshMask()
        {
            var next=(byte[])state.Clone();
            if(next[0xd5e]==0||next[0xd5f]==0){next[0xa14c]=1;next[0xa14d]=0;}
            DisabledMask=next[0xa14c]|next[0xa14d]<<8;state=next;
        }
        public void CompleteEntry(byte[] returnedState)
        {Require(JohnInformationStage.Entry18E);Check(returnedState);state=(byte[])returnedState.Clone();RefreshMask();Stage=JohnInformationStage.Selection;}
        public void Select(int row)
        {
            Require(JohnInformationStage.Selection);
            if(row==255){Stage=JohnInformationStage.Finished;return;}
            if(row<0||row>2)throw new ArgumentOutOfRangeException("row");
            if((DisabledMask&(1<<row))!=0)throw new InvalidOperationException("Original row disabled");
            Selection=row;Stage=JohnInformationStage.Callback;
        }
        public JohnFacility1RelationHint BeginHint(Func<int,int> random)
        {
            Require(JohnInformationStage.Callback);
            if(Selection==0||hint!=null)throw new InvalidOperationException("Hint callback not available");
            hint=Selection==1?JohnFacility1RelationHint.Begin27224(state,record,random):JohnFacility1RelationHint.Begin27299(state,record);
            return hint;
        }
        public void FinishHint()
        {
            if(hint==null||hint.Waiting)throw new InvalidOperationException("Hint wait not completed");
            CompleteCallback(hint.State());hint=null;
        }
        public void CompleteCallback(byte[] returnedState)
        {
            Require(JohnInformationStage.Callback);Check(returnedState);state=(byte[])returnedState.Clone();
            RefreshMask();Selection=-1;Stage=JohnInformationStage.Selection;
            // No re-entry MSG18E, no return-value interpretation, no extra charge.
        }
    }
}
