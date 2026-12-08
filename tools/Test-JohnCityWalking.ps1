$ErrorActionPreference='Stop'
Add-Type -Path @('Assets/Scripts/JohnCityWalking.cs','Assets/Scripts/JohnCardinalSolver.cs')
$bank=[IO.File]::ReadAllBytes('Builds/OriginalPortEvidence/john-city-walking.bytes')
$initial=[IO.File]::ReadAllBytes('Builds/OriginalPortEvidence/john-start-city.bytes')
$indices=New-Object byte[] 307200
[Array]::Copy($initial,8,$indices,0,307200)
$w=New-Object Sea2.Prototype.JohnCityWalking -ArgumentList (,$bank)
$render=$w.Render($indices)
$count=0
for($i=0;$i -lt 307200;$i++){
 if($render[$i] -ne $indices[$i]){throw "Initial pixel mismatch $i"};$count++
}
if(!$w.Move(0,-1) -or $w.X -ne 54 -or $w.Y -ne 67 -or $w.Facility -ne 3){throw 'Source port entrance mismatch'}
$count++
$r=New-Object Random 113
$moved=0;$blocked=0;$scrolled=0
for($iteration=0;$iteration -lt 10000;$iteration++){
 $dx=0;$dy=0
 switch($r.Next(4)){0{$dy=-1}1{$dx=1}2{$dy=1}3{$dx=-1}}
 $x=$w.X+$dx;$y=$w.Y+$dy
 $allowed=$x -ge 0 -and $x -lt 95 -and $y -ge 0 -and $y -lt 94
 if($allowed){
  $a=$bank[8+96*($y+1)+$x];$b=$bank[8+96*($y+1)+$x+1]
  $l=$bank[9250-1];$middle=$bank[9250];$h=$bank[9251]
  $allowed=!($a -ge $middle -or ($b -ge $l -and $b -lt $middle) -or $b -ge $h)
 }
 $oldX=$w.X;$oldY=$w.Y
 $vx=$w.ViewX;$vy=$w.ViewY;$expectedVX=$vx;$expectedVY=$vy
 # Source 6958..69D2: evaluate local post-step coordinates, then compensate local
 # while moving view one cell. No camera recentering or inclusive thresholds.
 if($allowed){
  if(($dx -eq -1 -and $x-$vx -lt 4 -and $vx -ne 0) -or ($dx -eq 1 -and $x-$vx -gt 18 -and $vx -ne 72)){$expectedVX+=$dx}
  if(($dy -eq -1 -and $y-$vy -lt 4 -and $vy -ne 0) -or ($dy -eq 1 -and $y-$vy -gt 18 -and $vy -ne 72)){$expectedVY+=$dy}
 }
 if($w.Move($dx,$dy) -ne $allowed){throw "Terrain decision mismatch at iteration $iteration"}
 if($allowed){$moved++;if($w.X -ne $x -or $w.Y -ne $y){throw 'Accepted step wrong'}}
 else{$blocked++;if($w.X -ne $oldX -or $w.Y -ne $oldY){throw 'Rejected step changed state'}}
 if($w.ViewX -lt 0 -or $w.ViewX -gt 72 -or $w.ViewY -lt 0 -or $w.ViewY -gt 72){throw 'View out of map'}
 if($w.ViewX -ne $expectedVX -or $w.ViewY -ne $expectedVY){throw "Source scroll mismatch iteration=$iteration"}
 if($w.ViewX -ne $vx -or $w.ViewY -ne $vy){$scrolled++}
 $count+=4
}
if($moved -eq 0 -or $blocked -eq 0 -or $scrolled -eq 0){throw 'Random walk did not measure moves, blocks AND source scrolling'}
if($w.Move(2,0) -or $w.Move(1,1) -or $w.Move(0,0)){throw 'Invalid step accepted'}
# The independent1024pixel prior-VRAM overlay test is executed in C# by
# JohnCityDialogueValidation.Run (PS5 cannot construct this generic array delegate).
$bank[8]=$bank[8] -bxor 255
try{$bad=New-Object Sea2.Prototype.JohnCityWalking -ArgumentList (,$bank);throw 'Corrupt bank accepted'}
catch{if($_.Exception.Message -like '*Corrupt bank accepted*'){throw}}
Write-Output "PASS JohnCityWalking $count checks; moved=$moved refused=$blocked; initial307200 indices exact; terrain independent array oracle; viewport bounds/source scroll checks=$scrolled; facility3; identity; side-probing/NPC motion pending"
