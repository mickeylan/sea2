$ErrorActionPreference='Stop'
$reader=Get-Content Assets/Scripts/JohnFacility1Resources.cs -Raw
$screen=Get-Content Assets/Scripts/JohnFacility1MenuScreen.cs -Raw
$oracle=@'
namespace Sea2.Prototype {
public static class FacilityMenuOracle {
 public static int Run(JohnFacility1Resources r,byte[] ui) {
  int checks=0;
  for(int variant=0;variant<4;variant++) {
   int id=variant==0?15:variant==3?13:14;
   bool compressed=variant==2;
   byte[][] rows=r.MenuRows(id);if(compressed)rows=new byte[][]{rows[2],rows[3]};
   int n=rows.Length,max=0;foreach(byte[] row in rows)max=Math.Max(max,row.Length);
   int w=(max+4)*8,h=(n+1)*24;
   byte[] original=new byte[307200];for(int i=0;i<original.Length;i++)original[i]=(byte)((i*11+i/640)%16);
   for(int mask=0;mask<(1<<n);mask++) {
    var view=new JohnFacility1MenuScreen(ui,r);byte[] actual=(byte[])original.Clone();
    view.Open(actual,id,compressed,mask);
    if(view.RowCount!=n || view.Selection!=0 || view.DisabledMask!=mask)throw new Exception("row identity");
    // Source-correct physical+40 (sealed1FD9:756D/767C/7799/79C9); old104 oracle was wrong.
    // Construct source tiles directly in a separate oracle, then original PAT.
    byte[] expected=(byte[])original.Clone();
    for(int y=144;y<144+h;y++)for(int x=480;x<480+w;x++) {
     int dy=y-144,dx=x-480;int at=-1;
     if(dy<8)at=dx<8?0x2c20:dx>=w-8?0x2c40:0x2ca0;
     else if(dy>=h-8)at=dx<8?0x2c60:dx>=w-8?0x2c80:0x2d00;
     else if(dx<8 || dx>=w-8)at=dx<8?0x2cc0:0x2ce0;
     byte color=7;if(at>=0){color=0;for(int p=0;p<4;p++)if((ui[at+4*(dy%8)+p]&(128>>(dx%8)))!=0)color|=(byte)(1<<p);}
     expected[y*640+x]=color;
    }
    for(int yy=148;yy<148+h;yy++)for(int xx=480+w;xx<488+w;xx++)expected[yy*640+xx]=(byte)(((yy%2==0?0xaf:0x5f)&(128>>(xx%8)))!=0?15:0);
    for(int yy=144+h;yy<148+h;yy++)for(int xx=480;xx<480+w;xx++)expected[yy*640+xx]=(byte)(((xx<488?(yy%2==0?0xfa:0xf5):(yy%2==0?0xaa:0x55))&(128>>(xx%8)))!=0?15:0);
    for(int j=0;j<n;j++) {
     byte[] row=rows[j];int left=480+8*(2+(max-row.Length)/2);
     for(int k=0;k<row.Length;k++) {
      if(row[k]==32)continue;int at=k;byte[] glyph=r.Glyph(256*row[k]+row[++k]);
      for(int bit=0;bit<224;bit++){int y=bit/16,x=bit%16;expected[(160+24*j+y)*640+left+8*at+x]=(byte)((glyph[bit/8]&(128>>(bit%8)))!=0?0:7);}
     }
     if((mask&(1<<j))!=0)for(int yy=0;yy<16;yy++)for(int xx=0;xx<max*8;xx++)if((ui[0x280+yy]&(128>>(xx%8)))!=0)expected[(160+24*j+yy)*640+496+xx]=7;
    }
    for(int yy=160;yy<176;yy++)for(int xx=488;xx<488+8*(max+2);xx++)expected[yy*640+xx]^=7;
    for(int i=0;i<actual.Length;i++){if(actual[i]!=expected[i])throw new Exception("raster "+variant+"/"+mask+"/"+i);checks++;}
    int result;
    for(int row=0;row<n;row++) {
     if(view.Selection!=row)throw new Exception("source row renumbered");
     if((mask&(1<<row))!=0 && (view.Key(actual,13,out result)||!view.IsOpen))throw new Exception("disabled Enter");
     view.Key(actual,31,out result);
    }
    if(view.Selection!=0)throw new Exception("down wrap");
    view.Key(actual,30,out result);if(view.Selection!=n-1)throw new Exception("up wrap");
    view.Key(actual,28,out result);if(view.Selection!=n-1)throw new Exception("right moved vertical menu");
    if(!view.Key(actual,48,out result)||result!=255||view.IsOpen)throw new Exception("zero cancel");
    for(int i=0;i<actual.Length;i++){if(actual[i]!=original[i])throw new Exception("underlay "+i);checks++;}
   }
   for(int row=0;row<n;row++) {
    var view=new JohnFacility1MenuScreen(ui,r);byte[] actual=(byte[])original.Clone();view.Open(actual,id,compressed,0);int result;
    for(int k=0;k<row;k++)view.Key(actual,31,out result);
    if(!view.Key(actual,13,out result)||result!=row||view.IsOpen)throw new Exception("callback row mapping");
    for(int i=0;i<actual.Length;i++){if(actual[i]!=original[i])throw new Exception("Enter restore");checks++;}
   }
  }
  // Pointer compatibility adapter: every menu variant and every disabled mask,
  // exclusive edges, row gaps, callback identity and exact underlay restoration.
  int pointerCases=0;
  for(int variant=0;variant<4;variant++) {
   int id=variant==0?15:variant==3?13:14;bool compressed=variant==2;
   byte[][] rows=r.MenuRows(id);if(compressed)rows=new byte[][]{rows[2],rows[3]};
   int max=0;foreach(byte[] row in rows)max=Math.Max(max,row.Length);
   for(int mask=0;mask<(1<<rows.Length);mask++)for(int row=0;row<rows.Length;row++) {
    byte[] original=new byte[307200];for(int i=0;i<original.Length;i++)original[i]=(byte)(i%16);
    byte[] actual=(byte[])original.Clone();var view=new JohnFacility1MenuScreen(ui,r);view.Open(actual,id,compressed,mask);
    byte[] before=(byte[])actual.Clone();int result;
    int[,] outside=new int[,]{{487,160+24*row},{488+8*(max+2),160+24*row},{488,159},{488,160+24*rows.Length},{488,176+24*row},{488,183+24*row}};
    for(int j=0;j<outside.GetLength(0);j++) {
     if(view.Click(actual,outside[j,0],outside[j,1],out result)||result!=-1||view.Selection!=0||!view.IsOpen)throw new Exception("outside click changed owner");
     for(int i=0;i<actual.Length;i++)if(actual[i]!=before[i])throw new Exception("outside click changed pixels");
    }
    // Alternate both inclusive left/top and last inside right/bottom pixels.
    int x=(row%2==0)?488:487+8*(max+2),y=160+24*row+(row%2==0?0:15);
    if(!view.Click(actual,x,y,out result))throw new Exception("inside click refused");
    if((mask&(1<<row))!=0) {
     if(result!=-1||!view.IsOpen||view.Selection!=row)throw new Exception("disabled click submitted");
     // Independent XOR oracle: exactly old row deselected and target selected.
     for(int yy=0;yy<480;yy++)for(int xx=0;xx<640;xx++) {
      byte expected=before[yy*640+xx];
      if(xx>=488 && xx<488+8*(max+2)) {
       if(yy>=160 && yy<176)expected^=7;
       if(yy>=160+24*row && yy<176+24*row)expected^=7;
      }
      if(actual[yy*640+xx]!=expected)throw new Exception("disabled click selection raster");
     }
     view.Key(actual,27,out result);
    } else if(result!=row||view.IsOpen)throw new Exception("click callback mapping");
    for(int i=0;i<actual.Length;i++)if(actual[i]!=original[i])throw new Exception("pointer restore");
    if(view.Click(actual,x,y,out result)||result!=-1)throw new Exception("closed pointer submitted twice");
    pointerCases++;
   }
  }
  if(pointerCases!=480)throw new Exception("pointer case count "+pointerCases);
  return checks;
 }
}
}
'@
# Keep all types in one assembly; hoist the two files' using directives.
$imports="using System; using System.IO; using System.Collections.Generic; using System.Security.Cryptography;`n"
$reader=$reader.Substring($reader.IndexOf('namespace '))
$screen=$screen.Substring($screen.IndexOf('namespace '))
Add-Type -TypeDefinition ($imports+$reader+"`n"+$screen+"`n"+$oracle) -ErrorAction Stop
$r=[Sea2.Prototype.JohnFacility1Resources]::new([IO.File]::ReadAllBytes('Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes'))
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$count=[Sea2.Prototype.FacilityMenuOracle]::Run($r,$ui)
if($count-ne61132800){throw "Unexpected comparison count $count"}
Write-Output "PASS facility1 MENU0F/0E4/0Ecompressed2/0D: $count source-palette pixels; all92 disabled masks keep rows, blockedEnter, wrap, Enter/0 exact restore; 480 pointer mask-row cases/borders/gaps/disabled visible selection/no callback/double-submit refusal/full restore; modern pointer component NOT DOS poll or OS input certification"
