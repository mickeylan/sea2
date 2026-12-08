using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype {
public sealed class JohnFacility9Resources {
 readonly byte[] message;
 readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
 public JohnFacility9Resources(byte[] bank){
  if(bank==null)throw new ArgumentNullException("bank");
  using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="9fbc148367b57690725c6c8c1369400cfa8e5304bc7cdb33fa9770bf2bc33ef6")throw new InvalidDataException("Facility9 bounded MSGAD identity");
  using(var r=new BinaryReader(new MemoryStream(bank,false))){
   if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JF9E01"||r.ReadUInt16()!=0xad)throw new InvalidDataException("Facility9 header");
   int len=r.ReadUInt16();if(len>255)throw new InvalidDataException("MSG bound");message=r.ReadBytes(len);
   int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
   if(n!=14||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility9 glyphs/tail");
  }
 }
 public byte[] Message(){return (byte[])message.Clone();}
 public Dictionary<int,byte[]> Glyphs(){var g=new Dictionary<int,byte[]>();foreach(var v in glyphs)g.Add(v.Key,(byte[])v.Value.Clone());return g;}
}
}
