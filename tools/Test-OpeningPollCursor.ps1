$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$reader=Get-Content -Raw Assets/Scripts/OpeningPollSidecar.cs
$cursor=(Get-Content -Raw Assets/Scripts/OpeningPollCursor.cs).Replace('using System;','')
$harness=@'
public static class OpeningCursorChecks
{
    static int checks;
    static void Check(bool value) { checks++;if(!value)throw new System.Exception("Cursor assertion "+checks); }
    static void Reject(System.Action action) { bool rejected=false;try{action();}catch(System.ArgumentException){rejected=true;}Check(rejected); }
    public static int Run(byte[] bytes)
    {
        var map=new Sea2.Prototype.OpeningPollSidecar(bytes);
        var expectedPolls=new System.Collections.Generic.List<string>();
        for(int i=0;i<map.PollCount;i++)
        {
            var p=map.GetPoll(i);
            for(int irq=p.Begin.Irq;irq<=p.End.Irq;irq++)
                expectedPolls.Add(p.Begin.Order+":"+irq);
        }
        // An independent interval loop establishes all calls/order; cursor must
        // deliver every source record once, regardless of Unity frame batching.
        foreach(int batch in new int[]{1,17,48922})
        {
            int records=0,polls=0;
            var cursor=new Sea2.Prototype.OpeningPollCursor(map);
            System.Action<Sea2.Prototype.OpeningPollSidecar.Record> visit=r=>{Check(r.Order==records++);};
            System.Func<Sea2.Prototype.OpeningPollSidecar.PollSnapshot,int?> read=s=>{
                Check(expectedPolls[polls++]==s.BeginOrder+":"+s.Irq);return null;
            };
            for(int irq=0;irq<=48921;irq+=batch)cursor.AdvanceTo(irq,visit,read);
            cursor.AdvanceTo(48921,visit,read);
            Check(cursor.Complete && cursor.AcceptedPoll==null && records==11069 && polls==expectedPolls.Count);
            cursor.AdvanceTo(50000,visit,read);Check(records==11069);
        }
        // Every interval can interrupt at BEGIN. The visitor must stop exactly
        // there, not at the end of a large frame or at a neighbouring helper.
        for(int i=0;i<map.PollCount;i++)
        {
            var p=map.GetPoll(i);int records=0;
            var cursor=new Sea2.Prototype.OpeningPollCursor(map);
            cursor.AdvanceTo(48921,r=>{Check(r.Order==records++);},s=>s.BeginOrder==p.Begin.Order?(int?)(s.Helper==0x51d5?27:13):null);
            Check(cursor.AcceptedPoll.BeginOrder==p.Begin.Order && cursor.AcceptedPoll.Irq==p.Begin.Irq);
            Check(records==p.Begin.Order+1 && !cursor.Complete);
            int calls=0;cursor.AdvanceTo(48921,r=>calls++,s=>{calls++;return 13;});Check(calls==0);
        }
        // END is polled before F1-zero test. In particular, IRQ4245 contains
        // three different helpers; IRQ48536 END precedes original AH2(40).
        foreach(int irq in new int[]{10,4000,4245,48536})
        foreach(var chosen in map.FindPollsAtIrq(irq))
        {
            var cursor=new Sea2.Prototype.OpeningPollCursor(map);int last=-1;
            cursor.AdvanceTo(48921,r=>last=r.Order,s=>s.BeginOrder==chosen.BeginOrder && s.Irq==irq?(int?)(s.Helper==0x51d5?27:32):null);
            Check(cursor.AcceptedPoll.BeginOrder==chosen.BeginOrder && cursor.AcceptedPoll.Irq==irq);
            Check(cursor.AcceptedPoll.F1==chosen.F1 && cursor.AcceptedPoll.Phase==chosen.Phase);
            Check(last<chosen.EndOrder); // no END, later palette, reset, or AH2 executed
            if(irq==48536)Check(chosen.BeginOrder==10950 && chosen.F1==0 && map.GetRecord(last+1).Kind=="poll-interval-end");
        }
        // Rejected input is consumed, not deferred until an accepting helper.
        var rejectedCursor=new Sea2.Prototype.OpeningPollCursor(map);int reads=0;
        rejectedCursor.AdvanceTo(48921,r=>{},s=>++reads==1?(int?)13:null);
        Check(rejectedCursor.Complete && rejectedCursor.AcceptedPoll==null && reads==expectedPolls.Count);
        var bounds=new Sea2.Prototype.OpeningPollCursor(map);
        Reject(()=>bounds.AdvanceTo(-2,r=>{},s=>null));
        bounds.AdvanceTo(100,r=>{},s=>null);
        Reject(()=>bounds.AdvanceTo(99,r=>{},s=>null));
        Reject(()=>new Sea2.Prototype.OpeningPollCursor(null));
        Reject(()=>new Sea2.Prototype.OpeningPollCursor(map).AdvanceTo(100,r=>{},s=>256));
        Reject(()=>new Sea2.Prototype.OpeningPollCursor(map).AdvanceTo(100,null,s=>null));
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($reader+$cursor+$harness)
$count=[OpeningCursorChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'))
Write-Output "PASS OpeningPollCursor: $count assertions; 1768 exact ordered interruptions, inclusive endpoints, three batching schedules, rejection consumption; NOT OS input/visual/audio integration"
