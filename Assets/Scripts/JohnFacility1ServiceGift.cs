using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    public enum JohnServiceGiftStage { EmptyWait, Selection, Display681C, Message139, DetailMessage, Wait490B, Finished }
    // Image26941 + helper5CCE; distinct from inventory-consuming26A64.
    public sealed class JohnFacility1ServiceGift
    {
        static readonly int[] Details={0x13a,0x13b,0x13c,0x13d,0x13e,0x13f,0x140,0x13b};
        readonly ushort recipient;
        readonly int type;
        readonly int[] candidates;
        byte[] state;
        int selected=-1,gain;
        public JohnServiceGiftStage Stage {get;private set;}
        public int[] Candidates {get{return (int[])candidates.Clone();}}
        public int SelectedRecord {get{return selected;}}
        public int MessageId {get {
            if(Stage==JohnServiceGiftStage.EmptyWait)return 0x138;
            if(Stage==JohnServiceGiftStage.Message139)return 0x139;
            if(Stage==JohnServiceGiftStage.DetailMessage)return Details[state[0x7f8c+7*selected+6]&7];
            throw new InvalidOperationException("No pending source message");
        }}
        public byte[] State(){return (byte[])state.Clone();}
        static void Check(byte[] ds){if(ds==null||ds.Length!=65536)throw new ArgumentException("Career DS64K");}
        public JohnFacility1ServiceGift(byte[] ds,ushort recordPointer)
        {
            Check(ds);if(recordPointer==0 || recordPointer>65536-19)throw new ArgumentOutOfRangeException("recordPointer");
            state=(byte[])ds.Clone();recipient=recordPointer;type=(state[recipient+0x12]&0x30)>>4;
            var list=new List<int>();
            for(int i=0;i<90;i++)if((state[0x7f8c+7*i+6]&0xa0)==0x20)
            {
                int row=list.Count;list.Add(i);state[0x538+2*row]=(byte)i;state[0x539+2*row]=0;
            }
            candidates=list.ToArray();Stage=list.Count==0?JohnServiceGiftStage.EmptyWait:JohnServiceGiftStage.Selection;
        }
        void Require(JohnServiceGiftStage stage){if(Stage!=stage)throw new InvalidOperationException("Unexpected service gift stage "+Stage);}
        void Adopt(byte[] ds){Check(ds);state=(byte[])ds.Clone();}
        public void Select(int row)
        {
            Require(JohnServiceGiftStage.Selection);
            if(row==0xffff){Stage=JohnServiceGiftStage.Finished;return;}
            if(row<0||row>=candidates.Length)throw new ArgumentOutOfRangeException("row");
            // TABLE maps row through the current DS538, not a new sort/filter.
            selected=state[0x538+2*row];if(selected>=90)throw new NotSupportedException("External TABLE mapping outside source records");
            Stage=JohnServiceGiftStage.Display681C;
        }
        public void CompleteDisplay(byte[] returnedState)
        {
            Require(JohnServiceGiftStage.Display681C);Adopt(returnedState);
            gain=state[0x7f8c+7*selected+5]/10+1;
            Stage=JohnServiceGiftStage.Message139;
        }
        public void CompleteMessage(byte[] returnedState)
        {
            if(Stage==JohnServiceGiftStage.Message139)
            {
                Adopt(returnedState);
                if(type>=2){gain*=2;Stage=JohnServiceGiftStage.DetailMessage;}
                else Stage=JohnServiceGiftStage.Wait490B;
                return;
            }
            Require(JohnServiceGiftStage.DetailMessage);Adopt(returnedState);
            state[0xcb0]&=0xbf;Stage=JohnServiceGiftStage.Wait490B;
        }
        public void CompleteWait(byte[] returnedState)
        {
            if(Stage==JohnServiceGiftStage.EmptyWait){Adopt(returnedState);Stage=JohnServiceGiftStage.Finished;return;}
            Require(JohnServiceGiftStage.Wait490B);Adopt(returnedState);
            if((state[0xcb0]&0x40)==0)
            {state[recipient+15]=(byte)Math.Min(100,state[recipient+15]+gain);state[0xcb0]|=0x40;}
            Stage=JohnServiceGiftStage.Finished;
        }
    }
}
