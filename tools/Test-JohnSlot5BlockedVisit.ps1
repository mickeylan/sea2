$ErrorActionPreference='Stop'
$oracle=@'
public static class Slot5Oracle {
 static void C(bool x,string why){if(!x)throw new Exception(why);}
 static void P(byte[] s,int p,int v){s[p]=(byte)v;s[p+1]=(byte)(v>>8);}
 static void Tile(byte[] c,byte[] ui,int at,int x,int y,int width,int height){for(int yy=0;yy<height;yy++)for(int xx=0;xx<width;xx++){byte v=0;for(int bit=0;bit<4;bit++)if((ui[at+4*(yy%8)+bit]&(128>>(xx%8)))!=0)v|=(byte)(1<<bit);c[(y+yy)*640+x+xx]=v;}}
 public static int Run(byte[] bank,byte[] ui,byte[] trade){
  byte[] s=new byte[65536];s[0xca4]=64;s[0xcd6]=43;P(s,0xc2ce,0x12b6);s[0x532]=21;s[0x533]=4;s[0x534]=16;s[0x12da]=1;P(s,0x12dc,21);s[0x1267]=7;P(s,0xcba,65535);
  byte[] original=new byte[307200];for(int i=0;i<original.Length;i++)original[i]=(byte)(i%16);
  var v=new JohnSlot5BlockedVisit(bank,ui,trade,s,28);byte[] got=v.State(),expected=(byte[])s.Clone();
  P(expected,0xcba,0);expected[0x535]=28;P(expected,0xde6,0);P(expected,0xd7a,0x12b5);P(expected,0xd7c,0);P(expected,0xd7e,0x1267);P(expected,0xda2,7);P(expected,0xd5c,0);expected[0xb876]=5;expected[0xb87a]=0xc7;
  // Independent literal: ((21*4*22)+16+28)*256 = 484352 = 0x76400.
  expected[0xb890]=0;expected[0xb891]=0x64;expected[0xb892]=7;expected[0xb893]=0;
  for(int i=0;i<65536;i++)C(got[i]==expected[i],"exact source semantic DS "+i);
  got[0xcd6]=0;C(v.State()[0xcd6]==43&&s[0xcba]==255,"retained/getter clones");
  byte[] actual=(byte[])original.Clone();v.Draw(actual,"\u7ea6\u7ff0");C(v.Waiting&&v.ScriptReturn==1,"one real wait before F8");
  // Independent serialized GRAPH/PAT and tile raster for the complete new frame.
  byte[] raster=(byte[])original.Clone();new JohnTradeScreen(trade,ui).DrawFacility(raster);
  for(int y=0;y<112;y++)Array.Copy(bank,8+136*y,raster,(56+y)*640+104,136);
  Tile(raster,ui,0x2c20,240,48,8,8);Tile(raster,ui,0x2ca0,248,48,224,8);Tile(raster,ui,0x2c40,472,48,8,8);
  Tile(raster,ui,0x2cc0,240,56,8,112);Tile(raster,ui,0x2ce0,472,56,8,112);
  for(int y=56;y<168;y++)for(int x=248;x<472;x++)raster[y*640+x]=7;
  Tile(raster,ui,0x2c60,240,168,8,8);Tile(raster,ui,0x2d00,248,168,224,8);Tile(raster,ui,0x2c80,472,168,8,8);
  int at=8+15232,n=bank[at]|bank[at+1]<<8;at+=2;byte[] raw=new byte[n];Array.Copy(bank,at,raw,0,n);at+=n;int count=bank[at]|bank[at+1]<<8;at+=2;var glyph=new Dictionary<int,byte[]>();
  for(int k=0;k<count;k++){int code=bank[at]|bank[at+1]<<8;at+=2;byte[] b=new byte[28];Array.Copy(bank,at,b,0,28);at+=28;glyph.Add(code,b);}C(at==bank.Length&&raw[0]==36&&raw[1]==110,"source $n not MESSAGE percent-s");
  var codes=new System.Collections.Generic.List<int>();codes.Add(0x99fb);codes.Add(0xa994);for(int k=2;k<raw.Length-1;k+=2)codes.Add(256*raw[k]+raw[k+1]);
  for(int k=0;k<codes.Count;k++)for(int bit=0;bit<224;bit++){int x=256+16*(k%13)+bit%16,y=56+24*(k/13)+bit/16;raster[y*640+x]=(byte)((glyph[codes[k]][bit/8]&(128>>(bit%8)))==0?7:0);}
  for(int i=0;i<307200;i++)C(actual[i]==raster[i],"full slot5 raster "+i);
  C(!v.Complete(actual,32)&&v.Waiting,"Space not generic advance");C(v.Complete(actual,27)&&!v.Waiting&&v.ScriptReturn==0&&!v.Complete(actual,13),"C7 then F8 blocks handler/no replay");
  expected[0xb87a]=0xf2;got=v.State();for(int i=0;i<65536;i++)C(got[i]==expected[i],"final DS "+i);for(int i=0;i<307200;i++)C(actual[i]==original[i],"full city underlay restore");
  for(int t=0;t<256;t++){bool ok=false;try{new JohnSlot5BlockedVisit(bank,ui,trade,s,(byte)t);ok=true;}catch(NotSupportedException){}C(ok==(t>=12&&t<60),"slot5 actual unsigned hours");}
  foreach(int p in new[]{0xd62,0xcd4,0xd5e,0xcae}){byte[] bad=(byte[])s.Clone();bad[p]=1;bool refused=false;try{new JohnSlot5BlockedVisit(bank,ui,trade,bad,28);}catch(NotSupportedException){refused=true;}C(refused,"alternate retained path must refuse "+p);}
  foreach(int birth in new[]{-32768,-1,0,32767})foreach(int age in new[]{0,255}){byte[] edge=(byte[])s.Clone();P(edge,0x12dc,birth);edge[0x12da]=(byte)age;edge[0x532]=255;edge[0x533]=255;edge[0x534]=255;byte[] e=new JohnSlot5BlockedVisit(bank,ui,trade,edge,59).State();uint seed=unchecked((uint)((65025L*(birth+age)+314L)*256L));for(int i=0;i<4;i++)C(e[0xb890+i]==(byte)(seed>>(8*i)),"signed actor/unsigned date seed edge");}
  byte[] broken=(byte[])bank.Clone();broken[100]^=1;bool corrupt=false;try{new JohnSlot5BlockedVisit(broken,ui,trade,s,28);}catch(System.IO.InvalidDataException){corrupt=true;}C(corrupt,"source corruption");
  return 745472;
 }
}
'@
$source="using System;using System.IO;using System.Globalization;using System.Collections.Generic;using System.Security.Cryptography;using Sea2.Prototype;`n"
foreach($name in @('JohnFirstStoryWindow','JohnTradeScreen','JohnSlot5BlockedVisit')){$s=[IO.File]::ReadAllText("Assets/Scripts/$name.cs");$source+=$s.Substring($s.IndexOf('namespace '))+"`n"}
Add-Type -TypeDefinition ($source+$oracle) -ErrorAction Stop
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-slot5-blocked.bytes')
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$trade=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-trade-screen.bytes')
$n=[Slot5Oracle]::Run($b,$ui,$trade)
Write-Output "PASS slot5 source public AD10-clear/John58/C7/F8return0; 2x65536DS+2x307200pixels; 256hours/8seededges/alternate+corrupt refusal/clones; semantic adapter NOT heap/window-stack equivalence"
