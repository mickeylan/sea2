$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Add-Type -Path @((Join-Path $root 'Assets/Scripts/OpeningTextBank.cs'),(Join-Path $root 'Assets/Scripts/OpeningGlyphCanvas.cs'))
function Sha([byte[]]$b){$h=[Security.Cryptography.SHA256]::Create();try{[BitConverter]::ToString($h.ComputeHash($b))}finally{$h.Dispose()}}
[byte[]]$bank=[IO.File]::ReadAllBytes((Join-Path $root 'Builds/OriginalUiEvidence/opening-text.bytes'))
$m=New-Object Sea2.Prototype.OpeningTextBank -ArgumentList (,$bank)
$n=0
foreach($pair in @(@(0x8130,1),@(0x93f0,953),@(0xaf68,6086),@(0x82a2,237))){
    $slot=$pair[1];$offset=12+($slot-1)*28+[int][Math]::Floor(($slot-1)/18)*8
    [byte[]]$expected=New-Object byte[] 28;[Buffer]::BlockCopy($bank,$offset,$expected,0,28)
    if((Sha $m.Glyph($pair[0])) -ne (Sha $expected)){throw 'Known glyph slot mismatch'};$n++
}
[byte[]]$actual=$m.Render(8,72,40)
[byte[]]$oracle=[IO.File]::ReadAllBytes((Join-Path $root 'Builds/OriginalUiEvidence/opening-page8-planar-oracle.bytes'))
if((Sha $actual) -ne (Sha $oracle)){throw 'Actual era page8 fullcanvas independent sourcepixel oracle mismatch'};$n++
$bank[12]=0;$again=$m.Render(8,72,40)
if((Sha $again) -ne (Sha $actual)){throw 'Caller mutation changed owned font data'};$n++
$bad=$false;try{$m.Glyph(0x0041)|Out-Null}catch{$bad=$true}
if(-not $bad){throw 'Unknown ASCII accepted as guessed Chinese glyph'};$n++
Write-Output "PASS original text bank:$n assertions/4fontslot anchors/page8 full11520byte canvas exact/ownedfont/ASCIIreject;NOT Simplified production or full intro"
