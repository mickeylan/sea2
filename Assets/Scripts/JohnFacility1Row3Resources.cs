using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
 // Three same-fleet6270 source replies; no other captain or callback fallback.
 public sealed class JohnFacility1Row3Resources
 {
  readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
  readonly JohnPortChatResources chat;
  public JohnFacility1Row3Resources(byte[] bank,JohnPortChatResources table)
  {
   if(bank==null||table==null)throw new ArgumentNullException();chat=table;
   using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="7d9486e909f72878c753bea4bc3252334db69da240eafdfd66c1cb4914450436")throw new InvalidDataException("Row3 source identity");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2ROW3F1"||r.ReadUInt16()!=3)throw new InvalidDataException("Row3 header");for(int i=0;i<3;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(id!=0x86+i||n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Row3 message");messages.Add(id,raw);}if(r.ReadUInt16()!=29)throw new InvalidDataException("Row3 PAT count");for(int i=0;i<29;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Row3 tail");}
  }
  public void LoadEmpty(byte[] bank)
  {
   if(bank==null)throw new ArgumentNullException("bank");
   using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="6d3645b8a4592d0c70e03198d27a29217b23a6d7c85500d65940b7813687c166")throw new InvalidDataException("Row3 empty source identity");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2R3EMP1"||r.ReadUInt16()!=2)throw new InvalidDataException("Row3 empty header");for(int i=0;i<2;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(id!=0x26+i||n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Row3 empty message");messages[id]=raw;}if(r.ReadUInt16()!=21)throw new InvalidDataException("Row3 empty PAT count");for(int i=0;i<21;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs[code]=raw;}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Row3 empty tail");}
  }
  public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Unrecovered row3 message");return (byte[])raw.Clone();}
  public byte[] Glyph(int code){byte[] raw;if(glyphs.TryGetValue(code,out raw))return (byte[])raw.Clone();return chat.Glyph(code);}
  public byte[] TableRow(byte[] state,int actor)
  {
   if(state==null||state.Length!=65536||actor<0||actor>=120)throw new NotSupportedException("Row3 actor domain");
   var parts=new byte[2][];for(int f=0;f<2;f++){int at=0x12b6+50*actor+13*f,n=0;while(n<13&&state[at+n]!=0)n++;if(n>=13||n%2!=0)throw new NotSupportedException("Row3 bounded source name");parts[f]=new byte[n];Array.Copy(state,at,parts[f],0,n);}
   var b=new List<byte>();int used=0;byte[] format=chat.TableFormat();for(int i=0;i<format.Length;i++){if(format[i]==37){if(++i>=format.Length||format[i]!=115||used>=2)throw new InvalidDataException("Row3 table format");b.AddRange(parts[used++]);}else b.Add(format[i]);}if(used!=2)throw new InvalidDataException("Row3 name arguments");byte[] row=b.ToArray();for(int i=0;i<row.Length;i++)if(row[i]>=129){if(i+1>=row.Length)throw new InvalidDataException("Row3 code");Glyph(row[i]*256+row[++i]);}return row;
  }
 }
}
