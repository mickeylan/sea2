$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Add-Type -Path (Join-Path $root 'Assets/Scripts/OriginalOpeningReveal.cs')
function Sha([byte[]]$b){$h=[Security.Cryptography.SHA256]::Create();try{[BitConverter]::ToString($h.ComputeHash($b))}finally{$h.Dispose()}}
function Ror([int]$v,[int]$n){(($v -shr $n) -bor ($v -shl (8-$n))) -band 255}
[byte[]]$source=New-Object byte[] 23040
[byte[]]$raw=New-Object byte[] 307200
for($i=0;$i -lt $source.Length;$i++){$source[$i]=($i*13+($i -shr 4)) -band 15}
for($i=0;$i -lt $raw.Length;$i++){$raw[$i]=($i*7) -band 15}
[byte[]]$expected=$raw.Clone()
$m=New-Object Sea2.Prototype.OriginalOpeningReveal
$mask=128;$checks=0
foreach($frame in 0..15){
    foreach($row in 0..39){
        foreach($column in 0..71){
            $planes=@(0,0,0,0);$old=@(0,0,0,0)
            foreach($bit in 0..7){
                $pixel=$source[$row*576+$column*8+$bit]
                $dest=$expected[(220+$row)*640+32+$column*8+$bit]
                foreach($p in 0..3){
                    if($pixel -band (1 -shl $p)){$planes[$p]=$planes[$p] -bor (128 -shr $bit)}
                    if($dest -band (1 -shl $p)){$old[$p]=$old[$p] -bor (128 -shr $bit)}
                }
            }
            $writeMask=($planes[0] -bor $planes[1] -bor $planes[2] -bor $planes[3]) -band $mask
            foreach($p in 0..3){$old[$p]=($old[$p] -band (255 -bxor $writeMask)) -bor ($planes[$p] -band $mask)}
            foreach($bit in 0..7){
                $pixel=0
                foreach($p in 0..3){if($old[$p] -band (128 -shr $bit)){$pixel=$pixel -bor (1 -shl $p)}}
                $expected[(220+$row)*640+32+$column*8+$bit]=$pixel
            }
        }
        $mask=Ror $mask (((40-$row) -band 3)+1)
    }
    $mask=$mask -bor (Ror $mask 5)
    $m.Draw($raw,$source,4,180,72,40)
    if($m.Mask -ne $mask -or (Sha $raw) -ne (Sha $expected)){throw "2975 planar oracle frame$frame mismatch"};$checks++
}
$before=Sha $raw;$source[0]=16;$rejected=$false
try{$m.Draw($raw,$source,4,180,72,40)}catch{$rejected=$true}
if(-not $rejected -or (Sha $raw) -ne $before){throw 'Invalid source must reject without write'};$checks++
[byte[]]$edge=New-Object byte[] 32160
for($i=0;$i -lt $edge.Length;$i++){$edge[$i]=($i*19+($i -shr 3)) -band 255}
foreach($offset in @(0,4,156)){
    [byte[]]$snapshot=$raw.Clone();[byte[]]$oracle=$snapshot.Clone()
    foreach($row in 0..199){
        foreach($plane in 0..2){
            foreach($col in 0..79){
                $b=0
                if($col -eq 79){$b=$edge[$offset+$row*160+$plane]}
                else{foreach($bit in 0..7){if($snapshot[(140+$row)*640+($col+1)*8+$bit] -band (1 -shl $plane)){$b=$b -bor (128 -shr $bit)}}}
                foreach($bit in 0..7){$dest=(140+$row)*640+$col*8+$bit
                    $oracle[$dest]=$oracle[$dest] -band (15 -bxor (1 -shl $plane))
                    if($b -band (128 -shr $bit)){$oracle[$dest]=$oracle[$dest] -bor (1 -shl $plane)}
                }
            }
        }
    }
    [Sea2.Prototype.OriginalOpeningReveal]::ShiftInsert($raw,$edge,$offset,160,0,100,80,200)
    if((Sha $raw) -ne (Sha $oracle)){throw "Shift insertion plane-byte oracle offset$offset mismatch"};$checks++
}
[byte[]]$eraseExpected=$raw.Clone()
foreach($row in 0..31){foreach($col in 0..31){
    $d=(70+$row)*640+80+$col
    foreach($p in 0..2){$eraseExpected[$d]=$eraseExpected[$d] -band (15 -bxor (1 -shl $p))}
}}
[Sea2.Prototype.OriginalOpeningReveal]::EraseLowPlanes($raw,10,30,4,32)
if((Sha $raw) -ne (Sha $eraseExpected)){throw '2c5e erase plane-by-plane fullbuffer mismatch'};$checks++
[byte[]]$sprite=New-Object byte[] 1024
for($i=0;$i -lt $sprite.Length;$i++){$sprite[$i]=($i*3+($i -shr 3)) -band 15}
[byte[]]$orExpected=$raw.Clone()
foreach($row in 0..31){foreach($col in 0..31){
    $d=(120+$row)*640+160+$col;$s=$sprite[$row*32+$col]
    foreach($p in 0..3){if($s -band (1 -shl $p)){$orExpected[$d]=$orExpected[$d] -bor (1 -shl $p)}}
}}
[Sea2.Prototype.OriginalOpeningReveal]::OrSprite($raw,$sprite,20,80,32,32)
if((Sha $raw) -ne (Sha $orExpected)){throw 'Mode3 OR fourplane oracle mismatch'};$checks++
[byte[]]$planeSource=$sprite[0..415]
foreach($plane in 0..3){
    $pm=New-Object Sea2.Prototype.OriginalOpeningReveal;$mask=128
    [byte[]]$planeExpected=$raw.Clone()
    foreach($frame in 0..3){
        foreach($row in 0..12){
            foreach($col in 0..31){if($mask -band (128 -shr ($col%8))){
                $d=(140+$row)*640+240+$col;$bit=1 -shl $plane
                $planeExpected[$d]=$planeExpected[$d] -band (15 -bxor $bit)
                if($planeSource[$row*32+$col] -band $bit){$planeExpected[$d]+=$bit}
            }}
            $mask=Ror $mask (((13-$row) -band 3)+1)
        }
        $mask=$mask -bor (Ror $mask 5)
        $pm.DrawPlane($raw,$planeSource,30,100,4,13,$plane)
        if($pm.Mask -ne $mask -or (Sha $raw) -ne (Sha $planeExpected)){throw "2a43 plane$plane frame$frame oracle mismatch"};$checks++
    }
}
Write-Output "PASS opening kernels:$checks assertions/16reveal+3shift+erase+mode3OR+16singleplane fullbuffer oracles/invalidindex rejected;NOT complete intro"
