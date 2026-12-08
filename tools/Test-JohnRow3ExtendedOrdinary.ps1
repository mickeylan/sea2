$ErrorActionPreference='Stop'
# Source ordinary branch for retained DS08DE indexes7..15, all fragment boundaries.
# Explicit synthetic membership. Reuse every existing fullcanvas/full64K/RNG
# assertion; no natural membership, country semantics or eligibility claim.
$fleets=@(7..15|ForEach-Object {$i=$_;0,4,5,9|ForEach-Object {10*$i+$_}})
$literal='new[]{'+($fleets-join',')+'}'
$s=[IO.File]::ReadAllText('tools/Test-JohnRow3OrdinaryGreeting.ps1')
$old='new[]{1,4,5,9,10,19,20,29,30,39,40,49,50,59,255}'
if(([regex]::Matches($s,[regex]::Escape($old))).Count-ne1){throw 'Extended ordinary greeting harness drift'}
$s=$s.Replace($old,$literal)
Invoke-Expression $s
$s=[IO.File]::ReadAllText('tools/Test-JohnRow3OrdinaryBusiness.ps1')
$old='new[]{1,5,9,10,19,20,29,30,39,40,49,50,59,255}'
if(([regex]::Matches($s,[regex]::Escape($old))).Count-ne1){throw 'Extended ordinary business harness drift'}
$s=$s.Replace($old,$literal)
# The second oracle has the same production type names but a different C#
# validator. Compile it in a child PowerShell rather than redefining live types.
& powershell.exe -NoProfile -EncodedCommand ([Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($s)))
if($LASTEXITCODE-ne0){throw "Extended ordinary callback oracle exit $LASTEXITCODE"}
Write-Output 'PASS retained DS08DE7..15 ordinary6270 fragment boundaries/504 greeting and432 callback synthetic routes/no original access; semantics are literal directory lookups, NOT invented countries or natural membership'
