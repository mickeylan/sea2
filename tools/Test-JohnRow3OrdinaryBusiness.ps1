$ErrorActionPreference='Stop'
# Reuse the exact six-callback full-canvas/full64K/RNG oracle; replace only
# source6270 admission/greeting mode. Fail on harness drift, never drop assertions.
$s=[IO.File]::ReadAllText('tools/Test-JohnRow3OtherFleet.ps1')
function Replace-Once([string]$old,[string]$new){if(([regex]::Matches($script:s,[regex]::Escape($old))).Count -ne 1){throw "Ordinary harness drift: $old"};$script:s=$script:s.Replace($old,$new)}
Replace-Once 'new[]{60,61,62,63,64,65,66,67,68,69}' 'new[]{1,5,9,10,19,20,29,30,39,40,49,50,59,255}'
Replace-Once 'int message=0x35b+oracle.Next(2);' 'int message=0x29;'
Replace-Once 'other60to69 rand2 ONLY no29tail' 'ordinary29 no greetingRNG'
Replace-Once 'C(v.OtherMenuOpen&&v.State[0xaef0]==1&&rng.State==oracle.State,"ACK setsAEF0 opensMENU0C noRNG");' 'C(v.Waiting&&!v.OtherMenuOpen&&v.MessageId==(fleet==255?0x2b:0x2a)&&v.State[0xaef0]==0&&rng.State==oracle.State,"firstACK showsdescription noRNG modezero");v.Poll(canvas,13,now);C(v.OtherMenuOpen&&v.State[0xaef0]==0&&rng.State==oracle.State,"secondACK opensMENU0C noRNG modezero");'
Replace-Once 'v.MessageId==0x35d' 'v.MessageId==0x2c'
Replace-Once 'expected[0xaef0]=1;' 'expected[0xaef0]=0;'
Replace-Once 'PASS row3 otherfleet60 synthetic ' 'PASS row3 ordinary6270 modezero synthetic '
Invoke-Expression $s
