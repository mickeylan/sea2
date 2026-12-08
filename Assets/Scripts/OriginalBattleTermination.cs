using System;
namespace Sea2.Prototype
{
    // A35E/D52C head-only predicate. Result codes retain their source identity;
    // callers must NOT collapse them to win/loss or award unverified loot.
    public static class OriginalBattleTermination
    {
        public static bool Active(ushort objectWord0,byte objectByte2,byte nodeFlags)
        {return objectWord0!=0&&objectByte2!=0&&(nodeFlags&0x40)==0;}
        // Return current9BFB unchanged if already set. Lazy callbacks preserve
        // source first-head priority and do not touch second head unnecessarily.
        public static byte Evaluate(byte currentCode,Func<bool> firstActive,Func<bool> firstIsPlayer,Func<byte> firstFlags,Func<bool> secondActive,Func<bool> secondIsPlayer,Func<byte> secondFlags)
        {
            if(currentCode!=0)return currentCode;
            if(firstActive==null)throw new ArgumentNullException("firstActive");
            if(!firstActive())return Code(firstIsPlayer,firstFlags);
            if(secondActive==null)throw new ArgumentNullException("secondActive");
            if(!secondActive())return Code(secondIsPlayer,secondFlags);
            return 0;
        }
        static byte Code(Func<bool> player,Func<byte> flags)
        {
            if(player==null||flags==null)throw new ArgumentNullException("Head metadata");
            int code=player()?5:4;if((flags()&0x40)!=0)code-=2;return (byte)code;
        }
        // No null-head fallback: original D52C dereferences node+2 directly.
        // Refuse corrupt/unproven pointers rather than invent an inactive head.
        public static byte EvaluateDs(byte[] ds,ushort playerFleet)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS65536 required");
            return Evaluate(ds[0x9bfb],
                delegate{return HeadActive(ds,0x97e0);},delegate{return Word(ds,0x97e4)==playerFleet;},delegate{return HeadFlags(ds,0x97e0);},
                delegate{return HeadActive(ds,0x97e8);},delegate{return Word(ds,0x97ec)==playerFleet;},delegate{return HeadFlags(ds,0x97e8);});
        }
        static int Word(byte[] ds,int at){return ds[at]|ds[(at+1)&65535]<<8;}
        static int Head(byte[] ds,int entry)
        {int p=Word(ds,entry);if(p==0)throw new NotSupportedException("Unproven null battle head");return p;}
        static byte HeadFlags(byte[] ds,int entry){return ds[(Head(ds,entry)+12)&65535];}
        static bool HeadActive(byte[] ds,int entry)
        {
            int head=Head(ds,entry),obj=Word(ds,(head+2)&65535);
            if(obj==0)throw new NotSupportedException("Unproven null battle object");
            return Active((ushort)Word(ds,obj),ds[(obj+2)&65535],ds[(head+12)&65535]);
        }
    }
}
