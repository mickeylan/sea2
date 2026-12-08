using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Source-bound interpreter for the SNR0 public slot-6 record [0066,01ec).
    public sealed class JohnPublicFacility6
    {
        const int First=0x66, Last=0x1ec;
        static readonly byte[] Code=Hex(
            "dc090200070c0a0000050a09d00b010a0d0c1d0000051d0bdc090200070c0a0000050a09d00b010a00040c0b0c0900004c0b02920b0c004f040c0b0c0900014c0b02920b0c005e040c0b0c090002000e1d4c0e01420e0e0c0f01f4420e0fd00b030a31040d0b6d0d072c10008f1d08008e820c0e008e8d0d06008e2c1001ad10013feb0a00038c0a0000aaeb1e00024c1e018c1d0000aa000a1e8d0a0001378c090000c68c0a0100bd0c1e00008c0a0200c60c1e00038c090100cf0c1e00068c090201370c0b00000c290000d00c100b060c0d0000050d0c6d0db08c0d3000f34c29014c0b018f0b6300fefe00dc8c280701070c0a00018c293201100c0a00028f1d0101270c0a00018c280701278c293201270c0a0000001e0a8d280701378d293201374c1e03ed1f4c1e06fe01950f07058f07290153eb000005eb010005eb0200058e072a01640c0000020c0100020c020002ed03eb090001ed04eb090001ed05dc090200070c0a0000050a09d00b010a0d0c17000005170b8e170601920d17064f1703f2");
        readonly byte[] state;
        uint seed;
        int pc=First;
        public int SourcePc { get { return pc; } }
        public int PublicReturn { get; private set; }
        public bool Finished { get; private set; }
        public int InstructionCount { get; private set; }
        public int DrawCount { get; private set; }
        public byte[] State(){return (byte[])state.Clone();}
        public int WordAt(int p){Check(p,2);return state[p]|state[p+1]<<8;}
        static byte[] Hex(string s){byte[] b=new byte[s.Length/2];for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(s.Substring(i*2,2),16);return b;}
        static void Check(int p,int n){if(p<0||p>65536-n)throw new InvalidDataException("SNR0 DS address out of bounds.");}
        int W(int p){Check(p,2);return state[p]|state[p+1]<<8;}
        void Put(int p,int v){Check(p,2);state[p]=(byte)v;state[p+1]=(byte)(v>>8);}
        int V(int n){return W(0xd68+2*n);}
        void V(int n,int v){Put(0xd68+2*n,v);}
        int Read(){if(pc<First||pc>=Last)throw new InvalidDataException("SNR0 source PC escaped slot6.");return Code[pc++-First];}
        int Be(){return Read()<<8|Read();}
        static int Base(int s){switch(s){case 1:return 0x125a;case 2:return 0x12ae;case 3:return 0x12b6;case 0x10:return 0x7f8c;default:throw new InvalidDataException("SNR0 pointer selector.");}}
        static int Stride(int s){switch(s){case 1:return 14;case 2:return 0;case 3:return 50;case 0x10:return 7;default:throw new InvalidDataException("SNR0 pointer stride.");}}
        void Jump(int target){int p=0x56+target;if(p<First||p>=Last)throw new InvalidDataException("SNR0 branch leaves slot6.");pc=p;}
        int Operand(int mode,int token){switch(mode){case 0:return V(token);case 1:return W(V(token));case 2:return (state[0xd60+token/8]>>(token&7))&1;case 3:return token;default:throw new InvalidDataException();}}
        bool Predicate(int op,int a,int b){int left=Operand((op>>4)&3,a),right=Operand((op>>2)&3,b);switch(op&3){case 0:return left==right;case 1:return left!=right;case 2:return left<=right;default:return left>=right;}}
        void Draw(int dst,int bound){if(bound==0)throw new InvalidDataException("SNR0 EB zero bound.");seed=unchecked(seed*0x5d588b65u+1u);V(dst,(int)((seed>>8)&0x7fffu)%bound);DrawCount++;}
        void SaveSeed(){Put(0xb890,(int)seed);Put(0xb892,(int)(seed>>16));}

        public JohnPublicFacility6(byte[] retained,byte time)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K","retained");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(Code)).Replace("-","").ToLowerInvariant()!="fbf6a74e5371267428396face8af2d024af8edd7b22fbff994544d15db160854")throw new InvalidDataException("Embedded SNR0 slot6 identity.");
            state=(byte[])retained.Clone();state[0x535]=time;
            int actor=state[0x12b5], row=0x12b6+50*actor;Check(row,50);
            long factor=(short)W(row+0x26)+(long)state[row+0x24];
            seed=unchecked((uint)((state[0x532]*(long)state[0x533]*factor+state[0x534]+time)*256L));SaveSeed();
            PublicReturn=1;Execute();SaveSeed();
        }
        void Execute()
        {
            for(int budget=0;budget<4096;budget++)
            {
                if(pc==Last){Finished=true;return;}
                int op=Read(),d,s,a,b,t;InstructionCount++;
                switch(op)
                {
                    case 0xdc:d=Read();s=Read();V(d,Base(s)+Be());break;
                    case 0xd0:d=Read();s=Read();a=Read();b=Read();V(d,(Base(s)+Stride(s)*(V(a)&255)+b)&65535);break;
                    case 0x0c:d=Read();V(d,Be());break;
                    case 0x0d:d=Read();V(d,Read());break;
                    case 0x05:d=Read();s=Read();Check(V(s),1);V(d,state[V(s)]);break;
                    case 0x04:d=Read();s=Read();V(d,W(V(s)));break;
                    case 0x00:d=Read();s=Read();V(d,V(s));break;
                    case 0x4c:d=Read();V(d,V(d)+Read());break;
                    case 0x4f:d=Read();s=Read();V(d,s==0?65535:V(d)/s);break;
                    case 0x42:d=Read();s=Read();V(d,V(d)*V(s));break;
                    case 0x6d:d=Read();V(d,V(d)&Read());break;
                    case 0x2c:d=Read();s=Read();Check(0xd60+d/8,1);if((s&1)!=0)state[0xd60+d/8]|=(byte)(1<<(d&7));else state[0xd60+d/8]&=(byte)~(1<<(d&7));break;
                    case 0x82:case 0x8c:case 0x8d:case 0x8e:case 0x8f:case 0x92:a=Read();b=Read();t=Be();if(!Predicate(op,a,b))Jump(t);break;
                    case 0xad:d=Read();t=Be();if(((state[0xd60+d/8]>>(d&7))&1)==0)Jump(t);break;
                    case 0xeb:d=Read();Draw(d,Be());break;
                    case 0xed:d=Read();V(d,(int)(seed>>8)&0xffff);break;
                    case 0x0f:d=Read();s=Read();if(s!=5)throw new InvalidDataException("SNR0 special read selector.");V(d,state[0xcae]);break;
                    case 0xfe:Jump(Be());break;
                    case 0xf2:Finished=true;pc=Last;return;
                    default:throw new NotSupportedException("Uncovered SNR0 opcode "+op.ToString("x2")+" at "+(pc-1).ToString("x"));
                }
            }
            throw new InvalidDataException("SNR0 slot6 instruction budget exceeded.");
        }
    }
}
