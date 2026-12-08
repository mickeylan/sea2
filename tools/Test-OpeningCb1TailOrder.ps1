$ErrorActionPreference='Stop'
& python tools/Export-OpeningPollSlice.py --through 11
if($LASTEXITCODE -ne 0){throw 'Source poll export failed'}
$source='using System;using System.Collections.Generic;using System.IO;using System.Security.Cryptography;'
foreach($file in @('OpeningPollSidecar','OpeningCb1TailOrder','OriginalOpeningEraScroll','OpeningPictureBank')) {
    $source+=(Get-Content -Raw ("Assets/Scripts/$file.cs")).Replace('using System;','').Replace('using System.Collections.Generic;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')
}
$harness=@'
public static class Cb1TailOrderChecks
{
    static int checks;
    static void Check(bool value) { checks++;if(!value)throw new Exception("Tail order assertion "+checks); }
    static string Hash(byte[] bytes) {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes));}
    public static int Run(byte[] bytes,byte[] bankBytes,byte[] ending)
    {
        var trace=new Sea2.Prototype.OpeningPollSidecar(bytes);
        var order=new Sea2.Prototype.OpeningCb1TailOrder(trace);
        var model=new Sea2.Prototype.OriginalOpeningEraScroll(new Sea2.Prototype.OpeningPictureBank(bankBytes));
        var times=new List<int>();var kinds=new List<Sea2.Prototype.OpeningCb1TailOrder.Operation>();
        Action<int,Sea2.Prototype.OpeningCb1TailOrder.Operation> add=(irq,kind)=>{times.Add(irq+4225);kinds.Add(kind);};
        var second=Sea2.Prototype.OpeningCb1TailOrder.Operation.SecondTitle;
        var shift=Sea2.Prototype.OpeningCb1TailOrder.Operation.ShiftTitle;
        var left=Sea2.Prototype.OpeningCb1TailOrder.Operation.LeftTitleAndSide;
        var icon=Sea2.Prototype.OpeningCb1TailOrder.Operation.Icon;
        var finish=Sea2.Prototype.OpeningCb1TailOrder.Operation.Ending;
        var palette=Sea2.Prototype.OpeningCb1TailOrder.Operation.Palette;
        // Independent legacy timeline constants, not extracted from new map.
        add(2734,second);add(2754,palette);
        for(int n=0;n<5;n++)add(3049+20*n,shift);
        add(3149,left);
        for(int n=0;n<16;n++)add(3420+5*n,palette);
        for(int n=0;n<18;n++)add(3500+10*n,icon);
        add(3680,finish);
        for(int n=0;n<16;n++)add(3714+25*n,palette);
        Check(times.Count==59 && order.Count==59);
        byte[] raw=new byte[307200],expected=new byte[307200];
        for(int n=0;n<raw.Length;n++)raw[n]=expected[n]=(byte)(n%16);
        int iconFrame=0;int last=-1;
        for(int n=0;n<59;n++)
        {
            var step=order.GetStep(n);
            Check(step.Kind==kinds[n] && step.Fence.Irq==times[n] && step.Fence.Order>last);last=step.Fence.Order;
            switch(kinds[n])
            {
                case Sea2.Prototype.OpeningCb1TailOrder.Operation.SecondTitle:model.DrawSecondTitle(expected,false);break;
                case Sea2.Prototype.OpeningCb1TailOrder.Operation.ShiftTitle:model.ShiftTitleLeft(expected);break;
                case Sea2.Prototype.OpeningCb1TailOrder.Operation.LeftTitleAndSide:model.DrawSecondTitle(expected,true);model.DrawSidePicture(expected);break;
                case Sea2.Prototype.OpeningCb1TailOrder.Operation.Icon:Check(step.Frame==iconFrame);model.DrawIconFrame(expected,iconFrame++);break;
                case Sea2.Prototype.OpeningCb1TailOrder.Operation.Ending:model.DrawSidePicture(expected);model.FillOuterPlaneThree(expected);model.DrawEnding(expected,ending);break;
            }
            step.Draw(model,raw,ending);Check(Hash(raw)==Hash(expected));
            // Every accepted poll cutoff must be an exact prefix, including END
            // before next sameIRQ drawing. No geometric masks or ignored pixels.
            for(int i=0;i<trace.PollCount;i++)
            {
                var p=trace.GetPoll(i);
                foreach(int irq in new int[]{p.Begin.Irq,p.End.Irq})
                {
                    var accepted=trace.LocatePoll(p.Begin.Order,irq);
                    Check(step.Precedes(accepted)==(step.Fence.Order<p.Begin.Order));
                }
            }
        }
        Check(iconFrame==18);
        // At local2734, final scroll END precedes second-title drawing, while
        // the following593d helper sees the drawn second title at the same IRQ.
        var polls=trace.FindPollsAtIrq(6959);bool before=false,after=false;
        foreach(var p in polls)
        {
            if(p.Interval.Begin.RootCallSite==0x58d8){Check(!order.GetStep(0).Precedes(p));before=true;}
            if(p.Interval.Begin.RootCallSite==0x593d){Check(order.GetStep(0).Precedes(p));after=true;}
        }
        Check(before && after);
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$count=[Cb1TailOrderChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-poll-slice-cb11.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-picture-bank.bytes'),[IO.File]::ReadAllBytes('Builds/OriginalUiEvidence/opening-cb1-ending.bytes'))
Write-Output "PASS OpeningCb1TailOrder: $count assertions; 59 source fences/26 draw operations/full raw buffers exact/3536 poll endpoints; NOT Player or OS/audio integration"
