$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source=(Get-Content -Raw Assets/Scripts/OpeningPollSidecar.cs)+(Get-Content -Raw Assets/Scripts/OpeningScrollOrder.cs).Replace('using System;','')
$harness=@'
public static class ScrollOrderChecks
{
    static int checks;
    static void Check(bool value) { checks++;if(!value)throw new System.Exception("Scroll order assertion "+checks); }
    public static int Run(byte[] bytes,byte[] timeline)
    {
        var trace=new Sea2.Prototype.OpeningPollSidecar(bytes);
        var order=new Sea2.Prototype.OpeningScrollOrder(trace);
        using(var sha=System.Security.Cryptography.SHA256.Create())
            Check(System.BitConverter.ToString(sha.ComputeHash(timeline)).Replace("-","").ToLowerInvariant()=="12a4020523975bad7b3805b83b83831c2bb9b7bc10c06f1a7e7095b5305c413e");
        using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(timeline)))
        {
            Check(System.Text.Encoding.ASCII.GetString(reader.ReadBytes(8))=="S2ERA001");
            Check(reader.ReadInt32()==107 && reader.ReadInt32()==2734);
            reader.ReadBytes(56); // entry image is explicitly outside this fence map
            for(int frame=0;frame<106;frame++)
            {
                int irq=reader.ReadInt32()+4225;Check(reader.ReadInt32()==frame);
                byte[] palette=reader.ReadBytes(48);
                var fence=order.GetFence(frame);
                Check(fence.Irq==irq && fence.Site==(frame<90?0x58c9:0x58d4));
                byte[] actual=fence.CopyPalette();for(int n=0;n<48;n++)Check(palette[n]==actual[n]);
                // No poll between source A5/frame draw and palette completion.
                int request=fence.Order;
                while(trace.GetRecord(request).Site!=0x5875)request--;
                for(int n=request;n<=fence.Order;n++)Check(trace.GetRecord(n).Kind!="poll-interval-begin");
                foreach(var poll in trace.FindPollsAtIrq(irq))
                {
                    bool before=fence.Order<poll.BeginOrder;
                    Check(order.PrecedesAcceptedPoll(frame,poll)==before);
                }
            }
            Check(reader.BaseStream.Position==timeline.Length);
        }
        var at4245=trace.FindPollsAtIrq(4245);Check(at4245.Length==3);
        Check(!order.PrecedesAcceptedPoll(0,at4245[0])); // preceding entry wait END
        Check(!order.PrecedesAcceptedPoll(0,at4245[1])); // zero-F1 entry helper
        Check(order.PrecedesAcceptedPoll(0,at4245[2]));  // frame0's own wait BEGIN
        for(int i=0;i<trace.PollCount;i++)
        {
            var p=trace.GetPoll(i);
            foreach(int irq in new int[]{p.Begin.Irq,p.End.Irq})
            {
                var snapshot=trace.LocatePoll(p.Begin.Order,irq);
                int previousOrder=-1;
                for(int frame=0;frame<106;frame++)
                {
                    var f=order.GetFence(frame);
                    // Independent source-order-only oracle: trace has no records
                    // inside active wait. Committed visuals are a prefix.
                    bool expected=f.Order<p.Begin.Order;
                    Check(order.PrecedesAcceptedPoll(frame,snapshot)==expected);
                    Check(f.Order>previousOrder);previousOrder=f.Order;
                }
            }
        }
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$count=[ScrollOrderChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-era-scroll-timeline.bytes'))
Write-Output "PASS OpeningScrollOrder: $count assertions; 106 timeline IRQ/palettes exact; all 3536 poll endpoint fences; IRQ4245 before/after distinction; NOT whole-opening visual integration"
