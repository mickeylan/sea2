using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;
namespace Sea2.Prototype{
 public sealed class JohnEvent11{
 readonly byte[] state;readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>();readonly bool prompt;int page;
 public bool Finished{get;private set;}public int Message{get{return Finished?-1:prompt?0x13+page:0x80+page;}}
 public int Slot{get{return prompt?(page==1?2:1):(page==0?2:0);}}public int Portrait{get{return prompt?(page==1?0:6):31;}}
 public JohnEvent11(byte[] bank,byte[] retained,byte time,bool promptOnly){
 if(retained==null||retained.Length!=65536||(retained[0xcd6]&43)!=35)throw new InvalidOperationException("Expected post10 flag23");
 if(!promptOnly&&(time<12||time>=60))throw new NotSupportedException("Slot2 closed: requires12<=time<60");
 using(var h=SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="67cb267fc22e55dcb6d17dea0d327f1ea1d2439838c96f1572d55a5b67f1f5bb")throw new InvalidDataException("Event11 identity");
 state=(byte[])retained.Clone();state[0xd5c]=state[0xd5d]=0;prompt=promptOnly;
 using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JEVT11")throw new InvalidDataException();r.ReadBytes(15232);for(int i=0;i<8;i++){int id=r.ReadUInt16();messages[id]=r.ReadBytes(r.ReadUInt16());}}
 }
 public byte[] Raw(int id){return(byte[])messages[id].Clone();}public byte[] State(){return(byte[])state.Clone();}
 public void CompleteWait(){if(Finished)throw new InvalidOperationException();page++;if(page<(prompt?3:4))return;if(!prompt)ConvertShip();Finished=true;}
 void ConvertShip(){
 if(state[0x2ea9]!=32||state[0x52ef]!=128||state[0x2e1b]!=69)throw new NotSupportedException("Only proven first ship/captain candidates");
 state[0x538]=state[0x539]=0;state[0x53a]=69;state[0x53b]=0;
 state[0x2ea9]=(byte)((state[0x2ea9]&223)|16);state[0x52ef]=0;state[0x12e4]=1;state[0x6aa3]=255;
 byte[] name=messages[0x84];Array.Copy(name,0,state,0x5892,name.Length);state[0x5892+name.Length]=0;
 state[0x2e9e]=6;state[0xcd6]|=8;
 }
 }
}
