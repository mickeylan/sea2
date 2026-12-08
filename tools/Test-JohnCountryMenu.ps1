$ErrorActionPreference='Stop'
$paths=@('Assets/Scripts/JohnFacility1Resources.cs','Assets/Scripts/JohnCountryInformationResources.cs','Assets/Scripts/JohnFacility1MenuScreen.cs')
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($p in $paths){$source += [regex]::Replace([IO.File]::ReadAllText($p),'(?m)^using [^;]+;\r?\n','')+"`n"}
$oracle=@'
namespace Sea2.Prototype {public static class CountryMenuOracle {
 public static void Run(byte[] ui,byte[] bank) {
  var r=new JohnCountryInformationResources(bank);var rows=r.CountryRows();int max=10,w=112,h=168;
  byte[] original=new byte[307200];for(int i=0;i<original.Length;i++)original[i]=(byte)((i*11+i/640)%16);
  var menu=new JohnFacility1MenuScreen(ui,delegate(int id){throw new Exception("MENU.DAT must not be queried");},r.Glyph);
  byte[] c=(byte[])original.Clone();menu.OpenCountryRows(c,rows);if(menu.RowCount!=6||menu.Selection!=0||menu.DisabledMask!=0)throw new Exception("six source rows");
  byte[] expected=(byte[])original.Clone();
  for(int y=144;y<144+h;y++)for(int x=480;x<480+w;x++) {
   int dy=y-144,dx=x-480,at=-1;
   if(dy<8)at=dx<8?0x2c20:dx>=w-8?0x2c40:0x2ca0;
   else if(dy>=h-8)at=dx<8?0x2c60:dx>=w-8?0x2c80:0x2d00;
   else if(dx<8||dx>=w-8)at=dx<8?0x2cc0:0x2ce0;
   byte col=7;if(at>=0){col=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)col|=(byte)(1<<p);}expected[y*640+x]=col;
  }
  for(int y=148;y<148+h;y++)for(int x=480+w;x<488+w;x++)expected[y*640+x]=(byte)(((y%2==0?0xaf:0x5f)&(128>>(x%8)))!=0?15:0);
  for(int y=144+h;y<148+h;y++)for(int x=480;x<480+w;x++)expected[y*640+x]=(byte)(((x<488?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))&(128>>(x%8)))!=0?15:0);
  for(int j=0;j<6;j++)for(int k=0;k<rows[j].Length;k++) {
   int at=k;byte[] g=r.Glyph(rows[j][k]*256+rows[j][++k]);int left=496+8*((max-rows[j].Length)/2)+8*at;
   for(int bit=0;bit<224;bit++)expected[(160+24*j+bit/16)*640+left+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);
  }
  for(int y=160;y<176;y++)for(int x=488;x<584;x++)expected[y*640+x]^=7;
  for(int i=0;i<c.Length;i++)if(c[i]!=expected[i])throw new Exception("source raster "+i);
  int row;for(int i=0;i<6;i++)if(!menu.Key(c,31,out row))throw new Exception("down");if(menu.Selection!=0)throw new Exception("wrap");
  menu.Key(c,30,out row);if(menu.Selection!=5)throw new Exception("reverse wrap");menu.Key(c,27,out row);if(row!=255||menu.IsOpen)throw new Exception("cancel");
  for(int i=0;i<c.Length;i++)if(c[i]!=original[i])throw new Exception("restore "+i);
  for(int j=0;j<6;j++) {menu.OpenCountryRows(c,r.CountryRows());if(!menu.Click(c,490,161+24*j,out row)||row!=j||menu.IsOpen)throw new Exception("country pointer index "+j);for(int i=0;i<c.Length;i++)if(c[i]!=original[i])throw new Exception("pointer restore");}
 }
}}
'@
Add-Type -TypeDefinition ($source+$oracle)
[Sea2.Prototype.CountryMenuOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-country-information.bytes'))
Write-Output 'PASS country B5CE6rows independent307200palette raster/6pointer sourceindices/wrap/Esc/7fullcanvas restores; MAIN0164 physical bank+40 includes pointer/restore, NOT country business Player acceptance'
