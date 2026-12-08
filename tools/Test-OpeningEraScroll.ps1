param()
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Add-Type -Path @((Join-Path $root 'Assets/Scripts/OpeningPictureBank.cs'),(Join-Path $root 'Assets/Scripts/OriginalOpeningEraScroll.cs'))
function Sha([byte[]]$bytes){$h=[Security.Cryptography.SHA256]::Create();try{[BitConverter]::ToString($h.ComputeHash($bytes)).Replace('-','').ToLowerInvariant()}finally{$h.Dispose()}}
$f=Get-Content (Join-Path $root 'Builds/OriginalUiEvidence/opening-era-scroll.json') -Raw|ConvertFrom-Json
$bank=New-Object Sea2.Prototype.OpeningPictureBank(,[IO.File]::ReadAllBytes((Join-Path $root 'Builds/OriginalUiEvidence/opening-picture-bank.bytes')))
$model=New-Object Sea2.Prototype.OriginalOpeningEraScroll($bank)
[byte[]]$raw=New-Object byte[] 307200
$model.DrawInitial($raw)
if((Sha $raw) -ne $f.events[0].rawSha256){throw 'Initial opaque frame identity failed'}
$n=1
foreach($i in 0..105){$model.DrawFrame($raw,$i);if((Sha $raw) -ne $f.events[$i+1].rawSha256){throw "Full raw frame $i differs planar oracle"};$n++}
# Plane3 retention on deliberately nonzero destination, including source zeros.
[byte[]]$raw=New-Object byte[] 307200
for($i=0;$i -lt $raw.Length;$i++){$raw[$i]=8}
$model.DrawFrame($raw,105)
foreach($row in 0..119){foreach($x in 40..575){if(($raw[(164+$row)*640+$x] -band 8) -ne 8){throw 'Plane3 changed'};$n++}}
if($raw[0] -ne 8 -or $raw[164*640+39] -ne 8 -or $raw[164*640+576] -ne 8){throw 'Outside rectangle changed'}
# Independent tail oracle starts from varied background, exposing opaque zeros and plane retention.
[byte[]]$raw=New-Object byte[] 307200
foreach($i in 0..307199){$raw[$i]=$i%16}
[byte[]]$expected=$raw.Clone()
[byte[]]$title=$bank.Get(0,6).CopyIndices()
foreach($row in 0..127){[Buffer]::BlockCopy($title,$row*552,$expected,(160+$row)*640+40,552)}
$model.DrawSecondTitle($raw,$false)
if((Sha $raw) -ne (Sha $expected)){throw 'Second title mode0 failed'};$n++
foreach($step in 1..5){
    [byte[]]$before=$expected.Clone()
    # Plane-by-plane bit oracle; source frozen independently of in-place implementation.
    foreach($row in 0..127){foreach($x in 0..583){
        $d=(160+$row)*640+$x;$v=$before[$d] -band 8
        foreach($plane in 0..2){$mask=1 -shl $plane;$v=$v -bor ($before[$d+8] -band $mask)}
        $expected[$d]=$v
    }}
    $model.ShiftTitleLeft($raw)
    if((Sha $raw) -ne (Sha $expected)){throw "Threeplane left shift step$step failed"};$n++
}
foreach($row in 0..127){[Buffer]::BlockCopy($title,$row*552,$expected,(160+$row)*640,552)}
$model.DrawSecondTitle($raw,$true)
if((Sha $raw) -ne (Sha $expected)){throw '59e7 must copy originalpic6 atx0'};$n++
[byte[]]$side=$bank.Get(0,8).CopyIndices()
foreach($row in 0..151){[Buffer]::BlockCopy($side,$row*112,$expected,(152+$row)*640+528,112)}
$model.DrawSidePicture($raw)
if((Sha $raw) -ne (Sha $expected)){throw 'Sidepic8 mode0 failed'};$n++
foreach($frame in 0..17){
    foreach($row in 0..151){[Buffer]::BlockCopy($side,$row*112,$expected,(152+$row)*640+528,112)}
    $si=if($frame -lt 5){$frame}else{$frame-4}
    $slot=if($frame -lt 5){$si}else{$si -band 3}
    [byte[]]$icon=$bank.Get(0,(10+$slot)).CopyIndices()
    $top=if($frame -lt 5){($si+33)*16}else{608}
    $bottom=if($frame -lt 5){(38-$si)*16}else{528}
    foreach($pair in @(@($top,152),@($bottom,272))){
        foreach($y in 0..31){foreach($x in 0..31){
            $pixel=$icon[$y*32+$x];$d=($pair[1]+$y)*640+$pair[0]+$x
            # Independent GC mask oracle: all planes combine to a per-pixel write bit.
            $mask=0;foreach($plane in 0..3){if($pixel -band (1 -shl $plane)){$mask=15}}
            $expected[$d]=($expected[$d] -band (15 -bxor $mask)) -bor ($pixel -band $mask)
        }}
    }
    $model.DrawIconFrame($raw,$frame)
    if((Sha $raw) -ne (Sha $expected)){throw "Mode4 icon animation frame$frame failed"};$n++
}
foreach($row in 0..479){if($row -lt 140 -or $row -ge 340){foreach($x in 0..639){$expected[$row*640+$x]=$expected[$row*640+$x] -bor 8}}}
$model.FillOuterPlaneThree($raw)
if((Sha $raw) -ne (Sha $expected)){throw 'Outer plane3 fill clobbered central rows or low planes'};$n++
[byte[]]$ending=[IO.File]::ReadAllBytes((Join-Path $root 'Builds/OriginalUiEvidence/opening-cb1-ending.bytes'))
foreach($i in 0..81919){$expected[102400+$i]=($expected[102400+$i] -band 8) -bor $ending[12+$i]}
$model.DrawEnding($raw,$ending)
if((Sha $raw) -ne (Sha $expected)){throw '1713 ending fullbuffer mismatch'};$n++
$endingBeforeHash=Sha $raw;$ending[12]=$ending[12] -bxor 1
$rejected=$false;try{$model.DrawEnding($raw,$ending)}catch{$rejected=$true}
if(-not $rejected -or (Sha $raw) -ne $endingBeforeHash){throw 'Corrupt ending must reject without touching VRAM'};$n++
Write-Output "PASS bounded era scroll:$n assertions;107frame hashes/8tail/18icon/plane3fill/1713ending full-buffer oracles;NOT complete intro/visible-origin proof"
