using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
 // One original7701 C2EC stack buffer per facility-game visit, separate from immutable source bank.
 public sealed class JohnRow5GameData {
  readonly byte[] data;
  public JohnRow5GameData(JohnFacility1Row5Resources source){if(source==null)throw new ArgumentNullException("source");data=source.GameData;}
  public byte[] Snapshot {get{return (byte[])data.Clone();}}
  public ushort DiceSentinelWord {get{return (ushort)(data[0x1a4]|data[0x1a5]<<8);}}
  public void ToggleDiceSentinel(){ushort word=DiceSentinelWord;if(word<2){word=(ushort)(1-word);data[0x1a4]=(byte)word;data[0x1a5]=(byte)(word>>8);}}
 }
 public sealed class JohnFacility1Row5Resources
 {
  readonly byte[][] labels=new byte[2][];readonly byte[] picture,data;
  readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
  public JohnFacility1Row5Resources(byte[] bank)
  {
   if(bank==null)throw new ArgumentNullException();using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="da1385972b17a5e9160a028a11abfa8fb59b74e50dcdc5dc8547531148e5c242")throw new InvalidDataException("Row5 source identity");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2ROW5R1")throw new InvalidDataException("Row5 header");for(int i=0;i<2;i++){int n=r.ReadUInt16();labels[i]=r.ReadBytes(n);if(n!=(i==0?8:4)||labels[i].Length!=n)throw new InvalidDataException("Row5 label");}if(r.ReadUInt16()!=3)throw new InvalidDataException("Row5 messages");foreach(int id in new[]{0x3d3,0x3e9,0x3f2}){if(r.ReadUInt16()!=id)throw new InvalidDataException("Row5 messageID");int n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Row5 text");messages.Add(id,raw);}if(r.ReadUInt16()!=19)throw new InvalidDataException("Row5 PAT count");for(int i=0;i<19;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}picture=r.ReadBytes(256000);data=r.ReadBytes(5568);if(picture.Length!=256000||data.Length!=5568||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Row5 payload");foreach(byte p in picture)if(p>15)throw new InvalidDataException("Row5 index");}
  }
  public byte[][] MenuRows(){return new[]{(byte[])labels[0].Clone(),(byte[])labels[1].Clone()};}
  public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Unrecovered row5 PAT");return (byte[])raw.Clone();}
  public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Unrecovered row5 message");return (byte[])raw.Clone();}
  public byte[] GameData {get{return (byte[])data.Clone();}}
  // 0000:5B5D AX0 DX0 adds the single original physicalY40.
  public void DrawPicture(byte[] canvas){if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");Array.Copy(picture,0,canvas,40*640,picture.Length);}
 }
}
