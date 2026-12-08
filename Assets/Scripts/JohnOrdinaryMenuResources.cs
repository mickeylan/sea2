using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype {
// Only the authenticated MENU1/4 records referenced by facilities6/4.
public sealed class JohnOrdinaryMenuResources {
 readonly Dictionary<int,byte[][]> menus=new Dictionary<int,byte[][]>();
 readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
 public JohnOrdinaryMenuResources(byte[] bank){
  if(bank==null)throw new ArgumentNullException("bank");
  using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="e356a0e46deeb9f6fe468ae0d3fcea23ba07fc0398302ab48ec5e9db96c8cd0b")throw new InvalidDataException("Ordinary menu source identity");
  using(var r=new BinaryReader(new MemoryStream(bank,false))){
   if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2F4MNU1"||r.ReadUInt16()!=2)throw new InvalidDataException("Ordinary menu header");
   for(int j=0;j<2;j++){int id=r.ReadUInt16();byte[] raw=r.ReadBytes(r.ReadUInt16());var rows=new List<byte[]>();int start=2;
    for(int i=2;i<raw.Length;i++)if(raw[i]==0){var row=new byte[i-start];Array.Copy(raw,start,row,0,row.Length);rows.Add(row);start=i+1;}
    if((id!=1&&id!=4)||rows.Count!=(id==1?2:3)||raw[1]!=rows.Count||start!=raw.Length)throw new InvalidDataException("Ordinary menu rows");menus.Add(id,rows.ToArray());
   }
   int n=r.ReadUInt16();for(int j=0;j<n;j++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
   if(n!=20||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Ordinary menu glyphs/tail");
  }
 }
 public byte[][] MenuRows(int id){byte[][] raw;if(!menus.TryGetValue(id,out raw))throw new NotSupportedException("Unextracted ordinary menu");var copy=new byte[raw.Length][];for(int i=0;i<raw.Length;i++)copy[i]=(byte[])raw[i].Clone();return copy;}
 public byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Unextracted menu glyph");return (byte[])g.Clone();}
}
}
