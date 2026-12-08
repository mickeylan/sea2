using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
 // Original1FD9:65AB ordinary callback. Story63BF/64B6 and nonzero price
 // regions remain preflight limits, not eligibility gates. No RNG in65AB.
 public sealed class JohnRow3PaidResources
 {
  readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();readonly byte[][] skills=new byte[5][];
  public JohnRow3PaidResources(byte[] bank)
  {
   if(bank==null)throw new ArgumentNullException("bank");
   using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="3b06ef5831f154a52ba2091189d2fb6b6ead85632c31dc6ec56022b75297d445")throw new InvalidDataException("65AB source identity");
   using(var r=new BinaryReader(new MemoryStream(bank,false))){if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2R3PAY1"||r.ReadUInt16()!=6)throw new InvalidDataException("65AB header");int[] ids={0x2c,0x2d,0x2e,0x4c,0x8b,0x35d};foreach(int id in ids){if(r.ReadUInt16()!=id)throw new InvalidDataException("65AB message order");messages.Add(id,r.ReadBytes(r.ReadUInt16()));}if(r.ReadUInt16()!=5)throw new InvalidDataException("65AB five skills");for(int i=0;i<5;i++)skills[i]=r.ReadBytes(r.ReadUInt16());if(r.ReadUInt16()!=51)throw new InvalidDataException("65AB glyph count");for(int i=0;i<51;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("65AB tail");}
  }
  public byte[] Message(int id){return (byte[])messages[id].Clone();}
  public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("65AB PAT outside source");return (byte[])g.Clone();}
  public byte[] Hint(int skill)
  {
   if(skill<0||skill>=5)throw new ArgumentOutOfRangeException("skill");var result=new List<byte>(messages[0x2e]);byte[] raw=messages[0x8b];int used=0;
   for(int i=0;i<raw.Length;i++){if(raw[i]>=129){result.Add(raw[i]);result.Add(raw[++i]);}else if(raw[i]==37&&i+1<raw.Length&&raw[i+1]==115){result.AddRange(skills[skill]);i++;used++;}else result.Add(raw[i]);}if(used!=1)throw new InvalidDataException("65AB skill format");return result.ToArray();
  }
 }
 public sealed class JohnRow3PaidVisit
 {
  readonly JohnRow3PaidResources text;readonly int actorPointer,increment;byte[] state;
  public int MessageId {get;private set;}public byte[] Page {get;private set;}
  public bool Finished {get;private set;}public bool HintPage {get;private set;}
  public int Price {get;private set;}public int Skill {get;private set;}
  public byte[] State {get{return (byte[])state.Clone();}}
  static int W(byte[] s,int p){return s[p]|s[p+1]<<8;}
  public static void Preflight(byte[] s,int actor)
  {
   if(s==null||s.Length!=65536||actor<0||actor>=120)throw new ArgumentException("65AB DS/actor");
   if(s[0xcae]!=0||s[0x6a80+36]!=0)throw new NotSupportedException("65AB price region outside retained port0/region0");
   int p=W(s,0xc2ce);if(p<0x12b6||p>0x12b6+119*50||(p-0x12b6)%50!=0)throw new NotSupportedException("65AB player actor pointer");
   if(W(s,0xaeea)!=0x12b6+50*actor||s[0xbb38]!=actor)throw new NotSupportedException("65AB selected actor pointer mismatch");
   int mode=W(s,0xaef0);if(mode>1)throw new NotSupportedException("65AB greeting mode outside0/1");
   int type=W(s,0xd74);if(s[0xd5e]!=0&&s[0xd8a]==actor&&W(s,0xd8c)!=0&&(type==11||type==5))throw new NotSupportedException("65AB story63BF/64B6 owner not connected");
  }
  public JohnRow3PaidVisit(byte[] retained,int actor,JohnRow3PaidResources source,JohnDrinkResources priceSource)
  {
   Preflight(retained,actor);if(source==null||priceSource==null)throw new ArgumentNullException();byte[] price=priceSource.SourceData(0x7be);if(price.Length!=1)throw new InvalidDataException("65AB source price");
   text=source;Price=price[0];state=(byte[])retained.Clone();actorPointer=0x12b6+50*actor;Skill=-1;
   //65CF compares signed high word first, then unsigned low word. A negative
   // wallet rejects even though5785's unsigned helper alone could subtract.
   short high=(short)W(state,0x12b0);if(high<0||(high==0&&W(state,0x12ae)<Price)){MessageId=0x4c;Page=text.Message(MessageId);return;}
   uint cash=(uint)(W(state,0x12ae)|W(state,0x12b0)<<16);cash=unchecked(cash-(uint)Price);for(int i=0;i<4;i++)state[0x12ae+i]=(byte)(cash>>(8*i));
   int player=W(state,0xc2ce);bool match=((state[player+47]^state[actorPointer+47])&3)==0;increment=(match?3:1)*6*((state[actorPointer+47]&64)!=0?2:1);
   MessageId=W(state,0xaef0)==1?0x35d:match?0x2c:0x2d;Page=text.Message(MessageId);
  }
  public bool Acknowledge(int key)
  {
   if(Finished||(key!=13&&key!=27&&key!=48))return false;
   if(HintPage||MessageId==0x4c){Finished=true;return true;}
   state[actorPointer+43]=(byte)Math.Min(100,state[actorPointer+43]+increment);int max=0,best=0;
   for(int i=0;i<5;i++)if(state[actorPointer+28+i]>max){max=state[actorPointer+28+i];best=i;}
   if(state[actorPointer+43]>30&&max>75){Skill=best;HintPage=true;MessageId=0x2e;Page=text.Hint(best);}else Finished=true;
   return true;
  }
 }
}
