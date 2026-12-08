using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;
namespace Sea2.Prototype{
 public sealed class JohnEvent10{
 readonly byte[] state,code;readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>();int pc;
 public int Slot{get;private set;}public int Portrait{get;private set;}public int Message{get;private set;}public int WaitCount{get;private set;}public bool Finished{get;private set;}
 public JohnEvent10(byte[] bank,byte[] retained,byte time){
 if(retained==null||retained.Length!=65536||(retained[0xcd6]&35)!=33)throw new InvalidOperationException("Expected flag21 post09 state");
 if(time>66)throw new NotSupportedException("Source time>66 branches to129; not recovered, no forced17pages");
 using(var h=SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="53b6da589d32b60a6aa5c86df7cc80332e3eac33cc92f0ea9e1d0ada2feb710e")throw new InvalidDataException("Event10 identity");
 state=(byte[])retained.Clone();state[0xd5c]=state[0xd5d]=0;state[0xce0]=time;state[0xce1]=0;
 using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JEVT10")throw new InvalidDataException();code=r.ReadBytes(r.ReadUInt16());r.ReadBytes(5120);for(int i=0;i<17;i++){int id=r.ReadUInt16();messages[id]=r.ReadBytes(r.ReadUInt16());}}
 Message=-1;
 }
 public byte[] State(){return(byte[])state.Clone();}public byte[] Raw(int id){return(byte[])messages[id].Clone();}
 int Read(){return code[pc++];}int Be(){return Read()<<8|Read();}
 public void Begin(){if(pc!=0)throw new InvalidOperationException();Run();}
 public void CompleteWait(){if(Finished||Message<0)throw new InvalidOperationException();WaitCount++;Message=-1;Run();}
 void Run(){for(int budget=0;budget<30;budget++){switch(Read()){
 case 0xc0:Slot=Read();break;case 0xcc:Portrait=Be();break;case 0xc8:Message=Be();break;case 0xc7:return;
 case 0xdc:if(Read()!=0||Read()!=6||Be()!=63)throw new InvalidDataException();state[0xcde]=0x57;state[0xcdf]=0x2e;break;
 case 0x1d:if(Read()!=0||Read()!=52)throw new InvalidDataException();state[0x2e57]=52;break;
 case 0x2c:if(Read()!=1||Read()!=1)throw new InvalidDataException();state[0xcd6]|=2;break;
 case 0xfe:if(Be()!=0x262)throw new InvalidDataException();Finished=true;Message=-1;return; // pinned target294 F8/F2 return0
 default:throw new InvalidDataException("Event10 opcode");}}throw new InvalidDataException("Budget");}
 }
}
