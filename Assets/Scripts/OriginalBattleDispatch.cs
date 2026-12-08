using System;
namespace Sea2.Prototype
{
    public sealed class OriginalBattleBlockResult
    {
        public int DispatchCalls { get; private set; }
        public byte Tick { get; private set; }
        public bool Interrupted { get; private set; }
        public bool ReachedTimeLimit { get; private set; }
        internal OriginalBattleBlockResult(int calls,byte tick,bool interrupted)
        {DispatchCalls=calls;Tick=tick;Interrupted=interrupted;ReachedTimeLimit=tick>=63;}
    }
    // MAIN FE58..FE8B bounded block. Caller supplies FDB8's actual eligibility,
    // linked-node walk and actions; a dispatch is NOT necessarily a ship action.
    // RunUntilTimeLimit owns the FE90 loop; actual nodes/actions/9BFB and result
    // cleanup remain caller-owned. No damage, RNG or victory inference.
    public static class OriginalBattleDispatch
    {
        // FE3A jumps to FE8B first; FE90 returns to FE3C every tick, not
        // straight to FE58. Reset linked-list cursors on EACH completed block.
        public static OriginalBattleBlockResult RunUntilTimeLimit(byte tick,Action resetEntryPointers,Func<int,bool> dispatchEntry)
        {
            if(tick>=63)return new OriginalBattleBlockResult(0,tick,false);
            if(resetEntryPointers==null)throw new ArgumentNullException("resetEntryPointers");
            if(dispatchEntry==null)throw new ArgumentNullException("dispatchEntry");
            int calls=0;
            while(tick<63)
            {
                resetEntryPointers();
                var result=RunBlock(tick,dispatchEntry);calls+=result.DispatchCalls;tick=result.Tick;
                if(result.Interrupted)return new OriginalBattleBlockResult(calls,tick,true);
            }
            return new OriginalBattleBlockResult(calls,tick,false);
        }
        public static byte[] ResetEntryPointers(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS65536 required");
            var copy=(byte[])ds.Clone();
            for(int entry=0;entry<4;entry++)
            {int at=0x97e0+8*entry;copy[at+2]=ds[at];copy[at+3]=ds[at+1];}
            return copy;
        }
        public static OriginalBattleBlockResult RunBlock(byte tick,Func<int,bool> dispatchEntry)
        {
            if(tick>=63)return new OriginalBattleBlockResult(0,tick,false);
            if(dispatchEntry==null)throw new ArgumentNullException("dispatchEntry");
            int calls=0;
            for(int round=0;round<10;round++)for(int entry=0;entry<4;entry++)
            {
                calls++;
                if(!dispatchEntry(entry))return new OriginalBattleBlockResult(calls,tick,true);
            }
            return new OriginalBattleBlockResult(calls,(byte)(tick+1),false);
        }
    }
}
