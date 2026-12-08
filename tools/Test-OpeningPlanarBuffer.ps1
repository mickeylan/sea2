$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Add-Type -Path @((Join-Path $root 'Assets/Scripts/OpeningPlanarBuffer.cs'),(Join-Path $root 'Assets/Scripts/OpeningPictureBank.cs'))
function Sha([byte[]]$b){$h=[Security.Cryptography.SHA256]::Create();try{[BitConverter]::ToString($h.ComputeHash($b))}finally{$h.Dispose()}}
[byte[]]$src=1,2,4,8,15,0,3,12
$b=[Sea2.Prototype.OpeningPlanarBuffer]::Encode($src,8,1)
if([BitConverter]::ToString($b) -ne '8A-4A-29-19'){throw 'Fixed source bit-order oracle failed'}
$checks=1;$pictures=0
$bank=New-Object Sea2.Prototype.OpeningPictureBank -ArgumentList (,[IO.File]::ReadAllBytes((Join-Path $root 'Builds/OriginalUiEvidence/opening-picture-bank.bytes')))
foreach($record in 0..13){foreach($index in 0..106){
    try{$picture=$bank.Get($record,$index)}catch{continue}
    if($picture.Width % 8 -ne 0){continue}
    $pixels=$picture.CopyIndices()
    $planes=[Sea2.Prototype.OpeningPlanarBuffer]::Encode($pixels,$picture.Width,$picture.Height)
    $decoded=[Sea2.Prototype.OpeningPlanarBuffer]::Decode($planes,$picture.Width,$picture.Height)
    if((Sha $decoded) -ne (Sha $pixels) -or $planes.Length -ne $pixels.Length/2){throw "Picture roundtrip:$record/$index"}
    # Independent gather: one full eight-pixel group at first/middle/last row.
    foreach($row in @(0,[int][Math]::Floor($picture.Height/2),($picture.Height-1))){
        foreach($plane in 0..3){$expected=0
            foreach($bit in 0..7){$expected=($expected -shl 1) -bor (($pixels[$row*$picture.Width+$bit] -shr $plane) -band 1)}
            if($planes[$row*$picture.Width/2+$plane] -ne $expected){throw 'Independent row/plane gather mismatch'};$checks++
        }
    }
    $pictures++;$checks++
}}
if($pictures -lt 100){throw 'Unexpectedly narrow picture coverage'}
$invalid=$false;try{[Sea2.Prototype.OpeningPlanarBuffer]::Encode(([byte[]](16,0,0,0,0,0,0,0)),8,1)|Out-Null}catch{$invalid=$true}
if(-not $invalid){throw 'Invalid source palette accepted'};$checks++
Write-Output "PASS planar buffer:$checks assertions/$pictures source-picture roundtrips/manualbitpattern+independentrowplaneoracles;no scene association inferred"
