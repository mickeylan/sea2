$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$logo=Get-Content -Raw (Join-Path $root 'Assets/Scripts/OriginalOpeningLogo.cs')
$model=(Get-Content -Raw (Join-Path $root 'Assets/Scripts/OriginalOpeningSkipCleanup.cs')).Replace('using System;','').Replace('using System.Collections.Generic;','')
$harness=@'
public static class SkipCleanupChecks
{
    private static int checks;
    private static void Check(bool yes) { checks++; if(!yes) throw new System.Exception("Skip cleanup assertion "+checks); }
    // Independent IRQ-by-IRQ source arithmetic, not OpeningCountdown or ceil.
    private static void Wait(ref int irq,ref int value,ref int phase,int amount)
    {
        value=(value+amount)&65535;phase=0;
        while(value!=0) { irq++;phase+=53;if(phase>=256){phase-=256;value--;} }
    }
    public static int Run()
    {
        int[] helpers={0x510d,0x5131,0x516d,0x51b8,0x51d5,0x520a};
        foreach(int helper in helpers) for(int al=0;al<256;al++)
            // Source51c5/51fa/5232 now modeled: Escape-only helpers take50e4 for AL27.
            Check(Sea2.Prototype.OriginalOpeningSkipCleanup.Accepts(helper,al)==(helper<0x51b8?(al==13||al==32):al==27));
        foreach(int maximum in new[]{0,1,7,15}) foreach(int pending in new[]{0,60,65535}) foreach(int fraction in new[]{0,117,255})
        {
            byte[] p=new byte[48];for(int i=0;i<48;i++)p[i]=(byte)(i%(maximum+1));p[47]=(byte)maximum;
            var model=new Sea2.Prototype.OriginalOpeningSkipCleanup(0x510d,13,37,pending,fraction,p);
            int irq=37,value=pending,phase=fraction;
            // Check each visible palette step BEFORE its mandatory one-count wait.
            byte[] expected=(byte[])p.Clone();bool changed;
            do
            {
                changed=false;
                for(int i=0;i<48;i++) if(expected[i]>0){expected[i]--;changed=true;}
                model.Advance(irq);
                byte[] actual=model.CopyPalette();for(int i=0;i<48;i++) Check(actual[i]==expected[i]);
                Wait(ref irq,ref value,ref phase,1);
                if(changed) Wait(ref irq,ref value,ref phase,4);
            } while(changed);
            Wait(ref irq,ref value,ref phase,1);
            Check(model.ForegroundEndIrq==irq);Check(model.FinalPhase==phase);Check(model.FinalCountdown==value);
            Check(!model.ForegroundComplete);model.Advance(irq);Check(model.ForegroundComplete);
            Check(!model.Advance(irq));Check(!model.Advance(irq+1));
            var controls=model.CopyFadeRequests();Check(controls.Length==2);
            Check(controls[0].Irq==37&&controls[0].Site==0x50e8&&controls[0].Duration==20);
            Check(controls[1].Irq==irq&&controls[1].Site==0x896f&&controls[1].Duration==20);
            controls[0]=new Sea2.Prototype.OriginalOpeningSkipCleanup.FadeRequest(999,999);
            Check(model.CopyFadeRequests()[0].Irq==37);
            p[0]=15;byte[] copied=model.CopyPalette();copied[0]=15;Check(model.CopyPalette()[0]==0);
            bool rejected=false;try{model.Advance(irq);}catch(System.ArgumentOutOfRangeException){rejected=true;}Check(rejected);
        }
        int invalid=0;
        foreach(int helper in new[]{0x51b8,0x51d5,0x520a})
            try{new Sea2.Prototype.OriginalOpeningSkipCleanup(helper,13,0,0,0,new byte[48]);}catch(System.ArgumentException){invalid++;}
        Check(invalid==3);
        var fixture=new Sea2.Prototype.OriginalOpeningSkipCleanup(0x510d,13,17000,60,117,new byte[48]);
        Check(fixture.ForegroundEndIrq==17300); // black: pending61 T1=295 IRQ, common T1=5.
        byte[] white=new byte[48];for(int i=0;i<48;i++)white[i]=15;
        fixture=new Sea2.Prototype.OriginalOpeningSkipCleanup(0x510d,13,17000,60,117,white);
        Check(fixture.ForegroundEndIrq==17675);
        return checks;
    }
}
'@
Add-Type -TypeDefinition ("using System.Collections.Generic;`n"+$logo+$model+$harness)
$count=[SkipCleanupChecks]::Run()
Write-Output "PASS C# explicit-poll cleanup:$count assertions/helper acceptance/palette steps/F1 wrap/two AH2 controls/immutable snapshots;NOT runtime input or audio stop"
& python tools/Export-OpeningSkipSnapshots.py
if($LASTEXITCODE -ne 0){throw "Fresh source snapshot export failed:$LASTEXITCODE"}
$oracle=Get-Content -Raw (Join-Path $root 'Builds/OriginalUiEvidence/opening-skip-source-snapshots.json') | ConvertFrom-Json
$sourceChecks=0
foreach($fixture in $oracle.fixtures){
    $m=[Sea2.Prototype.OriginalOpeningSkipCleanup]::new([int]$fixture.helper,[int]$fixture.al,[int]$fixture.irq,[int]$fixture.countdown,[int]$fixture.phase,[byte[]]$fixture.palette)
    if($m.ForegroundEndIrq -ne $fixture.foregroundEndIRQ -or $m.FinalPhase -ne $fixture.finalPhase -or $m.FinalCountdown -ne $fixture.finalCountdown){throw 'Source snapshot horizon/F1 mismatch'}
    $controls=$m.CopyFadeRequests()
    if($controls.Count -ne 2 -or $controls[0].Irq -ne $fixture.fadeRequests[0] -or $controls[1].Irq -ne $fixture.fadeRequests[1]){throw 'Source snapshot AH2 timing mismatch'}
    $m.Advance([int]$fixture.foregroundEndIRQ) | Out-Null
    if(-not $m.ForegroundComplete -or ($m.CopyPalette() | Measure-Object -Sum).Sum -ne 0){throw 'Source snapshot black/completion mismatch'}
    $sourceChecks++
}
if($sourceChecks -ne 3485 -or $oracle.runtimeSkipComplete){throw 'Source fixture scope mismatch'}
if(@($oracle.fixtures | Where-Object { $_.al -ne 27 -and $_.irq -lt 8319 }).Count -ne 300){throw 'Original cb1 fixture scope lost'}
if(@($oracle.fixtures | Where-Object { $_.al -ne 27 -and $_.irq -lt 20694 }).Count -ne 1216){throw 'Original cb1..4 fixture scope lost'}
if(@($oracle.fixtures | Where-Object { $_.al -eq 27 }).Count -ne 51){throw 'Source Escape fixture scope lost'}
if(@($oracle.fixtures | Where-Object { $_.al -ne 27 }).Count -ne 3434){throw 'Original EnterSpace scope lost'}
Write-Output "PASS C# versus fresh Python cleanup oracle:$sourceChecks original cb0..11 poll-begin snapshots(3434EnterSpace+51Escape);foreground/F1/twoAH2/black exact;NOT OS input or driver stop"
