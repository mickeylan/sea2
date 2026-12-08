namespace Sea2.Prototype
{
    // 10679's exact source entry groups, not named victory/defeat outcomes.
    public enum OriginalBattleResultEntry { Common106D4, Entry10811, Entry10847, Entry1091B, ScriptGate8, CommonTail }
    public static class OriginalBattleResultRoute
    {
        public static OriginalBattleResultEntry Entry(byte code)
        {
            if(code==8)return OriginalBattleResultEntry.ScriptGate8;
            if(code>9)return OriginalBattleResultEntry.CommonTail;
            if(code==1)return OriginalBattleResultEntry.Entry10811;
            if(code==3||code==9)return OriginalBattleResultEntry.Entry10847;
            if(code==5||code==7)return OriginalBattleResultEntry.Entry1091B;
            return OriginalBattleResultEntry.Common106D4;
        }
        // Wrapper11004 gates the entire cleanup/rebuild sequence on3EA. This
        // predicate is necessary, not proof the two preceding helpers succeed.
        public static bool MayEnterSeaRebuild(ushort globalExit3ea)
        {return globalExit3ea==0;}
    }
}
