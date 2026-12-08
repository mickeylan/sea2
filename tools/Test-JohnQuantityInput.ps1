$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnQuantityInput.cs
$q=[Sea2.Prototype.JohnQuantityInput]::new(27)
if($q.Value-ne0-or$q.Confirmed){throw 'Source initial0'}
foreach($key in @(27,0,32)){if($q.Key($key)-or$q.Value-ne0-or$q.Confirmed){throw 'Esc/NUL/Space must not confirm/cancel'}}
[void]$q.Key(49);if($q.Value-ne1){throw 'Digit1'};[void]$q.Key(13);if(!$q.Confirmed-or$q.Value-ne1-or$q.Key(50)){throw 'Positive confirmation/final'}
$q=[Sea2.Prototype.JohnQuantityInput]::new(27);[void]$q.Key(48);[void]$q.Key(13);if(!$q.Confirmed-or$q.Value-ne0){throw '0+Enter legitimate zero'}
$q=[Sea2.Prototype.JohnQuantityInput]::new(27);[void]$q.Key(50);[void]$q.Key(56);[void]$q.Key(13)
if($q.Value-ne0-or$q.Confirmed-or$q.RangeRestarts-ne1){throw '28 >27 must restart to0, NOT clamp27'}
[void]$q.Key(63);if($q.Value-ne27){throw '? selects maximum'};[void]$q.Key(44);if($q.Value-ne-27){throw 'Comma sign toggle'}
[void]$q.Key(13);if($q.Value-ne0-or$q.Confirmed-or$q.RangeRestarts-ne2){throw 'Negative restart'}
[void]$q.Key(63);[void]$q.Key(62);if($q.Value-ne0){throw '> clear'}
# Source checks product >=99999990 before adding lastdigit: 9999999 then0 becomes99999999, not99999990.
foreach($negative in @($false,$true)){
 $q=[Sea2.Prototype.JohnQuantityInput]::new(99999999);[void]$q.Key(57);if($negative){[void]$q.Key(44)}
 for($i=0;$i-lt6;$i++){[void]$q.Key(57)};[void]$q.Key(48)
 $want=99999999;if($negative){$want=-99999999};if($q.Value-ne$want){throw "Source before-digit saturation $negative"}
}
$checks=0
for($value=0;$value-le80;$value++){
 $q=[Sea2.Prototype.JohnQuantityInput]::new(80)
 foreach($ch in $value.ToString().ToCharArray()){[void]$q.Key([int]$ch)}
 [void]$q.Key(13);if(!$q.Confirmed-or$q.Value-ne$value){throw "Direct quantity$value"};$checks++
}
foreach($op in @(42,47,43,45,61)){$q=[Sea2.Prototype.JohnQuantityInput]::new(27);$refused=$false;try{[void]$q.Key($op)}catch{$refused=$_.Exception.Message.Contains('calculator')};if(!$refused-or$q.Value-ne0-or$q.Confirmed){throw "Unclosed operator$op"}}
Write-Output "PASS source5597/592A direct keyboard: $checks quantities0..80/digit1Enter/zeroEnter/ignoredEsc/signedappend/before-digit saturation/2range restarts/5unclosed operators refused; no RNG/economics/normalUI"
