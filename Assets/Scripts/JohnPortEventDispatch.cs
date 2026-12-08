using System;
namespace Sea2.Prototype
{
    // Mapped inputs only: the caller owns field/record addresses and downstream
    // side effects. D5E is only tested for zero; no storage width is inferred.
    public interface IJohnPortEventState
    {
        int D5E { get; }
        byte D62 { get; set; }
        byte Char23 { get; }
        ushort S { get; }
        ushort ExtWord0 { get; }
        byte RecordByte3(int index); // Exactly seven records, in source order.
    }

    public interface IJohnPortEventCalls
    {
        int Call25C01();
        void Call25D56();
        void ShowRecordHint(int index);
        void Call25A99();
        void Call25BA4();
    }

    public enum JohnPortEventRoute { Returned25C01, Returned25D56, RecordHint, Delegated25A99, Delegated25BA4 }

    // Facility1/index2 continuation 25D99 ONLY, not a menu/UI or payment owner.
    // Unclosed calls/hints are explicit ports, never fabricated event writes.
    public static class JohnPortEventDispatch
    {
        // Pass the existing shared JohnRandomTimeline.Next (or explicit-entry
        // JohnSourceRandom.Next for a bounded fixture). No seed/reset/local RNG.
        public static JohnPortEventRoute Run(IJohnPortEventState state, Func<int,int> next, IJohnPortEventCalls calls)
        {
            if(state==null)throw new ArgumentNullException("state");
            if(next==null)throw new ArgumentNullException("next");
            if(calls==null)throw new ArgumentNullException("calls");
            if(state.D5E!=0)
            {
                if(calls.Call25C01()!=0)return JohnPortEventRoute.Returned25C01;
                // A zero return goes directly to ordinary handling, NOT D62.
            }
            else if((state.D62&0x03)!=0&&(state.D62&0x04)==0)
            {
                calls.Call25D56();
                state.D62=(byte)(state.D62|0x02); // Re-read AFTER the call.
                return JohnPortEventRoute.Returned25D56;
            }

            if(Draw(next,200)<state.Char23)
            {
                for(int i=0;i<7;i++)
                {
                    // Even types3/7 consume rand3 before the type shortcut.
                    int r=Draw(next,3);
                    if(r==0||IsHintType(state.RecordByte3(i)))
                    {
                        calls.ShowRecordHint(i);
                        return JohnPortEventRoute.RecordHint;
                    }
                }
            }
            ushort bound=unchecked((ushort)(1300-12*state.S));
            // Do not skip zero: the existing bounded LCG handles no-advance.
            if(Draw(next,bound)>state.ExtWord0)
            {
                calls.Call25A99();
                return JohnPortEventRoute.Delegated25A99;
            }
            calls.Call25BA4();
            return JohnPortEventRoute.Delegated25BA4;
        }
        static bool IsHintType(byte value){return value==3||value==7;}
        static int Draw(Func<int,int> next,int bound)
        {
            int value=next(bound);
            if(value<0||(bound==0?value!=0:value>=bound))
                throw new InvalidOperationException("Bounded random result out of range");
            return value;
        }
    }
}
