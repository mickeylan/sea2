$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source='using System;using System.Collections.Generic;using System.IO;using System.Security.Cryptography;'
foreach($file in @('OpeningPollSidecar','OpeningPollCursor','OpeningSkipSession','OriginalOpeningSkipCleanup','OriginalOpeningLogo','OpeningScrollOrder','OpeningCb1TailOrder','OpeningCb1Visuals','OriginalOpeningEraScroll','OpeningPictureBank')) {
    $source+=(Get-Content -Raw ("Assets/Scripts/$file.cs")).Replace('using System;','').Replace('using System.Collections.Generic;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')
}
$harness=@'
public static class Cb1VisualChecks
{
    static int checks;
    static void Check(bool value) { checks++;if(!value)throw new Exception("cb1 visual assertion "+checks); }
    static string Hash(byte[] bytes) {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    public static int Run(byte[] bytes,byte[] bankBytes,byte[] ending,string[] sourceHashes)
    {
        var trace=new Sea2.Prototype.OpeningPollSidecar(bytes);var bank=new Sea2.Prototype.OpeningPictureBank(bankBytes);
        var model=new Sea2.Prototype.OriginalOpeningEraScroll(bank);
        var scroll=new Sea2.Prototype.OpeningScrollOrder(trace);var tail=new Sea2.Prototype.OpeningCb1TailOrder(trace);
        byte[] initial=new byte[307200];var visual=new Sea2.Prototype.OpeningCb1Visuals(trace,bank,initial,ending);
        initial[0]=15;Check(visual.CopyRaw()[0]==0);
        int frame=0;string finalHash=null;
        for(int i=0;i<trace.RecordCount;i++)
        {
            var r=trace.GetRecord(i);visual.Visit(r);
            if(r.Kind=="helper-entry" && r.Site==0x5861)Check(Hash(visual.CopyRaw())==sourceHashes[0]);
            if(frame<106 && r.Order==scroll.GetFence(frame).Order)
            {Check(Hash(visual.CopyRaw())==sourceHashes[frame+1]);frame++;}
            if(r.Kind=="callback-return" && r.Site==0x5cf2)finalHash=Hash(visual.CopyRaw());
        }
        Check(frame==106 && finalHash!=null && Hash(visual.CopyRaw())==finalHash);
        // End-to-end source cursor -> session -> actual raw renderer. The old
        // IRQ-only renderer would wrongly commit frame0 for first two4245 polls.
        foreach(int irq in new int[]{4245,6959,7369,7905,7939,8294})
        foreach(var chosen in trace.FindPollsAtIrq(irq))
        {
            var session=new Sea2.Prototype.OpeningSkipSession(trace);
            var view=new Sea2.Prototype.OpeningCb1Visuals(trace,bank,new byte[307200],ending);
            session.AdvanceTo(irq,view.Visit,s=>s.BeginOrder==chosen.BeginOrder && s.Irq==irq?(int?)13:null,c=>{});
            Check(session.Skipping && session.AcceptedPoll.BeginOrder==chosen.BeginOrder);
            byte[] expected=new byte[307200];model.DrawInitial(expected);
            for(int f=0;f<106;f++)if(scroll.PrecedesAcceptedPoll(f,chosen))model.DrawFrame(expected,f);
            for(int n=0;n<tail.Count;n++)if(tail.GetStep(n).Precedes(chosen))tail.GetStep(n).Draw(model,expected,ending);
            Check(Hash(view.CopyRaw())==Hash(expected));
            byte[] palette=view.CopyPalette(),sourcePalette=chosen.CopyPalette();
            for(int n=0;n<48;n++)Check(palette[n]==sourcePalette[n]);
            string stopped=Hash(view.CopyRaw());session.AdvanceTo(50000,view.Visit,s=>{throw new Exception("Input after acceptance");},c=>{});
            Check(Hash(view.CopyRaw())==stopped && session.ForegroundComplete);
            foreach(byte value in session.CopyCleanupPalette())Check(value==0);
            byte[] copy=view.CopyRaw();copy[0]^=15;Check(Hash(view.CopyRaw())==stopped);
        }
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$events=(Get-Content -Raw Builds/OriginalUiEvidence/opening-era-scroll.json|ConvertFrom-Json).events
[string[]]$hashes=@($events|ForEach-Object {$_.rawSha256})
$count=[Cb1VisualChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-picture-bank.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-cb1-ending.bytes'),$hashes)
Write-Output "PASS OpeningCb1Visuals: $count assertions; 107 full-buffer source hashes; ordered session/raw-render interruption/cleanup; NOT actual OS input or audio bridge"
