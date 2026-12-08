param([switch]$Row3,[switch]$Row5,[switch]$Row5Decline,[switch]$Row5Blackjack,[switch]$Row5Dice,[switch]$BankSuccess)
$ErrorActionPreference='Stop'
if($BankSuccess){if($Row5Dice){throw 'Bank success preserves fixed blackjack prefix without dice'};$Row3=[switch]$true;$Row5Blackjack=[switch]$true}
if($Row5Dice){$Row5Blackjack=[switch]$true}
if($Row5Blackjack){$Row5Decline=[switch]$true}
if($Row5Decline){$Row5=[switch]$true}
if(@(Get-Process Tuanjie,Sea2 -ErrorAction SilentlyContinue).Count){throw 'Existing editor/player present; serialize without terminating user processes'}
$folder=[IO.Path]::GetFullPath('Builds/FacilityClockedStoryValidation');[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder $(if($BankSuccess){'natural-bank-success.log'}elseif($Row5){'natural-row5.log'}elseif($Row3){'natural-row3.log'}else{'natural-booking.log'});$start=[DateTime]::UtcNow
$arguments=@('-facilityClockedStoryTest','-facilityNaturalBookingTest','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','-logFile',$log)
if($Row3){$arguments+='-facilityRow3Test'}
if($Row5){$arguments+='-facilityRow5Test'}
if($Row5Decline){$arguments+='-facilityRow5DeclineTest'}
if($Row5Blackjack){$arguments+='-facilityRow5BlackjackTest'}
if($Row5Dice){$arguments+='-facilityRow5DiceTest'}
if($BankSuccess){$arguments+='-facilityBankSuccessTest'}
$p=Start-Process -FilePath ([IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')) -ArgumentList $arguments -PassThru
if(!$p.WaitForExit(180000)){throw "Owned natural-booking test PID=$($p.Id) still pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh natural booking log'}
$text=[IO.File]::ReadAllText($log)
if(!$text.Contains('PASS FACILITY_READABLE_DIGITS actual-host-ten-digits/independent80rows/initial-two-money-bands2560pixels/noDS-RNGmutation/original-cell-coordinates')){throw 'Missing actual readable digits and independent money pixels'}
$text -split "`n"|Where-Object{$_ -match 'FACILITY_NATURAL|FACILITY_BLACKJACK_RESULT_MOUSE|FACILITY_DICE_WAIT_MOUSE|JOHN_CALENDAR_CONTINUED|FACILITY_ENTRANCE_RESULT|FACILITY_ENTRANCE_FAILED|Exception'}|Write-Output
if($p.ExitCode-ne0-or$text-match'FACILITY_ENTRANCE_FAILED|JOHN_ACTIVITY_RETURN_LIMIT|TITLE_MUSIC_FAILED|NullReferenceException'){throw "Natural booking Player failed exit=$($p.ExitCode)"}
$m=[regex]::Match($text,'MEASURE FACILITY_NATURAL_BOOKING_EXPIRED delay=([2-4]) nights=([2-4]) day=([0-9]+)')
if(!$m.Success-or$m.Groups[1].Value-ne$m.Groups[2].Value){throw 'Missing natural sharedrand3 delay and actual expiry nights'}
$nights=[int]$m.Groups[2].Value
foreach($marker in @('JOHN_ACTIVITY_RETURN_BEGIN sequence=','JOHN_ACTIVITY_RETURN_COMPLETE sequence=')){if([regex]::Matches($text,[regex]::Escape($marker)).Count-ne(17+$nights+[int]$Row3.IsPresent+[int]$Row5.IsPresent+[int]$BankSuccess.IsPresent)){throw "Missing source story15 + two service + natural sleep returns: $marker"}}
if([regex]::Matches($text,'PASS FACILITY_CLOCKED_RETURN slot=').Count-ne14-or[regex]::Matches($text,'PASS FACILITY_ACTUAL_ACCOMMODATION ').Count-ne(1+$nights)-or[regex]::Matches($text,'JOHN_CALENDAR_CONTINUED ').Count-ne(1+$nights)){throw 'Missing actual story/overnight/day-increment markers'}
if(!$text.Contains('PASS FACILITY_NATURAL_BOOKING actualstory-')-or!$text.Contains('FACILITY_ENTRANCE_RESULT pass=True')){throw 'Missing natural booking-ready end-to-end result'}
foreach($name in @('natural-booking-218.png','natural-booking-ready-result.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh booking capture $name"}}
if($Row3){
 if(!$text.Contains('PASS FACILITY_NATURAL_ROW3 source6B6F-3048-actual69TABLE86/')-or[regex]::Matches($text,'JOHN_ROW3_OPEN ').Count-ne1-or[regex]::Matches($text,'JOHN_ROW3_RETURN .*replies=1').Count-ne1){throw 'Missing actual row3 samefleet TABLE/reply/return marker'}
 foreach($name in @('natural-row3-table.png','natural-row3-reply.png','natural-row3-wait-indicator.png','natural-row3-parent.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh row3 capture $name"}}
 Write-Output 'PASS actual ordinaryMENU0F row3/source3048 genuine actor69TABLE86/6270 samefleet rand3 original86..88 ACK/796D/rebuiltTABLE/Esc/MENU0F/outer common return/fullDS-sharedRNG; NOT othercaptains MENU0C or wholeport'
}
if($Row5){
 if(!$text.Contains('PASS FACILITY_NATURAL_ROW5 source7701-')-or[regex]::Matches($text,'JOHN_ROW5_OPEN ').Count-ne1-or[regex]::Matches($text,'JOHN_ROW5_CANCEL_RETURN ').Count-ne1){throw 'Missing actual row5 selector/cancel/return markers'}
 foreach($name in @('natural-row5-menu.png','natural-row5-parent.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh row5 capture $name"}}
 Write-Output 'PASS actual row5 original GRAPH1B/selector/Esc-five796D-black-facility-palette-parent/outer return; NOT game rounds or source stack/scratchDS equivalence'
}
if($Row5Decline){
 if(!$text.Contains('PASS FACILITY_ROW5_INITIAL_DECLINES two-original-prompts-visible-keyboardNo/')){throw 'Missing actual two original game prompts/No-return assertions'}
 foreach($name in @('natural-row5-game0-prompt.png','natural-row5-game0-no-selected.png','natural-row5-game0-declined.png','natural-row5-game1-prompt.png','natural-row5-game1-no-selected.png','natural-row5-game1-declined.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh initial-decline capture $name"}}
 Write-Output 'PASS actual two original row5 initial game prompts/keyboard No/four796D waits/black-GRAPH1B-menu loop; NOT rounds or scratchDS equivalence'
}
if($Row5Blackjack){
 if(!$text.Contains('PASS FACILITY_ROW5_BLACKJACK actualnatural-money=')-or!$text.Contains('PASS FACILITY_BLACKJACK_RESULT_MOUSE source0397-0688-490B-59D7-507E/rightmouseAPI-ACK/middle-letter-refused/quantity-hitstand-replay-excluded/noRNG-nocharge')){throw 'Missing actual source0695 settlement/replay/return or0397 result507E mouse ACK and selector exclusion marker'}
 foreach($name in @('natural-blackjack-quantity.png','natural-blackjack-cards.png','natural-blackjack-result.png','natural-blackjack-replay-no.png','natural-blackjack-returned.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh blackjack capture $name"}}
 $stake=if($BankSuccess){50}else{10}
 if(!$text.Contains("/numeric10waits-beforestake$stake/")){throw 'Missing actual fixed stake assertion'}
 Write-Output "PASS actual source blackjack208rand52/stake$stake-numeric10waits/5998count40/dealer17orsix/0397result490B-507ErightmouseAPI/middle-refused/selectors-excluded/noRNG-nocharge/replayNo/GRAPH1B/outer city; NOT physical OS mouse, dice or every blackjack special"
}
if($Row5Dice){
 if(!$text.Contains('PASS FACILITY_ROW5_DICE actualnatural-money=')-or!$text.Contains('PASS FACILITY_ROW5_DICE_KEEP_NO visible4684-')-or!$text.Contains('PASS FACILITY_ROW5_DICE_REPLAY_YES same1BD0owner/twoRounds/')-or[regex]::Matches($text,'PASS FACILITY_DICE_WAIT_MOUSE source1C27-1C37-490B-59D7-507E/intro-left-result-rightAPI-ACK/middle-letter-refused/quantity-3359-keep-replay-excluded/exact-rand2-nocharge').Count-ne2){throw 'Missing actual source1BD0 settlement/replay/return or two natural dice intro/result mouse ACK markers'}
 foreach($name in @('natural-dice-intro.png','natural-dice-quantity.png','natural-dice-before-activity.png','natural-dice-hands.png','natural-dice-result.png','natural-dice-replay-no.png','natural-dice-returned.png','natural-dice-keep-no-selection.png','natural-dice-rerolled.png','natural-dice-replay-yes.png','natural-dice-replay-quantity.png','natural-dice-replay-before-activity.png','natural-dice-replay-hands.png','natural-dice-replay-result.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh dice capture $name"}}
 Write-Output 'PASS actual dice1BD0/numeric10waits/15F8/3359-release-then-fresh-activity/13E1-three-hands/keepYes-and-visibleNo/4684-keyboard-toggles-FF0C18-mutableGameData-five-rand6-reroll/source17E3-settlement/replayYes-sameowner-naturalturn-fullGameData-orderedRNG/replayNo-GRAPH1B/outer city; NOT all keep masks or dice domains'
}
if($BankSuccess){
 if(!$text.Contains('PASS FACILITY_NATURAL_BANK_SUCCESS genuine-fixed50-blackjack-earnings/no-cash-or-account-injection/deposit50-withdraw50/69-6A-67-and6C-6E-67/finalACK-only-economicwrites/independent-arithmetic-full65536DS-exactRNG/A4-commonreturn/three-independent2560pixel-money-rasters')-or!$text.Contains('PASS FACILITY_ROW5_BLACKJACK actualnatural-money=980->1030/')){throw 'Missing genuine earnings and successful bank roundtrip assertions'}
 foreach($name in @('natural-bank-deposit-quantity.png','natural-bank-deposit-finalwait.png','natural-bank-deposit-committed.png','natural-bank-withdraw-quantity.png','natural-bank-withdraw-finalwait.png','natural-bank-withdraw-committed.png','natural-bank-success-return.png')){$capture=Join-Path $folder $name;if(!(Test-Path $capture)-or(Get-Item $capture).LastWriteTimeUtc-lt$start){throw "Missing fresh positive bank capture $name"}}
 Write-Output 'PASS actual genuine fixed50 blackjack980to1030 -> deposit50/withdraw50 -> A4 completed commonreturn; finalACK-only writes/full65536DS bounds/exact transactionRNG/independent arithmetic; NOT physical OS mouse or whole bank'
}
Write-Output 'PASS actual continuous story -> pay10 booking -> 2..4 genuine overnight days -> ready tenACKs/finalFFFF -> pay10 result -> real city return; same mutable routes/sharedRNG. NOT monthboundary, other result domains or whole port acceptance.'
