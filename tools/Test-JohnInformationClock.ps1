$ErrorActionPreference='Stop'
# Compile sources and oracle together; in-memory Add-Type assemblies have no Location.
$source=(Get-Content Assets/Scripts/JohnInformationAsciiFallback.cs -Raw)+"`n"+(Get-Content Assets/Scripts/JohnInformationClock.cs -Raw)
$source="using System; using System.IO; using System.Security.Cryptography; using System.Globalization; using Sea2.Prototype;`n"+($source-replace '(?m)^using[^\r\n]+','')
$test=@'
public static class InformationClockCheck {
 public static long Run(byte[] bank) {
  var font=new JohnInformationAsciiFallback(bank);long checks=0;
  for(int t=0;t<256;t++) {
   int h=1+((t+33)%36)/3,m=20*(t-3*(t/3));
   string text=String.Format(CultureInfo.InvariantCulture,"{0,2}:{1:00} {2}.M",h,m,t<36?'A':'P');
   if(JohnInformationClock.Text((byte)t)!=text)throw new Exception("Clock formula");
   var canvas=new byte[307200];for(int p=0;p<canvas.Length;p++)canvas[p]=(byte)(p%16);
   JohnInformationClock.Draw(canvas,(byte)t,font.Glyph);
   for(int p=0;p<canvas.Length;p++) {
    int x=p%640,y=p/640;byte expected=(byte)(p%16);
    if(x>=8 && x<80 && y>=184 && y<200) {
     int c=(x-8)/8,row=(y-184)>>1,bit=7-(x-8)%8;
     // Independent bank addressing, not renderer or loader glyph output.
     int at=-1;for(int g=0;g<17;g++)if(bank[9+9*g]==text[c])at=10+9*g;
     if(at<0)throw new Exception("Uncovered clock output");
     expected=(byte)(((bank[at+row]>>bit)&1)==0?7:0);
    }
    if(canvas[p]!=expected)throw new Exception("Clock pixel t="+t+" p="+p);checks++;
   }
  }
  var unchanged=new byte[307200];for(int p=0;p<unchanged.Length;p++)unchanged[p]=3;
  bool refused=false;try {JohnInformationClock.Draw(unchanged,24,delegate(int c){if(c==58)throw new NotSupportedException();return font.Glyph(c);});}catch(NotSupportedException){refused=true;}
  if(!refused)throw new Exception("Missing glyph not refused");foreach(byte p in unchanged){if(p!=3)throw new Exception("Partial render on refusal");checks++;}
  return checks;
 }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$test)
$count=[InformationClockCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/windows-information-ascii.bytes'))
Write-Output "PASS JohnInformationClock $count palettepixels/all256times/independent9columnformula+bankbits/sourceX8Y184/unsignedtimewithout72cap/nooutsidewrites/atomicglyphrefusal; WindowsDefault compatibility NOT ROM"
