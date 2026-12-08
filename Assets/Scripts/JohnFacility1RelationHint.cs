using System;
namespace Sea2.Prototype
{
    // 27224/27299 result ports, not an additional fee owner or guessed menu text.
    public sealed class JohnFacility1RelationHint
    {
        readonly int record;
        byte[] state;
        public int MessageId {get;private set;}
        public int MessageArgument {get;private set;}
        public bool Waiting {get;private set;}
        public byte[] State(){return (byte[])state.Clone();}
        JohnFacility1RelationHint(byte[] ds,ushort aeee)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            if(aeee==0||aeee>65536-19)throw new ArgumentOutOfRangeException("aeee");
            state=(byte[])ds.Clone();record=aeee;Waiting=true;
        }
        public static JohnFacility1RelationHint Begin27224(byte[] ds,ushort aeee,Func<int,int> random)
        {
            var result=new JohnFacility1RelationHint(ds,aeee);
            if(random==null)throw new ArgumentNullException("random");
            int r=random(50);if(r<0||r>=50)throw new InvalidOperationException("Source rand50 result");
            int type=(ds[aeee+18]&48)>>4;
            if(r<ds[aeee+15])
            {
                result.MessageId=0x195+type;
                result.state[aeee+15]=(byte)Math.Min(100,ds[aeee+15]+(type&254)+2);
            }
            else result.MessageId=0x193;
            return result; // source relation write occurs before common490B
        }
        public static JohnFacility1RelationHint Begin27299(byte[] ds,ushort aeee)
        {
            var result=new JohnFacility1RelationHint(ds,aeee);
            result.MessageId=ds[aeee+15]>80?0x194:0x193;
            result.MessageArgument=ds[aeee+13];return result;
        }
        public void CompleteWait(byte[] returnedState)
        {
            if(!Waiting)throw new InvalidOperationException("Already completed");
            if(returnedState==null||returnedState.Length!=65536)throw new ArgumentException("DS64K");
            state=(byte[])returnedState.Clone();Waiting=false;
        }
    }
}
