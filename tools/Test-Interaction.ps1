param([int]$Width = 1280, [int]$Height = 800, [switch]$TraceSelfTest)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$player = Join-Path $root 'Builds/Windows/Sea2.exe'
if (-not (Test-Path -LiteralPath $player)) { throw 'Build Windows first.' }
$out = Join-Path $root ("Builds/Interaction-{0}x{1}/{2}" -f $Width, $Height, [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force -Path $out | Out-Null
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Sea2WindowInput {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
}
'@
[Sea2WindowInput]::SetProcessDPIAware() | Out-Null
$script:window = [IntPtr]::Zero
$script:captures = 0
$script:stateChecks = 0
$expectedStates = @{
    '00-title' = @{ front='Menu'; area='Harbor'; supply='0' }
    '00-load-pending' = @{ front='Menu'; notice='ui.front.load_pending'; supply='0' }
    '00-characters' = @{ front='Characters'; character='0' }
    '00-selection-cancelled' = @{ front='Menu'; supply='0' }
    '00-character4' = @{ front='Details'; character='4' }
    '00-details-cancelled' = @{ front='Characters'; character='4' }
    '01-initial' = @{ front='Harbor'; character='4'; area='Harbor'; pending='None'; x='48'; y='69'; supply='0'; day='1'; steps='0' }
    '02-empty-departure' = @{ area='Harbor'; pending='None'; x='48'; y='69'; supply='0'; message='message.supply.required' }
    '03-modal-movement-blocked' = @{ area='Harbor'; pending='Depart'; x='48'; y='69'; supply='100'; steps='0' }
    '04-cancelled' = @{ area='Harbor'; pending='None'; x='48'; y='69'; supply='100'; steps='0' }
    '05-sea' = @{ area='Sea'; pending='None'; x='48'; y='50'; supply='99'; steps='0' }
    '06-return-cancelled' = @{ area='Sea'; pending='None'; x='48'; y='49'; supply='99'; steps='1' }
    '07-returned' = @{ area='Harbor'; pending='None'; x='48'; y='69'; supply='99'; day='1'; steps='1' }
    '08-occupancy-collision' = @{ area='Harbor'; x='46'; y='65'; supply='99'; message='message.blocked' }
    '09-building-collision' = @{ area='Harbor'; x='44'; y='57'; message='message.blocked' }
    '10-north-boundary' = @{ area='Harbor'; x='46'; y='0'; message='message.blocked' }
    '11-northwest-camera-clamp' = @{ area='Harbor'; x='0'; y='0'; message='message.blocked' }
}
function Wait-State([string]$name) {
    if (-not $expectedStates.ContainsKey($name)) { throw "Unknown state checkpoint: $name" }
    $deadline = [DateTime]::UtcNow.AddSeconds(3)
    $last = ''
    do {
        $states = [regex]::Matches((Get-Content -LiteralPath $log -Raw), 'Sea2 state: ([^\r\n]+)')
        if ($states.Count -gt 0) { $last = $states[$states.Count-1].Groups[1].Value }
        $matches = $true
        foreach ($key in $expectedStates[$name].Keys) {
            if ((';' + $last).IndexOf(';' + $key + '=' + $expectedStates[$name][$key] + ';', [StringComparison]::Ordinal) -lt 0) { $matches = $false; break }
        }
        if ($matches) { $script:stateChecks++; return }
        Start-Sleep -Milliseconds 100
    } while ([DateTime]::UtcNow -lt $deadline)
    throw "State assertion failed at $name; observed: $last"
}
if ($TraceSelfTest) {
    $log = Join-Path $out 'trace-fixture.log'
    foreach ($name in $expectedStates.Keys) {
        $fields = @($expectedStates[$name].GetEnumerator() | ForEach-Object { $_.Key + '=' + $_.Value }) -join ';'
        Set-Content -LiteralPath $log -Value ('Sea2 state: ' + $fields + ';') -Encoding UTF8
        Wait-State $name
    }
    if ($script:stateChecks -ne 17) { throw 'Expected 17 positive checkpoints.' }
    $rejected = 0
    foreach ($bad in @('', 'Sea2 state: area=Harbor;pending=None;x=48;y=50;supply=99;steps=0;',
        "Sea2 state: area=Sea;pending=None;x=48;y=50;supply=99;steps=0;`nSea2 state: area=Harbor;pending=Depart;x=48;y=69;supply=100;steps=0;")) {
        Set-Content -LiteralPath $log -Value $bad -Encoding UTF8
        try { Wait-State '05-sea' } catch { if ($_.Exception.Message.StartsWith('State assertion failed')) { $rejected++ } else { throw } }
    }
    try { Wait-State 'unknown' } catch { if ($_.Exception.Message.StartsWith('Unknown state checkpoint')) { $rejected++ } else { throw } }
    if ($rejected -ne 4 -or $script:stateChecks -ne 17) { throw 'Trace checker accepted absent/wrong/stale state or unknown checkpoint.' }
    Write-Output 'PASS interaction trace self-test: 17 accepted checkpoints, 4 rejected absent/wrong/stale/unknown states; no player or input started'
    return
}
$cursor = New-Object Sea2WindowInput+Point
[Sea2WindowInput]::GetCursorPos([ref]$cursor) | Out-Null
function Focus-Game {
    if ($process.HasExited) { throw 'Test player exited unexpectedly.' }
    [Sea2WindowInput]::SetForegroundWindow($script:window) | Out-Null
    Start-Sleep -Milliseconds 150
    if ([Sea2WindowInput]::GetForegroundWindow() -ne $script:window) {
        throw 'Cannot focus test player; refusing to send input to another window.'
    }
}
function Press-Key([byte]$key) {
    Focus-Game
    try {
        [Sea2WindowInput]::keybd_event($key, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 45
    } finally { [Sea2WindowInput]::keybd_event($key, 0, 2, [UIntPtr]::Zero) }
    Start-Sleep -Milliseconds 250
}
function Click-Game([int]$x, [int]$y) {
    Focus-Game
    $rect = New-Object Sea2WindowInput+Rect
    if (-not [Sea2WindowInput]::GetClientRect($script:window, [ref]$rect)) { throw 'Client rectangle unavailable.' }
    $point = New-Object Sea2WindowInput+Point
    $point.X = [int]($x * ($rect.Right - $rect.Left) / 1280)
    $point.Y = [int]($y * ($rect.Bottom - $rect.Top) / 800)
    if (-not [Sea2WindowInput]::ClientToScreen($script:window, [ref]$point)) { throw 'Client coordinate conversion failed.' }
    [Sea2WindowInput]::SetCursorPos($point.X, $point.Y) | Out-Null
    # Let the player's input update observe the new pointer position before
    # pressing; a click at the previous position must not masquerade as success.
    Start-Sleep -Milliseconds 150
    try {
        [Sea2WindowInput]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 90
    } finally { [Sea2WindowInput]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero) }
    Start-Sleep -Milliseconds 500
}
function Capture-Game([string]$name) {
    Focus-Game
    $stateFailure = $null
    try { Wait-State $name } catch { $stateFailure = $_ }
    # Preserve the failing picture and stop here rather than running the rest
    # of the route with invalid preconditions.

    $rect = New-Object Sea2WindowInput+Rect
    [Sea2WindowInput]::GetClientRect($script:window, [ref]$rect) | Out-Null
    $point = New-Object Sea2WindowInput+Point
    [Sea2WindowInput]::ClientToScreen($script:window, [ref]$point) | Out-Null
    $bitmap = New-Object System.Drawing.Bitmap(($rect.Right - $rect.Left), ($rect.Bottom - $rect.Top))
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.CopyFromScreen($point.X, $point.Y, 0, 0, $bitmap.Size)
        $bitmap.Save((Join-Path $out ($name + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $graphics.Dispose(); $bitmap.Dispose() }
    $script:captures++
    if ($stateFailure) { throw $stateFailure }
}
$process = $null
try {
    $log = Join-Path $out 'player.log'
    # Old artifacts must not make an aborted run look complete.
    foreach ($old in (Get-ChildItem -LiteralPath $out -File)) {
        if ($old.Name -match '^\d\d-.*\.png$|^player\.log$|^completed\.json$') { Remove-Item -LiteralPath $old.FullName }
    }
    $started = [DateTime]::UtcNow
    $process = Start-Process -FilePath $player -ArgumentList @('-screen-width', $Width, '-screen-height', $Height,
        '-screen-fullscreen', '0', '-sea2InputTrace', '-logFile', ('"' + $log + '"')) -PassThru
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw 'Test player failed to start.' }
        if ($process.MainWindowHandle -ne [IntPtr]::Zero) { $script:window = $process.MainWindowHandle; break }
    }
    if ($script:window -eq [IntPtr]::Zero) { throw 'Player window not found.' }
    $ready = $false
    for ($i = 0; $i -lt 120; $i++) {
        if ($process.HasExited) { throw 'Player exited before input readiness.' }
        if ((Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -SimpleMatch 'Sea2 input ready' -Quiet)) {
            $ready = $true; break
        }
        Start-Sleep -Milliseconds 250
    }
    if (-not $ready) { throw 'Player did not signal input readiness in 30 seconds.' }
    Start-Sleep -Milliseconds 500 # Allow the ready camera/UI to render a frame.
    # Exercise the normal menu, not a diagnostic bypass. These captures need
    # visual state review: OS delivery alone is not a behavioral assertion.
    Capture-Game '00-title'
    Press-Key 13 # Continue: explicit not-implemented notice, no save access
    Capture-Game '00-load-pending'
    Press-Key 40 # Down -> New voyage
    Press-Key 13
    Capture-Game '00-characters'
    Press-Key 27 # Cancel selection -> menu
    Capture-Game '00-selection-cancelled'
    Click-Game 640 300 # New voyage via pointer
    Click-Game 240 495 # Slot 4: Pi-yede Kang-di, not another character
    Capture-Game '00-character4'
    Press-Key 27 # Details -> selection, preserves highlighted slot
    Capture-Game '00-details-cancelled'
    Press-Key 13 # Open details again
    Click-Game 840 605 # Explicit technical-harbor preview, not original initialization
    Capture-Game '01-initial'
    Press-Key 69 # E: reject empty departure
    Capture-Game '02-empty-departure'
    Click-Game 1100 325 # Fill via real pointer
    Press-Key 69 # E: prompt
    Press-Key 87 # W: must not move through modal
    Capture-Game '03-modal-movement-blocked'
    Press-Key 27 # Escape: cancel
    Capture-Game '04-cancelled'
    Click-Game 1100 380 # Request departure via pointer
    Click-Game 450 420 # Confirm via pointer
    Capture-Game '05-sea'
    Press-Key 87 # W: approach beacon
    Press-Key 69 # E: return prompt
    Click-Game 780 420 # Cancel via pointer
    Capture-Game '06-return-cancelled'
    Press-Key 69
    Press-Key 13 # Enter: confirm return
    Capture-Game '07-returned'
    # Initial dock (48,69) -> (48,66) -> west to occupied footprint (45,64).
    for ($i=0; $i -lt 3; $i++) { Press-Key 87 }
    for ($i=0; $i -lt 2; $i++) { Press-Key 65 }
    Press-Key 87
    Press-Key 65 # (45,65) blocked by occupancy centered at (44,64)
    Capture-Game '08-occupancy-collision'
    # x=46 is a street, not a building column. Approach the facade from
    # (44,57): (44,56) is a building tile and must reject both north attempts.
    for ($i=0; $i -lt 8; $i++) { Press-Key 87 }
    for ($i=0; $i -lt 2; $i++) { Press-Key 65 }
    for ($i=0; $i -lt 2; $i++) { Press-Key 87 }
    Capture-Game '09-building-collision'
    # Return to the vertical street, walk past the north edge, then west edge.
    for ($i=0; $i -lt 2; $i++) { Press-Key 68 }
    for ($i=0; $i -lt 59; $i++) { Press-Key 87 }
    Capture-Game '10-north-boundary'
    for ($i=0; $i -lt 48; $i++) { Press-Key 65 }
    Capture-Game '11-northwest-camera-clamp'
    [PSCustomObject]@{
        status = 'captured-awaiting-visual-review'
        startedUtc = $started.ToString('o')
        completedUtc = [DateTime]::UtcNow.ToString('o')
        processId = $process.Id
        requestedWidth = $Width
        requestedHeight = $Height
        screenshots = $script:captures
        stateAssertions = $script:stateChecks
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'completed.json') -Encoding UTF8
    Write-Output ("PASS interaction state sequence: {0} runtime-state assertions and {1} screenshots in {2}; real OS keyboard/pointer only while owned player foreground; visual review still required" -f $script:stateChecks, $script:captures, $out)
} finally {
    if ($process -and -not $process.HasExited) {
        $null = $process.CloseMainWindow()
        if (-not $process.WaitForExit(5000)) { $process.Kill() }
    }
    [Sea2WindowInput]::SetCursorPos($cursor.X, $cursor.Y) | Out-Null
}
