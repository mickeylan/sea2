using System;
namespace Sea2.Prototype
{
    // 1FD9:5D09/5E14/5D87. Chooses a source page; no DS writes or UI/RNG replay.
    public sealed class JohnDrinkRumorRoute
    {
        public enum Kind { NoPage,Port,Category }
        public Kind Page {get;private set;}
        public int Port {get;private set;}
        public int Category {get;private set;}
        public int Candidate {get;private set;}
        readonly byte[] state;readonly Func<int,int> random;
        int Draw(int bound){int n=random(bound);if(n<0||n>=bound)throw new InvalidOperationException("Invalid drink random result");return n;}
        int Word(int at){return state[at]|state[at+1]<<8;}
        public JohnDrinkRumorRoute(byte[] ds,Func<int,int> sharedRandom,bool fallback)
        {
            if(ds==null||ds.Length!=65536||sharedRandom==null)throw new ArgumentException("Drink rumor owners");
            state=(byte[])ds.Clone();random=sharedRandom;Port=Category=Candidate=-1;
            if(fallback)SearchFleet();else SearchPort();
        }
        void SearchPort()
        {
            int current=state[0xcae];
            for(int attempt=0;attempt<10;attempt++)
            {
                int offset=Draw(5),direction=Draw(2);
                if(direction==0&&offset>current)continue;
                if(direction!=0&&offset+current>99)continue;
                int port=unchecked((byte)(current+(direction==0?-offset:offset)));
                if((state[0x5f54+22*port+21]&16)!=0)continue;
                Port=port;Page=Kind.Port;return;
            }
            Page=Kind.NoPage;
        }
        void SearchFleet()
        {
            int category=255;
            for(int attempt=0;attempt<50;attempt++)
            {
                int ship=Draw(10),slot=Draw(5);
                category=state[0x52d4+30*ship+22+slot];
                if(category!=255)break;
            }
            if(category==255){SearchPort();return;}
            Category=category;Candidate=0;int best=0;
            for(int i=0;i<8;i++)
            {
                int score=unchecked((short)Word(0x78f4+128*i+2*category));
                if(score<=best)continue;
                if(Draw(8)==0)continue;
                best=score;Candidate=i;
            }
            Page=Kind.Category;
        }
    }
}
