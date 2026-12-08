using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
 // Original6270 ordinary62F0 tail; byte arguments, no Unicode/name substitutions.
 public sealed class JohnRow3GreetingResources
 {
  readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();readonly byte[][] countries=new byte[6][],jobs=new byte[7][];
  public JohnRow3GreetingResources(byte[] bank){if(bank==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="e6667abc257614a5e164404d418ddc91076b8629899db006dd179e291a4a90ca")throw new InvalidDataException("6270 greeting identity");using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2R3GRE1"||r.ReadUInt16()!=5)throw new InvalidDataException("6270 header");foreach(int id in new[]{0x29,0x2a,0x2b,0x89,0x8a}){if(r.ReadUInt16()!=id)throw new InvalidDataException("6270 message order");messages.Add(id,r.ReadBytes(r.ReadUInt16()));}foreach(byte[][] group in new[]{countries,jobs}){if(r.ReadUInt16()!=group.Length)throw new InvalidDataException("6270 constant count");for(int i=0;i<group.Length;i++)group[i]=r.ReadBytes(r.ReadUInt16());}if(r.ReadUInt16()!=41)throw new InvalidDataException("6270 PAT count");for(int i=0;i<41;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("6270 tail");}}
  // DS08DE indexes6..15 are already retained in the authenticated NPC bank.
  // Indexes12..15 overlap skill constants: preserve the literal source lookup,
  // never reinterpret it as a new invented country or eligibility predicate.
  public JohnRow3GreetingResources(byte[] bank,byte[] npc):this(bank)
  {
   if(npc==null)throw new ArgumentNullException("npc");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(npc)).Replace("-","").ToLowerInvariant()!="323f3faef9469ee0c859229b4c363f1ba6149e3f7bad4f9ef23da5b88220dbd5")throw new InvalidDataException("6270 supplementary DS08DE identity");
   var constants=new Dictionary<int,byte[]>();var pointers=new Dictionary<int,int>();using(var r=new BinaryReader(new MemoryStream(npc,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2NMSG02"||r.ReadUInt16()!=18)throw new InvalidDataException("6270 NPC header");for(int i=0;i<18;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}if(r.ReadUInt16()!=173)throw new InvalidDataException("6270 NPC PAT count");for(int i=0;i<173;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(!glyphs.ContainsKey(code))glyphs.Add(code,raw);}if(r.ReadUInt16()!=45)throw new InvalidDataException("6270 NPC string count");for(int i=0;i<45;i++){int at=r.ReadUInt16();constants.Add(at,r.ReadBytes(r.ReadUInt16()));}if(r.ReadUInt16()!=17)throw new InvalidDataException("6270 NPC pointer count");for(int i=0;i<17;i++)pointers.Add(r.ReadUInt16(),r.ReadUInt16());if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("6270 NPC tail");}
   var extended=new byte[16][];for(int i=0;i<16;i++){extended[i]=constants[pointers[0x8de+2*i]];if(i<6&&BitConverter.ToString(extended[i])!=BitConverter.ToString(countries[i]))throw new InvalidDataException("6270 duplicate country differs");}countries=extended;
  }
  public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("6270 greeting PAT outside retained scope");return (byte[])g.Clone();}
  public byte[] Message(int id){return (byte[])messages[id].Clone();}
  public byte[] Description(byte[] ds,int actor,byte[][] fragments)
  {
   if(ds==null||ds.Length!=65536||actor<0||actor>=120)throw new ArgumentException("6270 DS/actor");int p=0x12b6+50*actor,fleet=ds[p+44];if(fleet==255)return Message(0x2b);
   if((fleet>=60&&fleet<70)||fleet/10>=countries.Length)throw new NotSupportedException("6270 ordinary DS08DE index outside retained scope or special60..69 route");int job=ds[p+46];if(job>=7)throw new NotSupportedException("6270 job outside retained0..6");if(fragments==null||fragments.Length!=3)throw new ArgumentException("Original MENU0B three fragments");int rem=fleet%10,index=rem==0?0:rem/5+1;
   var name=new List<byte>();int end=Array.IndexOf(ds,(byte)0,p,13);if(end<0)throw new NotSupportedException("6270 actor given name exceeds13");for(int i=p;i<end;i++)name.Add(ds[i]);
   byte[][] args=job==1?new[]{countries[fleet/10],fragments[index],name.ToArray()}:new[]{countries[fleet/10],fragments[index],jobs[job],name.ToArray()};int used=0;byte[] raw=messages[job==1?0x89:0x8a];var result=new List<byte>(messages[0x2a]);
   for(int i=0;i<raw.Length;i++){if(raw[i]>=129){result.Add(raw[i]);result.Add(raw[++i]);}else if(raw[i]==37&&i+1<raw.Length&&raw[i+1]==115){if(used>=args.Length)throw new InvalidDataException("6270 argument overflow");result.AddRange(args[used++]);i++;}else result.Add(raw[i]);}if(used!=args.Length)throw new InvalidDataException("6270 unused arguments");return result.ToArray();
  }
 }
}
