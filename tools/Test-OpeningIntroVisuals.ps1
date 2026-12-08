$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source='using System;using System.Collections.Generic;using System.IO;using System.Security.Cryptography;'
foreach($file in @('OpeningPollSidecar','OpeningPollCursor','OpeningSkipSession','OriginalOpeningSkipCleanup','OriginalOpeningLogo','OpeningIntroVisuals','OpeningCb1Visuals','OpeningScrollOrder','OpeningCb1TailOrder','OpeningCb2Visuals','OriginalOpeningEraScroll','OpeningTextBank','OpeningGlyphCanvas','OpeningPlanarBuffer','OriginalOpeningReveal','OpeningPictureBank')) {
 $source+=(Get-Content -Raw ("Assets/Scripts/$file.cs")).Replace('using System;','').Replace('using System.Collections.Generic;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')
}
$harness=@'
public static class IntroVisualChecks
{
 static int checks;
 static void Check(bool value) {checks++;if(!value)throw new Exception("Intro router assertion "+checks);}
 static string Hash(byte[] bytes) {using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes));}
 static void Reject(Action action) {bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Check(rejected);}
 public static int Run(byte[] bytes,byte[] bankBytes,byte[] fontBytes,byte[] ending)
 {
  var trace=new Sea2.Prototype.OpeningPollSidecar(bytes);
  var bank=new Sea2.Prototype.OpeningPictureBank(bankBytes);var fonts=new Sea2.Prototype.OpeningTextBank(fontBytes);
  byte[] initial=new byte[307200];for(int n=0;n<initial.Length;n++)initial[n]=(byte)(n%16);
  var combined=new Sea2.Prototype.OpeningIntroVisuals(trace,bank,fonts,initial,ending);
  var first=new Sea2.Prototype.OpeningCb1Visuals(trace,bank,initial,ending);
  Sea2.Prototype.OpeningCb2Visuals second=null;
  int boundaries=0;
  for(int i=0;i<trace.RecordCount;i++)
  {
   var r=trace.GetRecord(i);
   if(r.Kind=="request" && r.Site==0x6081)
   {
    Check(!combined.EraStarted && r.Irq==8319);
    second=new Sea2.Prototype.OpeningCb2Visuals(trace,bank,fonts,first.CopyRaw());boundaries++;
   }
   if(second==null)first.Visit(r);else second.Visit(r);
   combined.Visit(r);
   // Compare full buffers at every actual operation boundary and at all polls,
   // using separately composed, previously tested visitors as oracle.
   if(r.Kind=="helper-entry" || r.Kind=="palette-step" || r.Kind=="poll-interval-begin" || r.Kind=="callback-return")
   {
    Check(Hash(combined.CopyRaw())==Hash(second==null?first.CopyRaw():second.CopyRaw()));
    byte[] palette=combined.CopyPalette(),expected=second==null?first.CopyPalette():second.CopyPalette();
    for(int n=0;n<48;n++)Check(palette[n]==expected[n]);
   }
  }
  Check(boundaries==1 && combined.EraStarted && combined.SupportedFlowComplete);
  // cb1's last real poll END is8314;8314..8319 is a non-input
  // unchanged-palette wait, so8319 has only cb2's first poll, not two.
  Check(trace.FindPollsAtIrq(8319).Length==1);
  Check(trace.FindPollsAtIrq(8315).Length==0);
  int candidates=0;
  foreach(int inputIrq in new int[]{8314,8319})
  foreach(var selected in trace.FindPollsAtIrq(inputIrq))
  {
   var session=new Sea2.Prototype.OpeningSkipSession(trace);
   var view=new Sea2.Prototype.OpeningIntroVisuals(trace,bank,fonts,initial,ending);
   session.AdvanceTo(8319,view.Visit,s=>s.BeginOrder==selected.BeginOrder && s.Irq==inputIrq?(int?)13:null,c=>{});
   Check(session.Skipping && session.AcceptedPoll.BeginOrder==selected.BeginOrder);
   bool isCb2=selected.Interval.Begin.RootCallSite==0x60b7;
   Check(view.EraStarted==isCb2);
   Check(!view.SupportedFlowComplete);
   string frozen=Hash(view.CopyRaw());
   session.AdvanceTo(50000,view.Visit,s=>{throw new Exception("input after skip");},c=>{});
   Check(Hash(view.CopyRaw())==frozen && session.ForegroundComplete && view.EraStarted==isCb2);
   candidates++;
  }
  Check(candidates==2);
  var invalid=new Sea2.Prototype.OpeningIntroVisuals(trace,bank,fonts,initial,ending);
  Reject(()=>invalid.Visit(trace.GetRecord(1))); // omitted record
  invalid.Visit(trace.GetRecord(0));
  Reject(()=>invalid.Visit(trace.GetRecord(0))); // replay
  var other=new Sea2.Prototype.OpeningPollSidecar(bytes);
  Reject(()=>invalid.Visit(other.GetRecord(1))); // substituted provenance
  invalid.Visit(trace.GetRecord(1)); // failed attempts did not consume record
  byte[] copy=combined.CopyRaw();string final=Hash(copy);copy[0]^=15;Check(Hash(combined.CopyRaw())==final);
  return checks;
 }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$count=[IntroVisualChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-picture-bank.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-text.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-cb1-ending.bytes'))
Write-Output "PASS OpeningIntroVisuals: $count assertions; cb1->cb2 source-order/raw inheritance; last cb1 END8314 and first cb2 BEGIN8319; no replay/substituted records; NOT Player/OS/audio integration"
