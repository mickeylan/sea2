using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;
namespace Sea2.Prototype
{
 public sealed class JohnSlot1Event09
 {
  readonly byte[] state,code;readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>();int pc,v0;bool closedPulse;
  public int Slot{get;private set;} public int Portrait{get;private set;} public int Message{get;private set;} public int WaitCount{get;private set;}
  public bool Finished{get;private set;} public int ScriptReturn{get;private set;} public bool WindowsClosedPulse{get{return closedPulse;}}
  public bool MoneySourceRefreshPending{get;private set;} public uint Money{get{return BitConverter.ToUInt32(state,0x12ae);}}
  public JohnSlot1Event09(byte[] bank,byte[] retained)
  {
   if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained business state.");state=(byte[])retained.Clone();
   using(var h=SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="614eafc97a2f1f5350a3b9ee0bf022156e38dfb6720aca81d036047e29e7fb55")throw new InvalidDataException("Event09 identity.");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(9))!="S2JEVENT9")throw new InvalidDataException("Event09 header.");code=r.ReadBytes(r.ReadUInt16());r.ReadBytes(136*112+2*5120);int n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16();messages.Add(id,r.ReadBytes(r.ReadUInt16()));}int g=r.ReadUInt16();r.ReadBytes(g*30);if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Event09 trailing.");}
  }
  int Read(){return code[pc++];}int Be(){return Read()<<8|Read();}
  public byte[] State(){return(byte[])state.Clone();}public byte[] Raw(int id){return(byte[])messages[id].Clone();}
  public void Begin(){if(pc!=0)throw new InvalidOperationException();state[0xd5c]=1;state[0xd5d]=0;Run();}public void CompleteWait(){if(Finished||Message<0)throw new InvalidOperationException();WaitCount++;closedPulse=false;MoneySourceRefreshPending=false;Message=-1;Run();}
  void Run(){for(int budget=0;budget<300;budget++){int op=Read();switch(op){case 0xc0:Slot=Read();break;case 0xcc:Portrait=Be();break;case 0xc8:Message=Be();if(!messages.ContainsKey(Message))throw new InvalidDataException("Event09 message.");break;case 0xc7:return;case 0x0c:if(Read()!=0)throw new NotSupportedException("Event09 0C");v0=Be();state[0xcde]=(byte)v0;state[0xcdf]=(byte)(v0>>8);break;case 0xe6:if(Read()!=0)throw new NotSupportedException("Event09 E6");int add=v0;ulong sum=(ulong)Money+(uint)add;uint money=(uint)Math.Min(sum,600000000UL);Array.Copy(BitConverter.GetBytes(money),0,state,0x12ae,4);MoneySourceRefreshPending=true;break;case 0xc4:closedPulse=true;break;case 0xdc:if(Read()!=0||Read()!=5)throw new NotSupportedException("Event09 DC");int variable=Be();if(variable==15)v0=0x2bed;else if(variable==0x10f)v0=0x2c00;else throw new NotSupportedException("Event09 variable");break;case 0x1d:if(Read()!=0||Read()!=100)throw new NotSupportedException("Event09 1D");state[v0]=100;break;case 0x2c:if(Read()!=5||Read()!=1)throw new NotSupportedException("Event09 flag");state[0xcd6]|=32;state[0xcde]=(byte)v0;state[0xcdf]=(byte)(v0>>8);break;case 0xf8:ScriptReturn=0;break;case 0xf2:Finished=true;Message=-1;return;default:throw new NotSupportedException("Event09 opcode "+op.ToString("x2"));}}throw new InvalidDataException("Event09 budget.");}
 }
}
