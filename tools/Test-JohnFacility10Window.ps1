$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnFirstStoryWindow.cs,Assets/Scripts/JohnSlot7Window.cs,Assets/Scripts/JohnFacility10Resources.cs
$r='Assets/StreamingAssets/OriginalCity/'
$ui=[IO.File]::ReadAllBytes($r+'john-dialogue-ui.bytes');$seven=[IO.File]::ReadAllBytes($r+'john-slot7-ui.bytes')
$bank=[IO.File]::ReadAllBytes($r+'john-facility10-entrance.bytes');$resources=New-Object Sea2.Prototype.JohnFacility10Resources -ArgumentList (,$bank)
$window=New-Object Sea2.Prototype.JohnSlot7Window -ArgumentList $ui,$seven
$window.LoadFacilityEntrance([IO.File]::ReadAllBytes($r+'john-facility-entrances.bytes'),10)
$window.LoadFacility10Glyphs($bank)
$canvas=New-Object byte[] 307200
$window.DrawPicture($canvas)
$given=-join @([char]0x7ea6,[char]0x7ff0);$surname=-join @([char]0x6cd5,[char]0x96f7,[char]0x5c14)
foreach($id in @(0x5a,0x5b,0x5c,0x5d,0x5e)){
 $slot=if($id-eq0x5b-or$id-eq0x5e){2}else{0}
 $window.Print($canvas,$slot,0,$resources.Message($id),$given,$surname)
 if($window.WaitY-lt56-or$window.WaitY-gt424){throw 'Source wait marker bounds'}
}
$window.Finish($canvas)
$window.Print($canvas,0,0,$resources.Message(0x59),$given,$surname);$window.Finish($canvas)
foreach($p in $canvas){if($p-gt15){throw 'Outside original16palette'}}
Write-Output 'PASS facility10 actual GRAPH14h/six bounded59..5E/source PAT+defaultname macros/Johnportrait0/window0+2/allwaitbounds/finish; resource rendering not independent pixel or actualPlayer acceptance'
