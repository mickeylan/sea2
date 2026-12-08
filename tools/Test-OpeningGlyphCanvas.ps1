$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Add-Type -Path (Join-Path $root 'Assets/Scripts/OpeningGlyphCanvas.cs')
function Sha([byte[]]$b){$h=[Security.Cryptography.SHA256]::Create();try{[BitConverter]::ToString($h.ComputeHash($b))}finally{$h.Dispose()}}
$checks=0
foreach($seed in @(0,1,37,255)){
    [byte[]]$glyph=New-Object byte[] 28
    for($i=0;$i -lt 28;$i++){$glyph[$i]=($seed+$i*17) -band 255}
    # Literal5e05..5e9a stack-word oracle, distinct from pixel scaling code.
    [int[]]$words=New-Object int[] 64
    foreach($i in 0..31){
        $value=if($i -lt 28){$glyph[$i]}else{0};$word=0
        foreach($b in 0..7){$bit=($value -shr (7-$b)) -band 1;$word=($word -shl 2) -bor ($bit*3)}
        $words[$i]=$word
    }
    for($i=31;$i -ge 0;$i--){
        $word=$words[$i]
        if(($i -band 1) -eq 0){$words[2*$i]=$word;$words[2*$i+2]=$word}
        else{$words[2*$i-1]=$word;$words[2*$i+1]=$word}
    }
    [byte[]]$canvas=New-Object byte[] (72*160*4)
    for($i=0;$i -lt $canvas.Length;$i++){$canvas[$i]=($i*7+3) -band 255}
    [byte[]]$expected=$canvas.Clone()
    foreach($row in 0..31){foreach($col in 0..3){
        $word=$words[$row*2+[int][Math]::Floor($col/2)]
        $v=if(($col -band 1) -eq 0){$word -shr 8}else{$word -band 255}
        $d=((7+$row)*72+5+$col)*4
        foreach($p in 0..2){$expected[$d+$p]=$v};$expected[$d+3]=0
    }}
    [Sea2.Prototype.OpeningGlyphCanvas]::Draw($canvas,72,160,5,7,$glyph)
    if((Sha $canvas) -ne (Sha $expected)){throw "Expanded stack/opaque canvas oracle seed$seed mismatch"};$checks++
    foreach($row in 28..31){foreach($col in 0..3){foreach($p in 0..3){
        if($canvas[((7+$row)*72+5+$col)*4+$p] -ne 0){throw 'Trailing source padding not blank'};$checks++
    }}}
}
$before=Sha $canvas;$rejected=$false
try{[Sea2.Prototype.OpeningGlyphCanvas]::Draw($canvas,72,160,70,0,$glyph)}catch{$rejected=$true}
if(-not $rejected -or (Sha $canvas) -ne $before){throw 'Out-of-bounds glyph not rejected before write'};$checks++
foreach($era in @($false,$true)){
    [byte[]]$body=$canvas.Clone();[byte[]]$oracle=$canvas.Clone()
    foreach($row in 0..15){foreach($col in 0..1){
        $value=if($row -lt 14){$glyph[$row*2+$col]}else{0}
        $d=((3+$row)*72+8+$col)*4
        foreach($plane in 0..3){
            # Independent per-bit index oracle, not byte complement assignment.
            $planeByte=0
            foreach($bit in 0..7){
                $on=if($plane -eq 3){$era}else{([bool]($value -band (128 -shr $bit))) -xor $era}
                if($on){$planeByte=$planeByte -bor (128 -shr $bit)}
            }
            $oracle[$d+$plane]=$planeByte
        }
    }}
    [Sea2.Prototype.OpeningGlyphCanvas]::DrawBody($body,72,160,8,3,$glyph,$era)
    if((Sha $body) -ne (Sha $oracle)){throw "Body perbit plane oracle era=$era"};$checks++
}
Write-Output "PASS glyphcanvas:$checks assertions/4name+2body fullbuffer oracles/2xnames+16x16bodies/eraInvertedLowplanes+plane3FF;NOT Unicode or textpage"
