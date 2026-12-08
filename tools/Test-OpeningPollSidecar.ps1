$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source=Get-Content -Raw (Join-Path $root 'Assets/Scripts/OpeningPollSidecar.cs')
$cleanup=(Get-Content -Raw (Join-Path $root 'Assets/Scripts/OriginalOpeningSkipCleanup.cs')).Replace('using System;','').Replace('using System.Collections.Generic;','')
$logo=(Get-Content -Raw (Join-Path $root 'Assets/Scripts/OriginalOpeningLogo.cs')).Replace('using System;','')
$harness=@'
public static class PollSidecarChecks
{
    private static int checks;
    private static void Check(bool value) { checks++; if(!value)throw new System.Exception("Poll sidecar assertion "+checks); }
    private static void Reject(System.Action action) { bool failed=false;try{action();}catch(System.ArgumentException){failed=true;}Check(failed); }
    public static int Run(byte[] bytes)
    {
        var map=new Sea2.Prototype.OpeningPollSidecar(bytes);
        Check(map.RecordCount==11069 && map.PollCount==1768 && map.ForegroundEndIrq==48921);
        int escape=0,enter=0,zero=0,ticks=0;
        for(int i=0;i<map.PollCount;i++)
        {
            var p=map.GetPoll(i);int f1=p.Begin.F1,phase=p.Begin.Phase;
            bool esc=p.Begin.Helper==0x51d5;
            if(esc)escape++;else enter++;
            if(p.Begin.Irq==p.End.Irq)zero++;
            for(int irq=p.Begin.Irq;irq<=p.End.Irq;irq++)
            {
                var s=map.LocatePoll(p.Begin.Order,irq);
                Check(s.F1==f1 && s.Phase==phase && s.Helper==p.Begin.Helper && s.Irq==irq);
                var all=map.FindPollsAtIrq(irq);int matches=0,last=-1;
                foreach(var candidate in all)
                {Check(candidate.BeginOrder>last);last=candidate.BeginOrder;if(candidate.BeginOrder==p.Begin.Order)matches++;}
                Check(matches==1);
                ticks++;
                if(irq<p.End.Irq){phase+=53;if(phase>=256){phase-=256;if(f1>0)f1--;}}
            }
            Check(p.Begin.AcceptsNormalizedAl(27)==esc && p.Begin.AcceptsNormalizedAl(13)==!esc && p.Begin.AcceptsNormalizedAl(32)==!esc);
            for(int al=0;al<256;al++)Check(p.Begin.AcceptsNormalizedAl(al)==(esc?al==27:al==13||al==32));
            var first=map.LocatePoll(p.Begin.Order,p.Begin.Irq);
            // Source51fa (Escape) and5121 (Enter/Space) both invoke50e4.
            var model=new Sea2.Prototype.OriginalOpeningSkipCleanup(first.Helper,esc?27:13,first.Irq,first.F1,first.Phase,first.CopyPalette());
            Check(model.StartIrq==p.Begin.Irq && model.ForegroundEndIrq>=p.Begin.Irq);
            byte[] palette=first.CopyPalette();byte old=palette[0];palette[0]=255;
            Check(first.CopyPalette()[0]==old && p.Begin.CopyPalette()[0]==old);
            Reject(()=>map.LocatePoll(p.Begin.Order,p.Begin.Irq-1));
            Reject(()=>map.LocatePoll(p.Begin.Order,p.End.Irq+1));
        }
        Check(escape==51 && enter==1717 && zero>0 && ticks>30000);
        for(int irq=0;irq<=48922;irq++)
        {
            var records=map.FindRecordsAtIrq(irq);int order=-1;
            foreach(var r in records){Check(r.Irq==irq && r.Order>order);order=r.Order;}
            // Independent linear membership scan, not the reader's binary search.
            int expected=0;for(int i=0;i<map.PollCount;i++){var p=map.GetPoll(i);if(p.Begin.Irq<=irq && irq<=p.End.Irq)expected++;}
            Check(map.FindPollsAtIrq(irq).Length==expected);
        }
        // Final poll's zero-test is before same-IRQ fade request: retain its END at48536.
        var boundary=map.FindPollsAtIrq(48536);
        Check(boundary.Length==1 && boundary[0].BeginOrder==10950 && boundary[0].F1==0);
        Check(map.FindPollsAtIrq(48537).Length==0 && map.FindPollsAtIrq(48921).Length==0);
        Check(map.FindPollsAtIrq(4245).Length==3); // preceding end, zero-length helper, next begin
        Reject(()=>map.GetRecord(-1));Reject(()=>map.GetRecord(11069));
        Reject(()=>map.GetPoll(-1));Reject(()=>map.GetPoll(1768));
        Reject(()=>map.LocatePoll(0,0));Reject(()=>map.FindPollsAtIrq(-1));Reject(()=>map.FindRecordsAtIrq(-1));
        Reject(()=>map.GetPoll(0).Begin.AcceptsNormalizedAl(256));
        Reject(()=>new Sea2.Prototype.OpeningPollSidecar(null));
        Reject(()=>new Sea2.Prototype.OpeningPollSidecar(new byte[1]));
        foreach(int at in new[]{0,8,40,44,100,bytes.Length-1})
        {byte[] bad=(byte[])bytes.Clone();bad[at]^=1;Reject(()=>new Sea2.Prototype.OpeningPollSidecar(bad));}
        bytes[0]^=1;Check(map.GetRecord(0).Order==0);
        System.Console.WriteLine("PASS poll sidecar coverage:1768intervals/51Escape/1717EnterSpace/"+zero+"zero-duration/"+ticks+"per-IRQ snapshots;all48923IRQ candidate queries exact;NOT OS input or audio");
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source+$logo+$cleanup+$harness)
$bytes=[IO.File]::ReadAllBytes((Join-Path $root 'Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'))
$count=[PollSidecarChecks]::Run($bytes)
Write-Output "PASS C# source poll reader:$count assertions/immutable/ordered/identity/bounds/cleanup construction;NOT runtime skip"
