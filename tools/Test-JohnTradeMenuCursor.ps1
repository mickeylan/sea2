$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnTradeScreen.cs
$b=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-trade-screen.bytes')
$ui=[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes')
$s=[Sea2.Prototype.JohnTradeScreen]::new($b,$ui)
$c=New-Object byte[] 307200
for($i=0;$i-lt$c.Length;$i++){$c[$i]=$i-band15}
$base=[byte[]]$c.Clone();$s.OpenMenu($c,1);$plain=[byte[]]$c.Clone();$s.BeginSelection($c)
$checks=0
function Check-Row($row){
 for($y=0;$y-lt480;$y++){for($x=0;$x-lt640;$x++){
  $at=640*$y+$x;$want=$plain[$at]
  if($x-ge488-and$x-lt568-and$y-ge(160+24*$row)-and$y-lt(176+24*$row)){$want=$want-bxor7}
  if($c[$at]-ne$want){throw "Source XOR7/outside mismatch $row at$x,$y"}
 }}
}
Check-Row 0;$checks+=307200
foreach($case in @(@(30,3),@(31,0),@(50,1),@(50,2),@(50,3),@(50,0),@(56,3),@(28,3),@(29,3),@(54,3),@(52,3))){
 if(!$s.MoveSelection($c,$case[0])-or$s.Selection-ne$case[1]){throw 'Source direction/wrap'}
 Check-Row $case[1];$checks+=307200
}
if($s.MoveSelection($c,32)){throw 'Space falsely accepted as direction'}
if($s.Choose($c,$s.Selection)-ne3-or$s.MenuOpen-or$s.CursorVisible){throw 'Selected dispatch/lifecycle'}
for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw 'Selected full saved region restore'}};$checks+=307200
foreach($key in @(27,48)){
 $s.OpenMenu($c,1);$s.BeginSelection($c);$null=$s.MoveSelection($c,31)
 if(!$s.Cancel($c,$key)-or$s.CursorVisible){throw 'Cursor cancel lifecycle'}
 for($i=0;$i-lt307200;$i++){if($c[$i]-ne$base[$i]){throw 'Cursor cancel restore'}};$checks+=307200
}
Write-Output "PASS MENU6 source style0 $checks exact palette pixels/80x16 XOR7/high-bit retained/11 direction-wrap cases/dispatch3/Esc0 restore; no transaction or DOS execution claim"
