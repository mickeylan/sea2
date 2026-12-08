$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstTradeEvent.cs,Assets/Scripts/JohnFirstStoryWindow.cs
$root='Assets/StreamingAssets/OriginalCity/'
$e=New-Object Sea2.Prototype.JohnFirstTradeEvent -ArgumentList (,[IO.File]::ReadAllBytes($root+'john-first-trade-event.bytes'))
$ui=[IO.File]::ReadAllBytes($root+'john-dialogue-ui.bytes');$font=[IO.File]::ReadAllBytes($root+'john-first-story-glyphs.bytes')
$w=New-Object Sea2.Prototype.JohnFirstStoryWindow -ArgumentList $ui,$font
$c=New-Object byte[] 307200
for($i=0;$i -lt $c.Length;$i++){$c[$i]=9}
$e.ExecutePublic();$e.BeginJohn();$checks=0
$name=[string][char]0x6cd5+[char]0x96f7+[char]0x5c14
$glyphs=@{};for($p=10;$p -lt $font.Length;$p+=30){$code=$font[$p]+256*$font[$p+1];$g=New-Object byte[] 28;[Array]::Copy($font,$p+2,$g,0,28);$glyphs[$code]=$g}
foreach($id in @(167,168,169,170)){
 $w.Print($c,$e.RawMessage($id),$name)
 $waitY=if($id -lt 169){80}else{104}
 if($w.WaitX -ne 352 -or $w.WaitY -ne $waitY -or $w.ModernNameCells.Length -ne 0){throw 'Source default wait/name mismatch'}
 # Row1..24 memory glyph oracle, using explicit expanded source A7 golden.
 $raw=$e.RawMessage($id)
 if($id -eq 167){$hex='a38f9da596be96ae97cda474a58092fbaab997faad59a2f88134';$raw=New-Object byte[] ($hex.Length/2);for($i=0;$i -lt $raw.Length;$i++){$raw[$i]=[Convert]::ToByte($hex.Substring($i*2,2),16)}}
 for($i=0;$i -lt $raw.Length;$i+=2){
  $n=$i/2;$code=256*$raw[$i]+$raw[$i+1];$g=$glyphs[$code]
  $gx=256+16*($n%13);$gy=56+24*[int][Math]::Floor($n/13)
  for($y=0;$y -lt 14;$y++){for($x=0;$x -lt 16;$x++){
   $want=if(($g[2*$y+[int][Math]::Floor($x/8)] -band (128 -shr ($x%8))) -ne 0){0}else{7}
   if($c[($gy+$y)*640+$gx+$x] -ne $want){throw "Story glyph mismatch id=$id glyph=$n x=$x y=$y"};$checks++
  }}
 }
 # Slot0 frame has no shadow/save. Outside exact240x128 must stay9.
 for($y=0;$y -lt 480;$y++){for($x=0;$x -lt 640;$x++){
  if($x -lt 240 -or $x -ge 480 -or $y -lt 48 -or $y -ge 176){if($c[$y*640+$x] -ne 9){throw 'SNR slot0 invented shadow/changed outside'};$checks++}
 }}
 $e.CompleteWait()
}
$w.Finish($c)
if($w.IsOpen){throw 'Slot not finished'}
for($y=56;$y -lt 168;$y++){for($x=256;$x -lt 464;$x++){if($c[$y*640+$x] -ne 7){throw 'F2 failed to clear text region'};$checks++}}
# Authorized modern naming is not silently replaced by source default surname.
$w.Print($c,$e.RawMessage(167),'Custom')
$cells=$w.ModernNameCells
if($cells.Length -ne 6 -or $cells[0].Text -ne 'C' -or $cells[0].X -ne 320 -or $cells[0].Y -ne 56){throw 'Modern surname macro not bound to passed edited name'}
Write-Output "PASS JohnFirstStoryWindow $checks sourceglyph/outside/no-shadow/clear pixels;13glyph postdraw wrap/4sourcewait coordinates;slot0 reused;modern edited surname cells preserved(not original bitmapfont)."
