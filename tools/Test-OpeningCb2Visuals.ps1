$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source='using System;using System.Collections.Generic;using System.IO;using System.Security.Cryptography;'
foreach($file in @('OpeningPollSidecar','OpeningPollCursor','OpeningSkipSession','OriginalOpeningSkipCleanup','OriginalOpeningLogo','OpeningCb2Visuals','OriginalOpeningEraPage','OpeningTextBank','OpeningGlyphCanvas','OpeningPlanarBuffer','OriginalOpeningReveal','OpeningPictureBank')) {
 $source+=(Get-Content -Raw ("Assets/Scripts/$file.cs")).Replace('using System;','').Replace('using System.Collections.Generic;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')
}
$harness=@'
public static class Cb2VisualChecks
{
 static int checks;
 static void Check(bool value) {checks++;if(!value)throw new Exception("cb2 assertion "+checks);}
 static string Hash(byte[] data) {using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data));}
 public static int Run(byte[] bytes,byte[] bankBytes,byte[] fontBytes,byte[] timeline)
 {
  var trace=new Sea2.Prototype.OpeningPollSidecar(bytes);
  var bank=new Sea2.Prototype.OpeningPictureBank(bankBytes);
  var fonts=new Sea2.Prototype.OpeningTextBank(fontBytes);
  byte[] initial=new byte[307200];for(int n=0;n<initial.Length;n++)initial[n]=(byte)(n%16);
  var view=new Sea2.Prototype.OpeningCb2Visuals(trace,bank,fonts,initial);
  var reference=new Sea2.Prototype.OriginalOpeningEraPage(bank,fonts,timeline);
  byte[] expected=(byte[])initial.Clone();int order=0;string previous=null;int fullBuffers=0;
  // All records at each IRQ must converge to the existing independently source-
  // authenticated timeline. Full-buffer hashes, not screenshots or pixel masks.
  for(int irq=0;irq<=15000;irq++)
  {
   while(order<trace.RecordCount && trace.GetRecord(order).Irq<=irq)view.Visit(trace.GetRecord(order++));
   if(irq>=8319 && irq<=14972)
   {
    reference.Advance(expected,irq-8319);
    string hash=Hash(view.CopyRaw());Check(hash==Hash(expected));fullBuffers++;
    byte[] actual=view.CopyPalette();for(int n=0;n<48;n++)Check(actual[n]==reference.Palette[n]);
    previous=hash;
   }
  }
  Check(fullBuffers==6654 && Hash(view.CopyRaw())==previous);
  int interruptions=0;
  // Every cb2 helper BEGIN and END: session stops record visitation before END,
  // then cleanup must leave the accepted raw buffer untouched.
  for(int i=0;i<trace.PollCount;i++)
  {
   var p=trace.GetPoll(i);if(p.Begin.Order<trace.RecordCount && (p.Begin.Irq<8319 || p.Begin.Irq>=14972))continue;
   // Exclude final cb1 fade END sharing the cb2 entry IRQ.
   if(p.Begin.RootCallSite==0x5ced)continue;
   foreach(int irq in new int[]{p.Begin.Irq,p.End.Irq})
   {
    var s=trace.LocatePoll(p.Begin.Order,irq);
    var session=new Sea2.Prototype.OpeningSkipSession(trace);
    var stopped=new Sea2.Prototype.OpeningCb2Visuals(trace,bank,fonts,initial);
    int last=-1;
    session.AdvanceTo(irq,r=>{stopped.Visit(r);last=r.Order;},snap=>snap.BeginOrder==s.BeginOrder && snap.Irq==irq?(int?)13:null,c=>{});
    Check(session.Skipping && last<p.End.Order && session.AcceptedPoll.BeginOrder==s.BeginOrder);
    byte[] palette=stopped.CopyPalette(),atPoll=s.CopyPalette();for(int n=0;n<48;n++)Check(palette[n]==atPoll[n]);
    string hash=Hash(stopped.CopyRaw());
    session.AdvanceTo(50000,stopped.Visit,snap=>{throw new Exception("Input after skip");},c=>{});
    Check(Hash(stopped.CopyRaw())==hash && session.ForegroundComplete);
    foreach(byte value in session.CopyCleanupPalette())Check(value==0);
    interruptions++;
   }
  }
  Check(interruptions>200);
  Console.WriteLine("cb2 coverage: "+fullBuffers+" full raw buffers / "+interruptions+" endpoint interruptions");
  return checks;
 }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$count=[Cb2VisualChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-picture-bank.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-text.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-era-page-timeline.bytes'))
Write-Output "PASS OpeningCb2Visuals: $count assertions; ordered raw/palette timeline and session cleanup; NOT OS input or audio integration"
