$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`nusing System.Text;`n"
foreach($name in @('JohnCountryInformationResources','JohnPortSupportVisit')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class SupportOracle {
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static byte[] Ascii(byte ch){var g=new byte[8];for(int i=0;i<8;i++)g[i]=ch==32?(byte)0:(byte)(ch+i*11);return g;}
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static void Text(byte[] c,byte[] raw,int x,int y,JohnCountryInformationResources r){for(int i=0;i<raw.Length;i++){int a=raw[i];bool wide=a>=128;byte[] g=wide?r.Glyph(a*256+raw[++i]):Ascii((byte)a);for(int yy=0;yy<(wide?14:16);yy++)for(int xx=0;xx<(wide?16:8);xx++)c[(y+yy)*640+x+xx]=(byte)((g[wide?2*yy+xx/8:yy/2]&(128>>(xx%8)))!=0?0:7);x+=wide?16:8;}}
 public static void Run(){var r=new JohnCountryInformationResources(Load("john-country-information.bytes"));byte[] bank=Load("john-port-support.bytes");var labels=new Dictionary<int,byte[]>();using(var b=new BinaryReader(new MemoryStream(bank))){b.ReadBytes(8);b.ReadUInt16();for(int i=0;i<4;i++){int id=b.ReadUInt16();labels[id]=b.ReadBytes(b.ReadUInt16());}b.ReadUInt16();for(int i=0;i<6;i++){b.ReadUInt16();b.ReadBytes(28);}}
 long pixels=0;for(int owner=0;owner<8;owner++)for(int port=0;port<100;port++){
  var ds=new byte[65536];ds[0xcae]=(byte)port;ds[0x5f54+22*port+21]=(byte)(owner|0xf8);for(int i=0;i<6;i++)ds[0x6a80+37*port+8+i]=(byte)(port*3+i*39);byte[] original=(byte[])ds.Clone();
  byte[] canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)(i%16);var before=(byte[])canvas.Clone();var expected=(byte[])canvas.Clone();byte[] grid=Load("john-goods-grid.bytes");for(int y=0;y<152;y++)Array.Copy(grid,8+368*y,expected,(176+y)*640+104,368);
  // Header PATs are narrowly packed; create an independent provider from its glyph section.
  var font=new Dictionary<int,byte[]>();using(var b=new BinaryReader(new MemoryStream(bank))){b.ReadBytes(8);int n=b.ReadUInt16();for(int i=0;i<n;i++){b.ReadUInt16();b.ReadBytes(b.ReadUInt16());}n=b.ReadUInt16();for(int i=0;i<n;i++)font[b.ReadUInt16()]=b.ReadBytes(28);}
  for(int line=0;line<2;line++){byte[] raw=labels[line==0?0xb0ac:0xb0b3];for(int i=0;i<raw.Length;i+=2){byte[] g=font[raw[i]*256+raw[i+1]];for(int bit=0;bit<224;bit++)expected[(192+bit/16)*640+(line==0?280:344)+8*i+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);}}
  for(int i=0;i<6;i++){byte[] name=r.Country(i);var row=new List<byte>(name);for(int j=name.Length;j<14;j++)row.Add(32);row.AddRange(Encoding.ASCII.GetBytes(" "+ds[0x6a80+37*port+8+i].ToString(CultureInfo.InvariantCulture).PadLeft(3)+"%"));Text(expected,row.ToArray(),168,216+16*i,r);if(owner==i)Text(expected,new byte[]{42},360,216+16*i,r);}
  var visit=new JohnPortSupportVisit(ds,canvas,Load,Ascii);for(int i=0;i<canvas.Length;i++){Check(canvas[i]==expected[i],"support raster "+port+"/"+owner+"/"+i);pixels++;}for(int i=0;i<ds.Length;i++)Check(ds[i]==original[i],"support mutatedDS");Check(!visit.Key(canvas,0)&&visit.Key(canvas,13)&&visit.Finished&&!visit.Key(canvas,13),"wait/duplicate");for(int i=0;i<canvas.Length;i++)Check(canvas[i]==before[i],"support restore");
 }
 Console.WriteLine("PASS support8EC3 "+pixels+" independentpalettepixels/100ports*8ownerbits/allbytepercentvalues/immutableDS+fullunderlay/wait+duplicate; synthetic ASCII and fixture-only, no forced Player capital unlock");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.SupportOracle]::Run()
