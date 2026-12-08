$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`nusing System.Text;`n"
foreach($p in @('Assets/Scripts/JohnCountryInformationResources.cs','Assets/Scripts/JohnCountryInformationScreen.cs')){$source += [regex]::Replace([IO.File]::ReadAllText($p),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class CountryInformationOracle {
 static byte[] Ascii(byte ch){var g=new byte[8];for(int i=0;i<8;i++)g[i]=ch==32?(byte)0:(byte)(ch^(i*37));return g;}
 static string Raw(byte[] b){return Encoding.GetEncoding(28591).GetString(b);}
 static byte[] Bytes(string s){return Encoding.GetEncoding(28591).GetBytes(s);}
 static void Text(byte[] c,JohnCountryInformationResources r,string text,int x,int y){int color=0;byte[] b=Bytes(text);for(int i=0;i<b.Length;i++){int a=b[i];if(a==27){if(b[++i]!=67)throw new Exception("oracle ESC");color=b[++i]-48;continue;}bool wide=a>=128;byte[] g=wide?r.Glyph(a*256+b[++i]):Ascii((byte)a);for(int bit=0;bit<(wide?224:128);bit++){int xx=bit%(wide?16:8),yy=bit/(wide?16:8),p=wide?bit/8:yy/2;c[(y+yy)*640+x+xx]=(byte)((g[p]&(128>>(xx%8)))!=0?color:7);}x+=wide?16:8;}}
 static string N(int v,int w){return v.ToString(CultureInfo.InvariantCulture).PadLeft(w);}
 public static void Run(byte[] bank){var r=new JohnCountryInformationResources(bank);var view=new JohnCountryInformationScreen(r);long pixels=0;
  for(int v=0;v<256;v++){
   int country=v%6,at=0x117a+32*country;var ds=new byte[65536];ds[0x12b5]=(byte)(255-v);int affinityAt=0x125a+14*(255-v)+6+country;ds[affinityAt]=(byte)v;ds[at]=(byte)(v*17);ds[at+1]=(byte)(v*29);
   for(int j=0;j<6;j++){ds[at+11+j]=(byte)(v+j);ds[at+18+j]=(byte)(v^j);}
   byte[] before=(byte[])ds.Clone(),canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)((i*7+i/640)%16);var expected=(byte[])canvas.Clone();
   string header=Raw(r.Label(0xb43e)).Replace("%5d",N(unchecked((short)(ds[at]+256*ds[at+1])),5));
   Text(expected,r,header+(v<100?Raw(r.Label(0xb455)):"")+N(Math.Abs(100-v),4)+"\x1b"+"C0",168,184);
   Text(expected,r,Raw(r.Label(0xb460)),168,200);Text(expected,r,Raw(r.Label(0xb469)),320,216);
   int row=0;for(int j=0;j<6;j++)if(j!=country){int rel=ds[at+11+j],f=ds[at+18+j],y=232+16*row++;string name=Raw(r.Country(j)).PadRight(14);Text(expected,r,name+(rel<30?"\x1b"+"C2":"")+N(Math.Abs(30-rel),4)+"\x1b"+"C0",168,y);if((f&32)!=0)Text(expected,r,"* ",328,y);if((f&16)!=0)Text(expected,r,"* ",368,y);}
   view.Draw(canvas,ds,country,Ascii);for(int i=0;i<canvas.Length;i++){if(canvas[i]!=expected[i])throw new Exception("D18E raster "+v+"/"+i);pixels++;}for(int i=0;i<ds.Length;i++)if(ds[i]!=before[i])throw new Exception("display mutatedDS");
  }
  byte[] safe=new byte[307200];for(int i=0;i<safe.Length;i++)safe[i]=13;bool refused=false;try{view.Draw(safe,new byte[65536],0,delegate(byte ch){return null;});}catch(NotSupportedException){refused=true;}if(!refused)throw new Exception("missingASCII accepted");foreach(byte b in safe)if(b!=13)throw new Exception("nonatomic missingASCII");
  Console.WriteLine("PASS D18E "+pixels+" independent palettepixels/256affinities+relations+flags/all6countries/signedstrength/PAT+ESCcolors/sourcephysicalY40/16777216DSbytes unchanged/atomicmissingASCII; synthetic ASCII fixture ONLY not Player");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.CountryInformationOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-country-information.bytes'))
