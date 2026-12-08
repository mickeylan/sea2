$ErrorActionPreference='Stop'
$oracle=@'
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Sea2.Prototype;
public static class SaleCargoOracle {
 static int n;static Dictionary<int,byte[]> texts=new Dictionary<int,byte[]>(),font=new Dictionary<int,byte[]>();static byte[] picture,title;
 static byte[] Glyph(int ch){var g=new byte[8];for(int i=0;i<8;i++)g[i]=(byte)(ch*7+i*19);return g;} // TEST ONLY, not production font.
 static void Text(byte[] c,byte[] b,int x,int y){int fg=0;for(int k=0;k<b.Length;){int v=b[k++];if(v==27){if(b[k++]!=67)throw new Exception("control");fg=b[k++]-48;continue;}int width=v<128?8:16;byte[] g=v<128?Glyph(v):font[(v<<8)|b[k++]];for(int row=0;row<(v<128?16:14);row++)for(int col=0;col<width;col++){int bit=v<128?g[row/2]>>(7-col):g[2*row+col/8]>>(7-col%8);c[(y+row)*640+x+col]=(byte)((bit&1)!=0?fg:7);}x+=width;}}
 static void Same(byte[] a,byte[] b){for(int i=0;i<a.Length;i++){n++;if(a[i]!=b[i])throw new Exception("pixel "+i+" actual "+a[i]+" expected "+b[i]);}}
 public static int Run(byte[] grid,byte[] sale){
  using(var r=new BinaryReader(new MemoryStream(grid))){r.ReadBytes(8);picture=r.ReadBytes(368*152);int count=r.ReadUInt16();for(int i=0;i<count;i++){int id=r.ReadUInt16();texts[id]=r.ReadBytes(r.ReadUInt16());}count=r.ReadUInt16();for(int i=0;i<count;i++)font[r.ReadUInt16()]=r.ReadBytes(28);}
  using(var r=new BinaryReader(new MemoryStream(sale))){r.ReadBytes(8);int a=r.ReadUInt16(),b=r.ReadUInt16();title=r.ReadBytes(a);r.ReadBytes(b);int count=r.ReadUInt16();for(int i=0;i<count;i++)font[r.ReadUInt16()]=r.ReadBytes(28);}
  var view=new JohnSaleCargoScreen(grid,sale);int[] goods={11,16,12,44,25};
  for(int mask=1;mask<32;mask++){
   var ds=new byte[65536];int d=0x52d4;for(int i=0;i<5;i++)ds[d+22+i]=255;ds[0x6a9a]=16;
   // All printed price columns zero: independent of production price routine.
   for(int i=0;i<5;i++)if((mask&(1<<i))!=0){ds[d+22+i]=(byte)goods[i];int qty=i==4?65535:7+13*i;ds[d+12+2*i]=(byte)qty;ds[d+13+2*i]=(byte)(qty>>8);}
   var slots=new List<int>();for(int i=0;i<5;i++)if((mask&(1<<i))!=0)slots.Add(i);
   for(int selection=0;selection<slots.Count;selection++){
    byte[] actual=new byte[307200];for(int i=0;i<actual.Length;i++)actual[i]=(byte)((i*13+1)&15);byte[] expected=(byte[])actual.Clone();
    // Original400-line coordinates translated by the existing 40-line logical border.
    const int border=40;
    for(int y=0;y<152;y++)for(int x=0;x<368;x++)expected[(border+136+y)*640+104+x]=picture[y*368+x];Text(expected,title,200,border+144);
    for(int row=0;row<slots.Count;row++){int slot=slots[row];byte[] name=texts[goods[slot]];var raw=new List<byte>();for(int p=name.Length;p<10;p++)raw.Add(32);raw.AddRange(name);string qty=(slot==4?-1:7+13*slot).ToString(System.Globalization.CultureInfo.InvariantCulture);raw.AddRange(System.Text.Encoding.ASCII.GetBytes("   "+qty.PadLeft(5)+" "+"0".PadLeft(5)));Text(expected,raw.ToArray(),184,border+160+24*row);}
    for(int y=border+160+24*selection;y<border+176+24*selection;y++)for(int x=184;x<376;x++)expected[y*640+x]^=7;
    view.Draw(actual,ds,0,selection,Glyph);Same(actual,expected);
   }
  }
  {var ds=new byte[65536];for(int i=0;i<5;i++)ds[0x52d4+22+i]=255;ds[0x52d4+22]=1;var c=new byte[307200];byte[] before=(byte[])c.Clone();bool refused=false;try{view.Draw(c,ds,0,0,Glyph);}catch(NotSupportedException){refused=true;}if(!refused)throw new Exception("unknown goods must refuse");Same(c,before);}
  return n;
 }
}
'@
$names=@('JohnPostedPurchase','JohnCargoSale','JohnSaleCargoScreen')
$source=($names|ForEach-Object {[IO.File]::ReadAllText("Assets/Scripts/$_.cs").Replace('using System;','').Replace('using System.Collections.Generic;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')})-join "`n"
Add-Type -TypeDefinition ($oracle+"`n"+$source)
$count=[SaleCargoOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-goods-grid.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-sale-text.bytes'))
if($count-ne24883200){throw "Unexpected comparison count $count"}
Write-Output "PASS SaleCargoScreen $count palettepixels/31cargo-masks*all80selections/GRAPH22source104136/title200144+logicalTop40/24step/mappedslots/signedqty/independentPATraster/XOR7/unknown-goods-refuse-beforeVRAM; synthetic ASCII TEST ONLY; NOT source4684 input or normalPlayer"
