param(
    [ValidateSet('Static', 'Prepare', 'Build', 'Smoke')]
    [string]$Stage = 'Build',
    [Alias('Unity')]
    [string]$Editor = 'D:\Program Files\Tuanjie Hub\editor\2022.3.62t19\Editor\Tuanjie.exe',
    [ValidateRange(320, 16384)] [int]$ScreenWidth = 1280,
    [ValidateRange(240, 16384)] [int]$ScreenHeight = 800
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs') | Out-Null
# Isolate Add-Type compilations so the kernel can be tested independently and
# then recompiled with the gameplay consumer without duplicate loaded types.
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-Engine.ps1')
if ($LASTEXITCODE -ne 0) { throw "Engine test exit $LASTEXITCODE" }
& (Join-Path $PSScriptRoot 'Test-Model.ps1')
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-OriginalCity.ps1')
if ($LASTEXITCODE -ne 0) { throw "Original city rule test exit $LASTEXITCODE" }
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnPortInput.ps1')
if ($LASTEXITCODE -ne 0) { throw "Original port input test exit $LASTEXITCODE" }
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnCityNpcText.ps1')
if ($LASTEXITCODE -ne 0) { throw "Remaining NPC text test exit $LASTEXITCODE" }
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnNpcInactive.ps1')
if ($LASTEXITCODE -ne 0) { throw "Inactive NPC reset test exit $LASTEXITCODE" }
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnNpcScheduler.ps1')
if ($LASTEXITCODE -ne 0) { throw "Active NPC scheduler test exit $LASTEXITCODE" }
& python 'tools/Test-JohnCityBackgroundY40.py'
if ($LASTEXITCODE -ne 0) { throw "Source GRAPH Y40 composition test exit $LASTEXITCODE" }
foreach ($suite in @('Test-OriginalGameTime.ps1', 'Test-OriginalSeaHeading.ps1', 'Test-OriginalBattleDispatch.ps1', 'Test-OriginalBattleTermination.ps1', 'Test-OriginalSeaWaitCounter.ps1', 'Test-OriginalBattleResultRoute.ps1', 'Test-OriginalWeatherBits.ps1', 'Test-OriginalSupplyArithmetic.ps1', 'Test-OriginalSupplyPass.ps1', 'Test-OriginalWeatherShipDamage.ps1', 'Test-OriginalShipRelease.ps1', 'Test-JohnCargoSale.ps1', 'Test-JohnSaleFlow.ps1', 'Test-JohnSaleCargoScreen.ps1', 'Test-JohnHagglingDecision.ps1', 'Test-JohnPortMessages.ps1', 'Test-JohnNegotiatedPurchase.ps1', 'Test-JohnCrewArithmetic.ps1', 'Test-JohnCrewFlow.ps1', 'Test-JohnCrewCareerSession.ps1', 'Test-JohnFacility1EventFlow.ps1', 'Test-JohnFacility1ServiceFlow.ps1', 'Test-JohnFacility1ServiceGift.ps1', 'Test-JohnFacility1Quantity.ps1', 'Test-JohnFacility1Appointment.ps1', 'Test-JohnFacility1Gift.ps1', 'Test-JohnFacility1RelationHint.ps1', 'Test-JohnFacility1InformationMenu.ps1', 'Test-JohnFacility1Resources.ps1', 'Test-JohnFacility1MenuScreen.ps1', 'Test-JohnNativePortResources.ps1', 'Test-JohnPortStorageResources.ps1', 'Test-JohnPortStorageScreen.ps1', 'Test-JohnPortStorageVisit.ps1', 'Test-JohnPortChatResources.ps1', 'Test-JohnPortChatPortraits.ps1', 'Test-JohnPortChatTableScreen.ps1', 'Test-JohnPortChatRoster.ps1', 'Test-JohnPortChatSelection.ps1', 'Test-JohnPortChatMenu.ps1', 'Test-JohnPortChatConversationScreen.ps1', 'Test-JohnPortChatVisit.ps1', 'Test-JohnPortChatInformation.ps1', 'Test-JohnPortChatInformationVisit.ps1', 'Test-JohnPortChatHiringScreen.ps1', 'Test-JohnPortChatHiringVisit.ps1', 'Test-JohnPortChatHiringConnected.ps1', 'Test-JohnCountryInformationVisit.ps1', 'Test-JohnNativePortMenu.ps1', 'Test-JohnNativePortText.ps1', 'Test-JohnNativePortVisit.ps1', 'Test-JohnNativePortTrainingVisit.ps1', 'Test-JohnNativePortTrainingConnected.ps1', 'Test-JohnNativeTrainingHostRandom.ps1', 'Test-JohnPriceChoicePointer.ps1', 'Test-JohnNativeTrainingPointer.ps1', 'Test-JohnNativeTrainingHostPointer.ps1', 'Test-JohnNativeTrainingDrag.ps1', 'Test-JohnRow5HostWaitMouse.ps1', 'Test-JohnPortPaletteState.ps1', 'Test-JohnDriverIrqClock.ps1', 'Test-JohnPaletteTransition.ps1', 'Test-JohnPortActivityEntry.ps1', 'Test-JohnWaitIndicator.ps1', 'Test-JohnWindowRestore.ps1', 'Test-JohnDirectionalWalking.ps1', 'Test-WindowsInformationAscii.ps1', 'Test-ReadableDigits.ps1', 'Test-JohnInformationClock.ps1', 'Test-JohnInformationNumbers.ps1', 'Test-JohnMoneyDisplay.ps1', 'Test-JohnInformationPortName.ps1', 'Test-JohnOrdinarySlot1Entry.ps1', 'Test-JohnOrdinaryGreeting11Screen.ps1', 'Test-JohnOrdinarySlot1Screen.ps1', 'Test-JohnSlot5BlockedVisit.ps1', 'Test-ConfirmationKeyboard.ps1', 'Test-GameViewport.ps1')) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $suite)
    if ($LASTEXITCODE -ne 0) { throw "$suite exit $LASTEXITCODE" }
}
foreach ($suite in @('Test-JohnProtagonistInformationText.ps1','Test-JohnProtagonistInformationScreen.ps1')) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $suite)
    if ($LASTEXITCODE -ne 0) { throw "$suite exit $LASTEXITCODE" }
}
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnSlot8Visit.ps1')
if ($LASTEXITCODE -ne 0) { throw "Original slot8 owner test exit $LASTEXITCODE" }
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnQuantityCalculator.ps1')
if ($LASTEXITCODE -ne 0) { throw "Source quantity calculator test exit $LASTEXITCODE" }
foreach ($row3Suite in @('Test-JohnFacility1Row3Resources.ps1','Test-JohnFacility1Row3Visit.ps1','Test-JohnRow3PaidVisit.ps1','Test-JohnRow3Menu.ps1','Test-JohnRow3OtherFleet.ps1','Test-JohnRow3Greeting.ps1','Test-JohnRow3OrdinaryGreeting.ps1','Test-JohnRow3OrdinaryBusiness.ps1','Test-JohnRow3GreetingExtended.ps1','Test-JohnRow3ExtendedOrdinary.ps1','Test-JohnFacility1Row5Resources.ps1','Test-JohnFacility1Row5Visit.ps1','Test-JohnRow5PoorVisit.ps1','Test-JohnRow5OpeningScreen.ps1','Test-JohnRow5OpeningVisit.ps1','Test-JohnRow5BlackjackCards.ps1','Test-JohnRow5BlackjackResources.ps1','Test-JohnRow5BlackjackScreen.ps1','Test-JohnRow5BlackjackSettlement.ps1','Test-JohnRow5BlackjackVisit.ps1','Test-JohnRow5DiceSettlement.ps1','Test-JohnRow5DiceScreen.ps1','Test-JohnRow5DiceHand.ps1','Test-JohnRow5DiceResources.ps1','Test-JohnRow5DiceStake.ps1','Test-JohnRow5DiceComparison.ps1','Test-JohnRow5DiceText.ps1','Test-JohnRow5DiceRoll.ps1','Test-JohnRow5DiceSelection.ps1','Test-JohnRow5DiceVisit.ps1')) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $row3Suite)
    if ($LASTEXITCODE -ne 0) { throw "$row3Suite exit $LASTEXITCODE" }
}
foreach ($crewSuite in @('Test-JohnCrewResources.ps1','Test-JohnCrewTableScreen.ps1','Test-JohnCrewDistributionVisit.ps1','Test-JohnCrewHireProjection.ps1','Test-JohnCrewHireDialogue.ps1','Test-JohnCrewHireVisit.ps1')) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $crewSuite)
    if ($LASTEXITCODE -ne 0) { throw "$crewSuite exit $LASTEXITCODE" }
}
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JohnGeneratedPortraits.ps1')
if ($LASTEXITCODE -ne 0) { throw "Generated portrait test exit $LASTEXITCODE" }
foreach ($resourceSuite in @('Test-JohnGeneratedPortraitComponents.py','Test-JohnDrinkResources.py')) {
    & python ("tools/" + $resourceSuite)
    if ($LASTEXITCODE -ne 0) { throw "$resourceSuite exit $LASTEXITCODE" }
}
foreach ($drinkSuite in @('Test-JohnDrinkCoordinates.ps1','Test-JohnDrinkDialogue.ps1','Test-JohnDrinkRumorRoute.ps1','Test-JohnDrinkPages.ps1','Test-JohnDrinkEventVisit.ps1','Test-JohnDrinkVisit.ps1')) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $drinkSuite)
    if ($LASTEXITCODE -ne 0) { throw "$drinkSuite exit $LASTEXITCODE" }
}
foreach ($serviceSuite in @('Test-JohnFacility1ServiceResources.py','Test-JohnServicePresentation.py','Test-JohnServiceCallbacks.py','Test-JohnServiceTable92Evidence.py','Test-JohnAppointmentStatusSource.py','Test-JohnSleepRouteSource.py','Test-JohnPortDailyReadySource.py','Test-JohnPortBlockFlagEvidence.py')) {
    & python ("tools/" + $serviceSuite)
    if ($LASTEXITCODE -ne 0) { throw "$serviceSuite exit $LASTEXITCODE" }
}
foreach ($serviceUiSuite in @('Test-JohnPortBlock.ps1','Test-JohnServiceRecordScreen.ps1','Test-JohnServiceAppointmentVisit.ps1','Test-JohnInventoryGiftVisit.ps1','Test-JohnAppointmentResultResources.ps1','Test-JohnServiceAppointmentResultVisit.ps1','Test-JohnServiceAppointmentInactive.ps1','Test-JohnServiceVisit.ps1','Test-JohnServiceStorySimple.ps1','Test-JohnServiceRefusal.ps1','Test-JohnServiceRefusalConnected.ps1','Test-JohnDailyFleetRoutes.ps1','Test-JohnPortDailyWeather.ps1','Test-JohnPortDayEnd.ps1','Test-JohnPortDailyInputs.ps1','Test-JohnPortDayCycle.ps1','Test-JohnPortActivityContinuation.ps1')) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $serviceUiSuite)
    if ($LASTEXITCODE -ne 0) { throw "$serviceUiSuite exit $LASTEXITCODE" }
}
# Static deliberately checks engine-independent code only. Engine compilation is
# measured by Prepare/Build, not by an obsolete editor's reference assemblies.
if ($Stage -eq 'Static') {
    Write-Output 'PASS Static: engine and model/original-text suites passed; run Prepare for Tuanjie adapter compilation'
    return
}
if (-not (Test-Path -LiteralPath $Editor)) { throw "Tuanjie editor not found: $Editor" }
$version = (Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion
if ($version -notmatch '^2022\.3\.62t19(?:_|$)') { throw "Expected Tuanjie 2022.3.62t19, found $version" }

function Quoted([string]$value) { '"' + $value + '"' }
function Run-Checked([string]$exe, [string[]]$arguments, [int]$seconds) {
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    if (-not $process.WaitForExit($seconds * 1000)) {
        $process.Kill()
        throw "Process timed out after $seconds seconds: $exe"
    }
    $process.Refresh()
    if ($process.ExitCode -ne 0) { throw "Process exit $($process.ExitCode): $exe; inspect the stage log in Logs" }
}

if ($Stage -eq 'Smoke') {
    $player = Join-Path $root 'Builds/Windows/Sea2.exe'
    if (-not (Test-Path -LiteralPath $player)) { throw 'Build Windows first; player is absent.' }
    $screens = Join-Path $root 'Builds/Validation'
    $log = Join-Path $root 'Logs/player-smoke.log'
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
    $started = [DateTime]::UtcNow
    Run-Checked $player @('-screen-width', $ScreenWidth.ToString(), '-screen-height', $ScreenHeight.ToString(), '-screen-fullscreen', '0',
        '-sea2SmokeDir', (Quoted $screens), '-logFile', (Quoted $log)) 90
    if (-not ((Get-Content -LiteralPath $log -Raw) -match 'PASS Sea2 Player smoke:')) { throw 'Player smoke PASS marker absent.' }
    foreach ($name in @('title', 'characters', 'character0', 'character1', 'character2', 'character3', 'character4', 'character5',
        'selection0', 'selection1', 'selection2', 'selection3', 'selection4', 'selection5',
        'character-confirm0', 'character-confirm1', 'character-confirm2', 'character-confirm3', 'character-confirm4', 'character-confirm5',
        'manual-name', 'manual-name-review', 'manual-name-saved',
        'harbor', 'confirmation', 'sea', 'returned')) {
        $image = Get-Item -LiteralPath (Join-Path $screens ($name + '.png'))
        if ($image.Length -le 1024 -or $image.LastWriteTimeUtc -lt $started) { throw "Fresh screenshot missing: $name" }
        # PNG IHDR dimensions: enforce requested physical resolution, independent
        # of original logical UI coordinates and source texture resolution.
        $png = [IO.File]::ReadAllBytes($image.FullName)
        $widthBytes = [byte[]]$png[16..19]; [Array]::Reverse($widthBytes)
        $heightBytes = [byte[]]$png[20..23]; [Array]::Reverse($heightBytes)
        if ([BitConverter]::ToUInt32($widthBytes, 0) -ne $ScreenWidth -or [BitConverter]::ToUInt32($heightBytes, 0) -ne $ScreenHeight) { throw "Wrong physical screenshot size: $name" }
    }
    Write-Output "PASS Windows Player smoke: exit 0, PASS marker and 27 fresh ${ScreenWidth}x${ScreenHeight} screenshots; visual/native-input/IME inspection still required"
    return
}

$method = if ($Stage -eq 'Prepare') { 'Prepare' } else { 'BuildWindows' }
$log = Join-Path $root ('Logs/tuanjie-' + $Stage.ToLowerInvariant() + '.log')
if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
Run-Checked $Editor @('-batchmode', '-nographics', '-quit', '-projectPath', (Quoted $root),
    '-executeMethod', ('Sea2.Prototype.Editor.PrototypeBuild.' + $method), '-logFile', (Quoted $log)) 600
$content = Get-Content -LiteralPath $log -Raw
if (-not $content.Contains('PASS Sea2 Prepare:') -or -not (Test-Path 'Assets/Scenes/Prototype.unity')) {
    throw 'Tuanjie scene preparation did not produce its PASS marker and scene.'
}
if ($Stage -eq 'Build') {
    if (-not $content.Contains('PASS Sea2 editor validation:') -or -not $content.Contains('PASS Sea2 Windows build:') `
        -or -not (Test-Path 'Builds/Windows/Sea2.exe')) { throw 'Windows build evidence incomplete.' }
}
Write-Output "PASS Tuanjie $Stage stage: exit 0 and stage-specific markers/artifacts"
