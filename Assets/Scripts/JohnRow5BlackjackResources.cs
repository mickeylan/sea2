using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype {
 public sealed class JohnRow5BlackjackResources {
  readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();readonly byte[] formats;
  public JohnRow5BlackjackResources(byte[] bank){
   if(bank==null)throw new ArgumentNullException("bank");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="88241fe79a8cea61ad1ee0d179b1d43e8c1ee6fdb6e98c83342947411ef073c9")throw new InvalidDataException("Blackjack text identity");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2BJTXT1"||r.ReadUInt16()!=25)throw new InvalidDataException("Blackjack header");for(int i=0;i<25;i++){int id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(n<1||n>=256||raw.Length!=n)throw new InvalidDataException("Blackjack message");messages.Add(id,raw);}formats=r.ReadBytes(85);if(formats.Length!=85||r.ReadUInt16()!=78)throw new InvalidDataException("Blackjack formats/PAT");for(int i=0;i<78;i++){int code=r.ReadUInt16();byte[] raw=r.ReadBytes(28);if(raw.Length!=28)throw new EndOfStreamException();glyphs.Add(code,raw);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Blackjack tail");}
  }
  public byte[] Message(int id){byte[] b;if(!messages.TryGetValue(id,out b))throw new NotSupportedException("Unrecovered blackjack message");return (byte[])b.Clone();}
  public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b))throw new NotSupportedException("Unrecovered blackjack PAT");return (byte[])b.Clone();}
  public byte[] Format(int pointer){int at=pointer-0xb4f6;if(at<0||at>=formats.Length)throw new NotSupportedException("Blackjack source pointer");int end=Array.IndexOf(formats,(byte)0,at);if(end<0)throw new InvalidDataException("Blackjack source NUL");byte[] b=new byte[end-at];Array.Copy(formats,at,b,0,b.Length);return b;}
 }
}
