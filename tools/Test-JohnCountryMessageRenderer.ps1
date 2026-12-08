$ErrorActionPreference='Stop'
$paths=@('Assets/Scripts/JohnCountryInformationResources.cs','Assets/Scripts/JohnPostedQuote.cs','Assets/Scripts/JohnPostedQuoteCursor.cs','Assets/Scripts/JohnPostedQuoteScreen.cs')
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Text;`nusing System.Globalization;`n"
foreach($p in $paths){$source += [regex]::Replace([IO.File]::ReadAllText($p),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class CountryMessageRendererOracle {
 public static void Run(byte[] ui,byte[] bank){
  var r=new JohnCountryInformationResources(bank);var view=new JohnPostedQuoteScreen(ui);var c=new byte[307200];
  view.DrawPortText(c,r.Message(0xa2),r.Glyph,24,delegate(byte code){throw new Exception("A2 requires no ASCII");});
  if(view.LastPortCursor==null||view.LastPortCursor.XByte!=48||view.LastPortCursor.Y!=16||view.LastPortCursor.Cells.Length!=8)throw new Exception("A2 cursor");
  byte[] raw=r.Message(0xa2);int checkedBits=0;
  for(int j=0;j<8;j++){byte[] g=r.Glyph(raw[2*j]*256+raw[2*j+1]);for(int bit=0;bit<224;bit++){int at=(40+16+bit/16)*640+256+16*j+bit%16;byte expected=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);if(c[at]!=expected)throw new Exception("A2 PAT "+at);checkedBits++;}}
  if(checkedBits!=1792)throw new Exception("PAT coverage");
  byte[] prior=(byte[])c.Clone();bool refused=false;try{view.DrawPortText(c,r.Message(0xa2),delegate(int code){return null;},24,null);}catch(NotSupportedException){refused=true;}
  if(!refused)throw new Exception("missing glyph accepted");for(int i=0;i<c.Length;i++)if(c[i]!=prior[i])throw new Exception("partial failure wrote canvas");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.CountryMessageRendererOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-country-information.bytes'))
Write-Output 'PASS primitives-only renderer/no commodity bank/MSGA2 1792PATbits/exposed finalcursor48,16/missingPAT atomic307200bytes; physicalY=logicalY+40 per MAIN0164, NOT Player acceptance'
