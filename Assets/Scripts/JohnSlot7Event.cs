using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Initial port0 slot7 only. Caller owns source window stack/portraits/C7 input.
    public sealed class JohnSlot7Event
    {
        private readonly byte[] state=new byte[65536],code;
        private readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>();
        private int pc;
        public int Slot {get;private set;}
        public int Portrait {get;private set;}
        public int Message {get;private set;}
        public int WaitCount {get;private set;}
        public bool Finished {get;private set;}
        public bool ShipCreated {get;private set;}
        public bool CompanionJoined {get;private set;}
        public int ScriptReturn {get;private set;}
        public bool Flag0 {get{return (state[0xcd6]&1)!=0;}}
        public JohnSlot7Event(byte[] bank):this(bank,null){}
        public JohnSlot7Event(byte[] bank,byte[] initializedState)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="38728c8a5a7a3db8b5293a48d409ee683667a164e5c759391a5f6cee09c5ff45")throw new InvalidDataException("Slot7 identity.");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JSLOT7")throw new InvalidDataException("Slot7 header.");
                Array.Copy(r.ReadBytes(32117),0,state,0xca4,32117);code=r.ReadBytes(r.ReadUInt16());
                for(int i=0;i<33;i++){r.ReadByte();r.ReadByte();int id=r.ReadUInt16();messages.Add(id,r.ReadBytes(r.ReadUInt16()));}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Slot7 trailing data.");
            }
            if(initializedState!=null)
            {
                if(initializedState.Length!=65536)throw new ArgumentException("DS64K initialized state");
                Array.Copy(initializedState,state,65536);
                if((state[0xcd6]&1)!=0)throw new InvalidOperationException("Initial slot7 event already completed");
            }
            // event07 precondition is initialized John in port0, not untouched rec15.
            // rec15 char+2D is FF; the proven city state uses fleet/association00/00.
            state[0x12e2]=0;state[0x12e3]=0;
            Message=-1;ScriptReturn=1;
        }
        public byte[] Raw(int id){return (byte[])messages[id].Clone();}
        public byte[] State(){return (byte[])state.Clone();}
        public void Begin(){if(pc!=0 || Finished)throw new InvalidOperationException("Cannot replay slot7.");Next();}
        public void CompleteWait()
        {if(Finished || Message<0)throw new InvalidOperationException("No C7 wait.");WaitCount++;Message=-1;Next();}
        private int Read(){if(pc>=code.Length)throw new EndOfStreamException();return code[pc++];}
        private int Be(){return (Read()<<8)|Read();}
        private void Next()
        {
            for(int budget=0;budget<32;budget++)
            {
                int op=Read();
                switch(op)
                {
                    case 0xc0:Slot=Read();if(Slot!=1 && Slot!=2)throw new InvalidDataException("Slot7 window.");break;
                    case 0xcc:Portrait=Be();break;
                    case 0xc8:Message=Be();if(!messages.ContainsKey(Message))throw new InvalidDataException("Slot7 message.");break;
                    case 0xc7:if(Message<0)throw new InvalidDataException("C7 without text.");return;
                    case 0xf9:if(Read()!=5 || Read()!=5)throw new NotSupportedException("Other ship creation.");CreateShip();break;
                    case 0xfb:if(Read()!=0x45)throw new NotSupportedException("Other companion.");Join();break;
                    case 0x2c:if(Read()!=0 || Read()!=1)throw new NotSupportedException("Other flag write.");state[0xcd6]|=1;break;
                    case 0xfe:pc=Be()+0x32-0x160;break;
                    case 0xf8:ScriptReturn=0;break;
                    case 0xf2:Finished=true;Message=-1;return;
                    default:throw new NotSupportedException("Slot7 opcode "+op.ToString("x2"));
                }
            }
            throw new InvalidDataException("Slot7 budget.");
        }
        private void CreateShip()
        {
            if(ShipCreated)throw new InvalidOperationException("Duplicate F9.");
            // Exact3254C first-free initial-template writes; do not generalize to later state.
            byte[] ship={0,0,27,27,90,75,0,0,32};Array.Copy(ship,0,state,0x2ea1,9);
            for(int i=0;i<8;i++)state[0x52d4+i]=0;
            state[0x52dc]=0x19;state[0x52dd]=0x32;
            for(int i=10;i<=21;i++)state[0x52d4+i]=0;
            for(int i=22;i<=26;i++)state[0x52d4+i]=255;
            state[0x52ef]=0x80; // +1C..1D remain original6400.
            state[0x5892+15]=5;state[0x5892+16]=0x52;state[0x5892+17]=10;
            state[0x5892+18]=30;state[0x5892+19]=0;state[0x5892+20]=80;state[0x5892+21]=0;
            state[0x6aa3]=0;ShipCreated=true;
        }
        private void Join()
        {
            if(CompanionJoined)throw new InvalidOperationException("Duplicate FB.");
            state[0x2e1b]=0x45;state[0x205c]=state[0x12b6+0x2c];state[0x205d]=state[0x12b6+0x2d];state[0x205e]=6;
            CompanionJoined=true;
        }
    }
}
