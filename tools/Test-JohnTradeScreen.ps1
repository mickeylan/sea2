$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnTradeScreen.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-trade-screen.bytes')
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$s=New-Object Sea2.Prototype.JohnTradeScreen -ArgumentList $b,$ui
$c=New-Object byte[] 307200
for($i=0;$i -lt $c.Length;$i++){$c[$i]=9}
$s.DrawFacility($c);$checks=0
for($y=0;$y -lt 480;$y++){for($x=0;$x -lt 640;$x++){
 if($x -ge 104 -and $x -lt 240 -and $y -ge 56 -and $y -lt 168){$want=$b[8+136*($y-56)+$x-104]}
 elseif($x -ge 96 -and $x -lt 480 -and $y -ge 48 -and $y -lt 432){
  $lx=($x-96)%128;$ly=($y-48)%64
  if($lx -lt 64){$at=0x3ca0;$row=$ly;$col=$lx}
  elseif($ly -ge 32){$at=0x3ca0;$row=$ly-32;$col=$lx-64}
  else{$at=0x3da0;$row=$ly;$col=$lx-64}
  $want=($ui[$at+8*$row+[int][Math]::Floor($col/8)] -shr (7-$col%8)) -band 1
 }else{$want=9}
 if($c[$y*640+$x] -ne $want){throw "Facility source mismatch $x,$y"};$checks++
}}
$base=$c.Clone()
foreach($cancel in @(27,48)){
 $s.OpenMenu($c,1)
 if(!$s.MenuOpen -or $s.DisabledMask -ne 0){throw 'Wrong conditional eligible menu state'}
 if($c[170*640+500] -eq $base[170*640+500]){throw 'Menu draw made no tested pixel change'}
 if($s.Cancel($c,32) -or $s.Cancel($c,13)){throw 'Non-cancel key closed menu'}
 if(!$s.Cancel($c,$cancel)){throw 'Original cancel refused'}
 for($i=0;$i -lt 307200;$i++){if($c[$i] -ne $base[$i]){throw 'Menu snapshot restore mismatch'};$checks++}
}
for($i=0;$i -lt 4;$i++){
 $s.OpenMenu($c,1)
 if($s.Choose($c,$i) -ne $i -or $s.MenuOpen){throw 'Selection dispatch ID or menu restore wrong'}
 for($p=0;$p -lt 307200;$p++){if($c[$p] -ne $base[$p]){throw 'Selection restoration changed facility'};$checks++}
}
try{$s.OpenMenu($c,0);throw 'Unknown disabled overlay silently rendered as enabled'}catch{if($_.Exception.Message -like '*silently rendered*'){throw}}
if($s.MenuOpen){throw 'Failed unsupported state leaked open menu'}
for($p=0;$p -lt 307200;$p++){if($c[$p] -ne $base[$p]){throw 'Failed disabled mode leaked drawing'};$checks++}
Write-Output "PASS conditional JohnTradeScreen $checks source pattern/picture/outside/save restore pixels; all4dispatch IDs; Esc/0cancel; unknown0407 blocked. This is a runtime-eligible1 fixture, NOT initialJohn/state gates/transactions/cursor certification."
