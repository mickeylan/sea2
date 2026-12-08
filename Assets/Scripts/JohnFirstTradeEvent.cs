using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Bounded original first-visit script execution, NOT a general SNR VM or save state.
    // Source templates stay separate from selection attributes and live game initialization.
    public sealed class JohnFirstTradeEvent
    {
        private readonly byte[] memory=new byte[65536],code,body;
        private readonly Dictionary<int,byte[]> text=new Dictionary<int,byte[]>();
        private int publicPc=0x306,johnPc;
        public int InstructionCount { get; private set; }
        public int PublicReturn { get; private set; }
        public int ScriptReturn { get; private set; }
        public int PendingMessage { get; private set; }
        public int WaitCount { get; private set; }
        public bool Finished { get; private set; }
        public bool HandlerAllowed { get { return Finished && PublicReturn!=0 && ScriptReturn!=0; } }
        public JohnFirstTradeEvent(byte[] bank):this(bank,null){}
        public JohnFirstTradeEvent(byte[] bank,byte[] current)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="95a9953b0a5ee1ab9ba0997b03429b3f3ece711232873f8ff33ecbad39a32dbb")throw new InvalidDataException("First event identity.");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JEVT01")throw new InvalidDataException("Event header.");
                Array.Copy(r.ReadBytes(32117),0,memory,0xca4,32117);
                code=r.ReadBytes(0x433-0x306);body=r.ReadBytes(0x33);
                for(int i=0;i<6;i++){int id=r.ReadUInt16();r.ReadUInt32();text.Add(id,r.ReadBytes(r.ReadUInt16()));}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Event trailing data.");
            }
            if(current!=null){if(current.Length!=65536)throw new ArgumentException("Current event memory");Array.Copy(current,memory,65536);}
            PendingMessage=-1;ScriptReturn=1;
        }
        public byte[] RawMessage(int id){return (byte[])text[id].Clone();}
        public int ByteAt(int address){return memory[address];}
        public byte[] State(){return (byte[])memory.Clone();}
        public int WordAt(int address){return memory[address]|(memory[address+1]<<8);}
        private void Word(int address,int value){memory[address]=(byte)value;memory[address+1]=(byte)(value>>8);}
        private int Var(int index){return WordAt(0xd68+2*index);}
        private void Var(int index,int value){Word(0xd68+2*index,value);}
        private int Read(){return code[publicPc++-0x306];}
        private int Be(){return (Read()<<8)|Read();}
        private static int Base(int selector)
        {switch(selector){case 1:return 0x125a;case 2:return 0x12ae;case 3:return 0x12b6;default:throw new NotSupportedException("SNR pointer selector.");}}
        public void ExecutePublic()
        {
            if(InstructionCount!=0)throw new InvalidOperationException("Public invocation cannot be replayed.");
            Word(0xde6,0);PublicReturn=1;
            for(int budget=0;budget<64;budget++)
            {
                int at=publicPc,op=Read();InstructionCount++;
                int dst,src,target;
                switch(op)
                {
                    case 0xdc:dst=Read();src=Read();Var(dst,Base(src)+Be());break;
                    case 0xd0:dst=Read();src=Read();int index=Read(),offset=Read();Var(dst,Base(src)+(src==1?14:50)*Var(index)+offset);break;
                    case 0x0c:dst=Read();Var(dst,Be());break;
                    case 0x05:dst=Read();src=Read();Var(dst,memory[Var(src)]);break;
                    case 0x04:dst=Read();src=Read();Var(dst,WordAt(Var(src)));break;
                    case 0x00:dst=Read();src=Read();Var(dst,Var(src));break;
                    case 0x4c:dst=Read();Var(dst,Var(dst)+Read());break;
                    case 0x42:dst=Read();src=Read();Var(dst,Var(dst)*Var(src));break;
                    case 0x6d:dst=Read();Var(dst,Var(dst)&Read());break;
                    case 0x2c:dst=Read();src=Read();if(src!=0)throw new NotSupportedException("Flag assignment.");memory[0xd60+dst/8]&=(byte)~(1<<(dst%8));break;
                    case 0x92:dst=Read();src=Read();target=Be();if(Var(src)>WordAt(Var(dst)))publicPc=target+0x56;break;
                    case 0x8f:dst=Read();src=Read();target=Be();if(Var(dst)>src)publicPc=target+0x56;break;
                    case 0x82:dst=Read();src=Read();target=Be();if(Var(src)>Var(dst))publicPc=target+0x56;break;
                    case 0xad:dst=Read();target=Be();if((memory[0xd60+dst/8]&(1<<(dst%8)))==0)publicPc=target+0x56;break;
                    case 0xf2:
                        Word(0x412,publicPc-0x56);Word(0x418,publicPc-0x56);Word(0x52e,publicPc-0x56);
                        memory[0xb87a]=(byte)op;
                        if(at!=0x432)throw new InvalidDataException("Unexpected first-public stop.");return;
                    default:throw new NotSupportedException("Uncovered public branch opcode "+op.ToString("x2")+" at "+at.ToString("x"));
                }
                memory[0xb87a]=(byte)op;
            }
            throw new InvalidDataException("Public event budget exceeded.");
        }
        public void BeginJohn()
        {
            if(InstructionCount==0 || johnPc!=0 || Finished)throw new InvalidOperationException("First invoke order.");
            johnPc=0;NextJohn(); // Evaluate original AC00 against the retained career.
        }
        private void NextJohn()
        {
            while(johnPc<body.Length)
            {
                int op=body[johnPc++];
                if(op==0xc0){if(body[johnPc++]!=0)throw new InvalidDataException("SNR window state.");}
                else if(op==0xc8){PendingMessage=(body[johnPc++]<<8)|body[johnPc++];}
                else if(op==0xc7){if(PendingMessage<0)throw new InvalidDataException("Wait without message.");return;}
                else if(op==0xf8){ScriptReturn=0;}
                else if(op==0xad || op==0xac)
                {int flag=body[johnPc++],target=(body[johnPc++]<<8)|body[johnPc++];bool set=(memory[0xcd6+flag/8]&(1<<(flag%8)))!=0;if(op==0xac?set:!set)johnPc=target-0x749;}
                else if(op==0xf2){Finished=true;PendingMessage=-1;return;}
                else throw new NotSupportedException("Uncovered John opcode "+op.ToString("x2"));
            }
            throw new InvalidDataException("John script ran out of bytes.");
        }
        public void CompleteWait()
        {
            if(PendingMessage<0 || Finished)throw new InvalidOperationException("No pending C7 wait.");
            WaitCount++;PendingMessage=-1;NextJohn();
        }
    }
}
