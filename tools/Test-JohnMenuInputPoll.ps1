$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnSourceRandom.cs,Assets/Scripts/JohnRandomTimeline.cs,Assets/Scripts/JohnMenuInputPoll.cs
$r=[Sea2.Prototype.JohnRandomTimeline]::AtPostCrt();$p=[Sea2.Prototype.JohnMenuInputPoll]::new()
if(!$p.Step($r,$false,$false)-or!$p.Step($r,$true,$true)){throw 'Missing outer poll'}
foreach($i in 1..4){if($p.Step($r,$true,$false)){throw 'Held added random draw'}}
if($p.Step($r,$false,$false)-or$r.DrawCount-ne2-or$p.HoldingMouse){throw 'Release invented outer poll'}
if(!$p.Step($r,$false,$false)-or$r.DrawCount-ne3){throw 'Next outer poll missing'}
if([uint64]$r.State-ne2802067423){throw 'Three source polls wrong LCG state'}
Write-Output 'PASS outerpoll/click/4held/release/nextouter;held+release consume0;LCGstateA70427DF;modern schedule NOT originalHz'
