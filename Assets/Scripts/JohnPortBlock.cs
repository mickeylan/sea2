using System;using System.IO;using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Bounded source2B/3B slot3 branch; bit4 is not tested by this script.
    // Bit7 selects8A instead of89 and remains outside this resource slice.
    public sealed class JohnPortBlock
    {
        private readonly byte[] state;private readonly byte[][] raw=new byte[2][];private int page;
        public int Message {get{return Finished?-1:0x88+page;}}
        public int Slot {get{return page==0?0:2;}}
        public int Duration {get;private set;}
        public bool Finished {get;private set;}
        public JohnPortBlock(byte[] bank,byte[] publicBank,byte[] retained,byte time,int draw)
        {
            if(retained==null||retained.Length!=65536||(retained[0xcd6]!=0x2b&&retained[0xcd6]!=0x3b))throw new NotSupportedException("Only source2B/3B port story branch.");
            if(draw<0||draw>2)throw new ArgumentOutOfRangeException("draw");
            using(var h=SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="eed22cb969760787923b56963edc85a87759695bab069ad6f7f5593ac02d71e2")throw new InvalidDataException("Port block identity");
            var matcher=new JohnFirstTradeEvent(publicBank,retained);matcher.ExecutePublic();state=matcher.State();
            state[0xd5c]=state[0xd5d]=0;state[0xcae]=0;state[0x535]=time;Duration=draw+2;
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                r.ReadBytes(8+15232);for(int i=0;i<2;i++){if(r.ReadUInt16()!=0x88+i)throw new InvalidDataException("Port message");raw[i]=r.ReadBytes(r.ReadUInt16());}
            }
        }
        public byte[] Raw(){if(Finished)throw new InvalidOperationException();return(byte[])raw[page].Clone();}
        public byte[] State(){return(byte[])state.Clone();}
        public void CompleteWait()
        {
            if(Finished)throw new InvalidOperationException("No third C7.");
            page++;if(page<2)return;
            state[0x535]=unchecked((byte)(state[0x535]+Duration));Finished=true;
        }
    }
}
