$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnTradeScreen.cs,Assets/Scripts/JohnFirstStoryWindow.cs,Assets/Scripts/JohnOrdinaryGreeting11Screen.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-ordinary-greeting11.bytes')
$u=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$t=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-trade-screen.bytes')
$v=New-Object Sea2.Prototype.JohnOrdinaryGreeting11Screen($b,$u,$t)
$c=New-Object byte[] 307200
for($i=0;$i-lt$c.Length;$i++){$c[$i]=[byte]($i%16)}
$v.DrawFacility($c);$copy=$c.Clone()
$v.Begin($c,'约翰')
if(!$v.Waiting){throw 'Missing explicit greeting wait'}
for($y=0;$y-lt80;$y++){for($x=0;$x-lt64;$x++){if($c[(248+$y)*640+176+$x]-ne$b[8+15232+$y*64+$x]){throw 'Portrait raster'}}}
# Derive source glyph lookup independently from serialized package and verify
# every header glyph pixel, including the actual nonzero qualifier name.
$at=8+15232+5120;$len=[BitConverter]::ToUInt16($b,$at);$at+=2+$len
$n=[BitConverter]::ToUInt16($b,$at);$at+=2;$dict=@{}
for($i=0;$i-lt$n;$i++){$code=[int][BitConverter]::ToUInt16($b,$at);$dict[$code]=$at+2;$at+=30}
$header=@(0x8162,0x93a5,0xab42,0x9be1,0x98de,0x8163)
for($i=0;$i-lt$header.Length;$i++){for($y=0;$y-lt14;$y++){for($x=0;$x-lt16;$x++){$bits=$b[$dict[[int]$header[$i]]+2*$y+[int][Math]::Floor($x/8)];$expect=7;if(($bits-band(128-shr($x%8)))-ne0){$expect=0};if($c[(248+$y)*640+248+16*$i+$x]-ne$expect){throw 'Header glyph'}}}}
if($v.Complete($c,32)){throw 'Space must not acknowledge'}
if(!$v.Complete($c,27)){throw 'Esc acknowledgement refused'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$copy[$i]){throw "Restore $i"}}
Write-Output 'PASS original greeting11:5120 portrait+1344 header pixels/full307200 restore/Spaceignored/Escwait; source-derived bankY40, not whole original runtime oracle'
