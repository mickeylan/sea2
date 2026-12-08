using System;
namespace Sea2.Prototype
{
    // Bounded source20 ordinary slot0 admission/cancel. Transactions are separate.
    public sealed class JohnTradeEntry
    {
        private readonly byte[] state;
        private readonly byte enteredTime;
        public int Duration { get; private set; }
        public int EligibleShips { get; private set; }
        public bool Finished { get; private set; }
        public JohnTradeEntry(byte[] eventBank,byte[] retained,byte time,int entryDraw)
        {
            if(retained==null || retained.Length!=65536)throw new ArgumentException("Career DS64K required.");
            if(time<12 || time>=60)throw new InvalidOperationException("Exchange closed.");
            if(entryDraw<0 || entryDraw>2)throw new ArgumentOutOfRangeException("entryDraw");
            var matcher=new JohnFirstTradeEvent(eventBank,retained);matcher.ExecutePublic();matcher.BeginJohn();
            if(!matcher.Finished || !matcher.HandlerAllowed)throw new NotSupportedException("John story blocks ordinary exchange.");
            state=matcher.State();enteredTime=time;Duration=entryDraw+2;
            // This adapter owns actual port0. rec15 CAE=FF is an uninitialized
            // scratch byte, not permission to treat port255 as the current city.
            state[0xcae]=0;
            int record=0x5f54,nation=state[record+0x15]&7;
            if(state[0x125a+6+nation]<50)throw new NotSupportedException("Discrimination branch not recovered.");
            if((state[0x125a]|state[0x125b]<<8)>=1000)throw new NotSupportedException("MESSAGE0001 name formatter not recovered.");
            if(state[0xde6]!=0 || state[0xd5c]!=0 || state[0xd5d]!=0)throw new NotSupportedException("Other welcome suppression state.");
            int fleet=0x2e76+133*state[0x12e2];
            for(int i=0;i<10;i++)if((state[fleet+0x2b+9*i+8]&0x30)==0x10)
            {int at=0x538+2*EligibleShips;state[at]=(byte)i;state[at+1]=0;EligibleShips++;}
            if(EligibleShips==0)throw new NotSupportedException("Original disabled menu overlay not recovered.");
        }
        public byte[] State(){return (byte[])state.Clone();}
        public byte ReturnedTime { get { return state[0x535]; } }
        public bool Cancel(int ascii)
        {
            if(Finished || (ascii!=27 && ascii!=48))return false;
            state[0x535]=unchecked((byte)(enteredTime+Duration));Finished=true;return true;
        }
    }
}
