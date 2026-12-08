using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // 2487A/24AB8 source-index catalog and two-column keyboard owner.
    // Rendering and real menu-poll RNG are caller-owned; this never publishes DS.
    public sealed class JohnGoodsGrid
    {
        readonly byte[] state;readonly int[] rows;
        public int Count { get { return rows.Length; } }
        public int Selection { get; private set; }
        public JohnGoodsGrid(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            state=(byte[])ds.Clone();var r=new List<int>();
            for(int i=0;i<10;i++)
            {
                try{JohnPostedPurchase.Good(state,i);r.Add(i);}
                catch(InvalidOperationException){} // Unavailable source row is omitted, not fabricated.
            }
            rows=r.ToArray();
        }
        public int SourceRow(int index){if(index<0||index>=Count)throw new ArgumentOutOfRangeException("index");return rows[index];}
        public int Good(int index){return JohnPostedPurchase.Good(state,SourceRow(index));}
        public int Price(int index){return JohnPostedPurchase.Price(state,SourceRow(index));}
        public int Left(int index){SourceRow(index);return 128+176*(index&1);}
        public int Top(int index){SourceRow(index);return 40+12*((index&0xfe)+14);}
        public bool Move(int sourceCharacter)
        {
            if(Count==0)return false;
            if(Count!=10)throw new NotSupportedException("Only current source21 ten-item keyboard grid is covered.");
            int n=Selection;
            if(sourceCharacter==0x1c||sourceCharacter==54||sourceCharacter==0x1d||sourceCharacter==52)
            {
                int other=n^1;if(other<Count)n=other;
            }
            else if(sourceCharacter==0x1f||sourceCharacter==50)
            {n+=2;if(n>=Count)n=Selection&1;if(n>=Count)n=0;}
            else if(sourceCharacter==0x1e||sourceCharacter==56)
            {n-=2;if(n<0){n=Count-1;if((n&1)!=(Selection&1))n--;if(n<0)n=0;}}
            else return false;
            Selection=n;return true;
        }
    }
}
