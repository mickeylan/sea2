$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source='using System;using System.Collections.Generic;using System.IO;using System.Security.Cryptography;'
foreach($file in @('OpeningPollSidecar','OpeningPollCursor','OriginalOpeningLogo','OriginalOpeningSkipCleanup','OpeningSkipSession')) {
    $source+=(Get-Content -Raw ("Assets/Scripts/$file.cs")).Replace('using System;','').Replace('using System.Collections.Generic;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')
}
$harness=@'
public static class SkipSessionChecks
{
    static int checks;
    static void Check(bool value) { checks++;if(!value)throw new Exception("Skip session assertion "+checks); }
    static void Same(byte[] a,byte[] b) { Check(a.Length==b.Length);for(int i=0;i<a.Length;i++)Check(a[i]==b[i]); }
    static void Reject(Action action) { bool bad=false;try{action();}catch(ArgumentException){bad=true;}Check(bad); }
    public static int Run(byte[] bytes)
    {
        var map=new Sea2.Prototype.OpeningPollSidecar(bytes);
        // Natural flow: every source record/control delivered exactly once.
        var natural=new Sea2.Prototype.OpeningSkipSession(map);
        var controls=new List<Sea2.Prototype.OpeningSkipSession.MusicControl>();int visited=0;
        natural.AdvanceTo(50000,r=>Check(r.Order==visited++),s=>null,c=>controls.Add(c));
        Check(visited==11069 && natural.ForegroundComplete && !natural.Skipping && natural.AcceptedPoll==null);
        Check(natural.CopyCleanupPalette()==null && controls.Count==3);
        Check(controls[0].RepeatDisable && controls[0].Irq==47006);
        Check(!controls[1].RepeatDisable && controls[1].Irq==48536 && controls[1].Duration==40);
        Check(controls[2].Irq==48921 && controls[2].Duration==20);
        natural.AdvanceTo(50001,r=>{throw new Exception("Replay");},s=>null,c=>{throw new Exception("Replay control");});
        // Both BEGIN and END of every helper, with all three accepted keys across
        // helpers. Direct existing cleanup is the independently tested oracle.
        for(int i=0;i<map.PollCount;i++)
        foreach(bool atEnd in new bool[]{false,true})
        {
            var p=map.GetPoll(i);int irq=atEnd?p.End.Irq:p.Begin.Irq;
            var snapshot=map.LocatePoll(p.Begin.Order,irq);
            int al=snapshot.Helper==0x51d5?27:(atEnd?32:13);
            var expected=new Sea2.Prototype.OriginalOpeningSkipCleanup(snapshot.Helper,al,irq,snapshot.F1,snapshot.Phase,snapshot.CopyPalette());
            var session=new Sea2.Prototype.OpeningSkipSession(map);
            controls.Clear();int last=-1;
            Action<Sea2.Prototype.OpeningPollSidecar.Record> visit=r=>{Check(r.Order==last+1);last=r.Order;};
            Func<Sea2.Prototype.OpeningPollSidecar.PollSnapshot,int?> read=s=>s.BeginOrder==p.Begin.Order && s.Irq==irq?(int?)al:null;
            Action<Sea2.Prototype.OpeningSkipSession.MusicControl> music=c=>controls.Add(c);
            // Advance exactly to acceptance, then each cleanup IRQ. Controls must
            // not be pre-delivered, duplicated, or include natural later fades.
            session.AdvanceTo(irq,visit,read,music);
            Check(session.Skipping && session.AcceptedAl==al && session.AcceptedPoll.BeginOrder==p.Begin.Order);
            Check(last<p.End.Order && session.SkipForegroundEndIrq==expected.ForegroundEndIrq);
            var prefix=new List<Sea2.Prototype.OpeningPollSidecar.Record>();
            for(int order=0;order<=last;order++)
            {
                var r=map.GetRecord(order);
                if(r.Kind=="music-repeat-disable" || r.Kind=="music-fade-request")prefix.Add(r);
            }
            Check(controls.Count==prefix.Count+1);
            for(int n=0;n<prefix.Count;n++)
                Check(controls[n].Irq==prefix[n].Irq && controls[n].Site==prefix[n].Site && controls[n].RepeatDisable==(prefix[n].Kind=="music-repeat-disable"));
            Check(controls[prefix.Count].Irq==irq && controls[prefix.Count].Site==0x50e8 && controls[prefix.Count].Duration==20);
            int stoppedLast=last;
            for(int tick=irq;tick<=expected.ForegroundEndIrq;tick++)
            {
                session.AdvanceTo(tick,visit,read,music);expected.Advance(tick);
                Same(session.CopyCleanupPalette(),expected.CopyPalette());
                Check(session.ForegroundComplete==expected.ForegroundComplete && last==stoppedLast);
                Check(controls.Count==prefix.Count+(tick<expected.ForegroundEndIrq?1:2));
            }
            Check(controls[controls.Count-1].Site==0x896f && controls[controls.Count-1].Irq==expected.ForegroundEndIrq);
            byte[] mutable=session.CopyCleanupPalette();mutable[0]=15;Check(session.CopyCleanupPalette()[0]==0);
            session.AdvanceTo(50000,r=>{throw new Exception("Natural callback after skip");},s=>{throw new Exception("Input after skip");},music);
            Check(controls.Count==prefix.Count+2);
            Reject(()=>session.AdvanceTo(49999,visit,read,music));
        }
        Reject(()=>new Sea2.Prototype.OpeningSkipSession(null));
        Reject(()=>new Sea2.Prototype.OpeningSkipSession(map).AdvanceTo(-1,r=>{},s=>null,c=>{}));
        Reject(()=>new Sea2.Prototype.OpeningSkipSession(map).AdvanceTo(0,null,s=>null,c=>{}));
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$count=[SkipSessionChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'))
Write-Output "PASS OpeningSkipSession: $count assertions; 3536 ordered helper endpoint cleanups/all palette ticks/prior music controls/two AH2/no natural callback replay; NOT OS input/visual/audio integration"
