$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSourceRandom.cs,Assets/Scripts/JohnRandomTimeline.cs,Assets/Scripts/JohnNewGameRandomization.cs,Assets/Scripts/JohnSlot7Event.cs,Assets/Scripts/JohnSlot1Event09.cs,Assets/Scripts/JohnEvent10.cs,Assets/Scripts/JohnEvent11.cs
$r='Assets/StreamingAssets/OriginalCity/'
$bank=[IO.File]::ReadAllBytes($r+'john-slot7-event.bytes')
$initial=New-Object byte[] 65536;[Array]::Copy($bank,8,$initial,0xca4,32117)
$owner=[Sea2.Prototype.JohnRandomTimeline]::AtExplicitEntry(0)
[void][Sea2.Prototype.JohnNewGameRandomization]::Apply($initial,$owner)
$a=[Sea2.Prototype.JohnSlot7Event]::new($bank,$initial)
# Entry is copied, not aliased to externally mutable input.
$expected=[byte[]]$initial.Clone();$initial[0x7f90]=$initial[0x7f90]-bxor255
$a.Begin();while(!$a.Finished){$a.CompleteWait()}
$b=[Sea2.Prototype.JohnSlot1Event09]::new([IO.File]::ReadAllBytes($r+'john-slot1-event09.bytes'),$a.State());$b.Begin();while(!$b.Finished){$b.CompleteWait()}
$c=[Sea2.Prototype.JohnEvent10]::new([IO.File]::ReadAllBytes($r+'john-event10.bytes'),$b.State(),24);$c.Begin();while(!$c.Finished){$c.CompleteWait()}
$d=[Sea2.Prototype.JohnEvent11]::new([IO.File]::ReadAllBytes($r+'john-event11.bytes'),$c.State(),24,$false);while(!$d.Finished){$d.CompleteWait()}
foreach($phase in @($a.State(),$b.State(),$c.State(),$d.State())){
 for($i=0;$i-lt98*7;$i++){if($phase[0x7f8c+$i]-ne$expected[0x7f8c+$i]){throw "Discovery initialization lost offset$i"}}
 for($i=0;$i-lt10;$i++){if($phase[0x889a+$i*20]-ne$expected[0x889a+$i*20]){throw "Target initialization lost index$i"}}
 if($phase[0x12d9]-ne$expected[0x12d9]){throw 'John randomized field overwritten'}
}
$s=$d.State();if($s[0xcd6]-ne43-or$s[0x2ea9]-ne16-or$owner.DrawCount-ne91-or$owner.State-ne0x7f4c0c87){throw 'Career state/RNG owner unexpectedly reset'}
Write-Output 'PASS initialized discoveries686B+10targets+Johnfield persist through07/09/10/11FA;callerinput cloned/sharedRNG91draws retained;explicit entry0 NOT normal source walking proof'
# Independent REA three-poll handoff golden: same owner, never reset for init.
$initial=New-Object byte[] 65536;[Array]::Copy($bank,8,$initial,0xca4,32117)
$owner=[Sea2.Prototype.JohnRandomTimeline]::AtPostCrt()
foreach($key in @(0,0,13)){[void]$owner.PollMenuInput([Func[int]]{return $key})}
if([uint64]$owner.State-ne2802067423-or$owner.DrawCount-ne3){throw 'Three-poll handoff lost'}
$draws=[Sea2.Prototype.JohnNewGameRandomization]::Apply($initial,$owner)
if($draws-ne92-or$owner.DrawCount-ne95-or[uint64]$owner.State-ne3520260643-or$initial[0x12d9]-ne99){throw 'Poll-to-init reseeded or wrong consumption'}
$sha=[Security.Cryptography.SHA256]::Create()
$dh=[BitConverter]::ToString($sha.ComputeHash([byte[]]$initial[0x7f8c..0x8239])).Replace('-','').ToLowerInvariant()
$th=[BitConverter]::ToString($sha.ComputeHash([byte[]]$initial[0x8888..0x894f])).Replace('-','').ToLowerInvariant();$sha.Dispose()
if($dh-ne'ec430d67384c647d9a333f3038fe2238381e5f1bc372a41acbbdcafc36676218'-or$th-ne'15ab3070a80e7d56562efde18438c338d7fadc543a328d4ee89980283a4a40a5'){throw 'Independent poll-to-init full-record golden mismatch'}
Write-Output 'PASS three source polls -> initialization SAME owner/95draws/endD1D2EA23/John99/2independentgoldenSHAs;explicit poll schedule NOT full normal city proof'
