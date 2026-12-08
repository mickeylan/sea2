$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/ConfirmationKeyboard.cs
$n=0
foreach($initial in @($true,$false)) {
 foreach($key in 0..255) {
  $c=New-Object Sea2.Prototype.ConfirmationKeyboard
  if(!$initial){$null=$c.Key(9)}
  $expected=$null
  if($key-eq13){$expected=$initial}
  elseif($key-eq27-or$key-eq110-or$key-eq78){$expected=$false}
  elseif($key-eq121-or$key-eq89){$expected=$true}
  $result=$c.Key($key)
  if($null-eq$expected){if($null-ne$result){throw "Unexpected completion $key"}}
  elseif($null-eq$result-or$result-ne$expected){throw "Wrong completion $key"}
  $selected=$initial
  if($key-eq9-or($key-ge28-and$key-le31)){$selected=!$initial}
  if($c.YesSelected-ne$selected){throw "Wrong navigation $key"}
  $c.Reset();if(!$c.YesSelected){throw 'Reset'}
  $n+=3
 }
}
if($n-ne1536){throw "Count $n"}
Write-Output "PASS ConfirmationKeyboard $n assertions/all256keys*twochoices/Enter/Esc/Y/N/4directions+Tab/reset/unsupported-no-submit; modern compatibility not original RNG/input timing"
