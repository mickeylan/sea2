$ErrorActionPreference='Stop'
Add-Type -Path Assets/Scripts/JohnQuantityInput.cs
$routes=@(
 @('2+3=',5),@('2+3*4=',14),@('2*3+4=',10),@('20/3=',6),@('20/0=',0),
 @('2+-3=',-1),@('2+*3=',6),@('2*/3=',0),@('8-2-1=',5),@('2+3==',5),
 @('2+3=4',4),@('2+3=',5),@('5,2',-52),@('2+3>4=',4),@('99999999+1=',99999999),
 @('99999999,*2=',-99999999),@('2+3',2),@('2*3',3),@('2+0=',2),@('2-2=',0),
 @('1-2*3+8=',3),@('7/2*3=',9),@('2+3*4-5/2=',12),@('2++3=',5),@('2*=3=',3),@('2+3.',5),@("2+3=?`r",5),@("2+3=,`r",5)
)
$checks=0
foreach($route in $routes){
 $q=[Sea2.Prototype.JohnQuantityInput]::new(99999999,$true)
 foreach($ch in $route[0].ToCharArray()){if(!$q.Key([int]$ch)){throw "Key refused in $($route[0])"}}
 # Pending Enter is not implicit equals:590E chooses nonzero total, otherwise current.
 $expected=[int]$route[1]
 if(!$route[0].EndsWith('=')-and$expected-ge0){[void]$q.Key(13)}
 if($expected-lt0){if($q.Value-ne$expected){throw "Signed display $($route[0]): $($q.Value) != $expected"};[void]$q.Key(13);if($q.Confirmed-or$q.Value-ne0-or$q.RangeRestarts-ne1){throw 'Negative range restart'}}
 elseif($q.Value-ne$expected){throw "Source calculator $($route[0]): $($q.Value) != $expected"}
 $checks++
}
# Independent positive-domain arithmetic/precedence oracle, not production Apply.
for($a=0;$a-le20;$a++){for($b=0;$b-le20;$b++){for($c=0;$c-le10;$c++){
 $q=[Sea2.Prototype.JohnQuantityInput]::new(99999999,$true)
 foreach($ch in "$a+$b*$c=".ToCharArray()){[void]$q.Key([int]$ch)}
 $expected=$a+$b*$c
 if($q.Value-ne$expected){throw "Precedence $a+$b*$c=$($q.Value) !=$expected"}
 [void]$q.Key(13);if(!$q.Confirmed-or$q.Value-ne$expected-or$q.Key(49)){throw 'Confirmed freeze'};$checks++
}}}
$q=[Sea2.Prototype.JohnQuantityInput]::new(100,$true)
foreach($ch in '60+50='.ToCharArray()){[void]$q.Key([int]$ch)}
[void]$q.Key(13);if($q.Confirmed-or$q.RangeRestarts-ne1-or$q.Value-ne0){throw 'Range592A fresh calculator restart'}
[void]$q.Key(63);[void]$q.Key(13);if(!$q.Confirmed-or$q.Value-ne100){throw 'Maximum after restart'}
# Signed32 helper oracle uses decimal division + independent bit reinterpretation.
$apply=[Sea2.Prototype.JohnQuantityInput].GetMethod('Apply',[Reflection.BindingFlags]'Static,NonPublic')
$edges=@([int]::MinValue,-99999999,-65536,-1,0,1,65535,99999999,[int]::MaxValue)
foreach($left in $edges){foreach($right in $edges){foreach($op in @(0,42,43,45,47,61)){
 [long]$raw=$right
 switch($op){42{$raw=[long]$left*[long]$right}43{$raw=[long]$left+[long]$right}45{$raw=[long]$left-[long]$right}47{if($right-eq0){$raw=0}else{$raw=[long][decimal]::Truncate([decimal]$left/[decimal]$right)}}}
 $expected=[BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]($raw-band[long]4294967295)),0)
 $actual=$apply.Invoke($null,[object[]]@([int]$left,[int]$right,[int]$op))
 if($actual-ne$expected){throw "5465 wrap/signed helper $left/$right/$op actual$actual expected$expected"};$checks++
}}}
$q=[Sea2.Prototype.JohnQuantityInput]::new(100,$true)
foreach($ch in '2+'.ToCharArray()){[void]$q.Key([int]$ch)}
if($q.Key(27)){throw 'Esc is not cancel/confirm'}
foreach($ch in '*3='.ToCharArray()){[void]$q.Key([int]$ch)}
if($q.Value-ne2){throw 'Ignored Esc must reset consecutive-operator flag55ED'}
$sliderChecks=0
foreach($maximum in @(0,1,100,1000,21474836,21474837,99999999)){
 for($offset=0;$offset-le100;$offset++){
  $q=[Sea2.Prototype.JohnQuantityInput]::new($maximum,$true)
  $wrapped=[BitConverter]::ToInt32([BitConverter]::GetBytes([uint32](([long]$maximum*$offset)-band[long]4294967295)),0)
  $expected=[int][decimal]::Truncate([decimal]$wrapped/100)
  if(!$q.SliderOffset($offset)-or$q.Value-ne$expected-or$q.Confirmed){throw "Slider LOW32 before divide $maximum/$offset"};$sliderChecks++
 }
}
$q=[Sea2.Prototype.JohnQuantityInput]::new(100,$true)
foreach($ch in '2+'.ToCharArray()){[void]$q.Key([int]$ch)}
if(!$q.SliderOffset(20)){throw 'Slider admit'}
foreach($ch in '*3='.ToCharArray()){[void]$q.Key([int]$ch)}
if($q.Value-ne62){throw 'Slider must preserve total2 but reset consecutive flag:2+20*3=62'}
[void]$q.SliderOffset(40);[void]$q.Key(13)
if(!$q.Confirmed-or$q.Value-ne62-or$q.SliderOffset(1)){throw 'Slider entry only;Enter prefers prior total62;confirmed frozen'}
$q=[Sea2.Prototype.JohnQuantityInput]::new(100,$true)
if($q.SliderOffset(-1)-or$q.SliderOffset(101)-or$q.Value-ne0){throw 'Slider bounds atomic'}
if([Sea2.Prototype.JohnQuantityInput]::new(100).SliderOffset(20)){throw 'Direct-only callers not implicitly expanded'}
Write-Output "PASS source slider $sliderChecks signedLOW32-product-before-div100/both-endpoints/entry-only-preserved-total/consecutive-reset/frozen-and-invalid-refusal"
Write-Output "PASS source5597 opt-in calculator $checks transcripts/precedence+signed32edge cases/5465 division-zero-INTMINminus1/LOW32 product/operation replacement/period-equals/ignoredkeystate/Enter NOT implicit equals/range592A reset; direct callers unchanged; no drag or DOS input-phase claim"
