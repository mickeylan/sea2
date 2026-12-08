using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype {
 public sealed class JohnRow5DiceResources {
  readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();readonly byte[] formats;
  public JohnRow5DiceResources(byte[] bank){
   if(bank==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="77828a4515c1442f3dafad64156350cd51d665d2819610a6454d58263d3e2984")throw new InvalidDataException("Dice text identity");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2DICET1"||r.ReadUInt16()!=28)throw new InvalidDataException("Dice header");for(int i=0;i<28;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Dice message");messages.Add(id,raw);}int length=r.ReadUInt16();if(length!=147)throw new InvalidDataException("Dice DS length");formats=r.ReadBytes(length);if(formats.Length!=length||r.ReadUInt16()!=96)throw new InvalidDataException("Dice formats/PAT");for(int i=0;i<96;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Dice tail");}
  }
  public byte[] Message(int id){byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Unrecovered dice message");return (byte[])raw.Clone();}
  public byte[] Glyph(int code){byte[] raw;if(!glyphs.TryGetValue(code,out raw))throw new NotSupportedException("Unrecovered dice PAT");return (byte[])raw.Clone();}
  public byte[] Format(int pointer){int at=pointer-0xb548;if(at<0||at>=formats.Length)throw new NotSupportedException("Dice source pointer");int end=Array.IndexOf(formats,(byte)0,at);if(end<0)throw new InvalidDataException("Dice source NUL");byte[] raw=new byte[end-at];Array.Copy(formats,at,raw,0,raw.Length);return raw;}
  public byte[] Category(int classification){int index=JohnRow5DiceHand.LabelIndex(classification),at=0xb5b8-0xb548+2*index;return Format(formats[at]|formats[at+1]<<8);}
 }
}
