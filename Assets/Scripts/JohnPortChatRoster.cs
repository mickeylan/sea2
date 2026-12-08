using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // Original0FEA2FBA ->30A2. No RNG and no forced candidate identities.
    public sealed class JohnPortChatRoster
    {
        readonly byte[] state;readonly int[] actors;
        public byte[] State {get{return (byte[])state.Clone();}}
        public int[] Actors {get{return (int[])actors.Clone();}}
        public int Count {get;private set;}
        public bool Sentinel {get;private set;}
        static int W(byte[] s,int at){return s[at&65535]|s[(at+1)&65535]<<8;}
        static void Put(byte[] s,int at,int v){s[at]=(byte)v;s[at+1]=(byte)(v>>8);}
        // 3048 selects actor2F bit10 SET; existing30A2 selects it CLEAR.
        // Both preserve2FBA enumeration order and its no-match sentinel/count.
        public JohnPortChatRoster(byte[] retained,bool selectFlagged=false)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Original DS64K");
            state=(byte[])retained.Clone();int port=state[0xcae],place=0x5f54+22*port,current=W(state,0xc2ce);
            var all=new List<int>();
            for(int actor=0;actor<120;actor++){
                int at=0x12b6+50*actor;if(actor==state[0x12b5]||(state[at+0x31]&0x20)==0)continue;
                int fleet=state[at+0x2c];bool admitted=state[at+0x2d]==port||fleet==state[(current+0x2c)&65535];
                if(!admitted&&fleet<70){int f=0x2e76+133*fleet;admitted=(state[f+0x29]&0x10)!=0&&W(state,f)==W(state,place)&&W(state,f+2)==W(state,place+2);}
                if(admitted){Put(state,0x538+2*all.Count,actor);all.Add(actor);}
            }
            var filtered=new List<int>();foreach(int actor in all)if(((state[0x12b6+50*actor+0x2f]&0x10)!=0)==selectFlagged){Put(state,0x538+2*filtered.Count,actor);filtered.Add(actor);}
            if(filtered.Count==0){Put(state,0x538,255);Count=all.Count;Sentinel=true;actors=new int[0];}
            else {Count=filtered.Count;actors=filtered.ToArray();}
        }
    }
}
