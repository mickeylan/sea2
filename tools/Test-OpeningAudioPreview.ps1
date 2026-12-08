param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$player = Join-Path $root 'Builds/Windows/Sea2.exe'
$wav = Join-Path $root 'Builds/OpeningAudio/opening-scene-lifetime-conditional-ym3812.wav'
$expectedSha = 'aa5070a99366caf5c614ba80a5c6b6c478fb47bebf48dfffd64c9235527a840b'
if (-not (Test-Path -LiteralPath $player)) { throw 'Build Windows Player first.' }
if ((Get-Item -LiteralPath $wav).Length -ne 16126354 -or
    (Get-FileHash -LiteralPath $wav -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expectedSha) {
    throw 'Conditional opening WAV identity mismatch; do not substitute audio.'
}
$directory = Join-Path $root ('Builds/OpeningAudioPreviewValidation/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force -Path $directory | Out-Null
$log = Join-Path $directory 'player.log'
$process = Start-Process -FilePath $player -ArgumentList @('-screen-width','1280','-screen-height','800',
    '-screen-fullscreen','0','-sea2OpeningPreview','-sea2OpeningConditionalAudio','-sea2OpeningAudioSmoke',
    '-logFile',('"' + $log + '"')) -PassThru
if (-not $process.WaitForExit(45000)) { $process.Kill(); throw 'Conditional audio preview timed out45s.' }
$process.Refresh()
if ($process.ExitCode -ne 0) { throw "Conditional audio Player exit $($process.ExitCode); inspect $log" }
$content = Get-Content -LiteralPath $log -Raw
if ([regex]::IsMatch($content,'(?m)^FAIL(?:\s|:)') -or $content.Contains('Exception:')) {
    throw 'Player application assertion or exception present.'
}
$pattern = 'PASS Sea2 conditional opening audio smoke: irq=(\d+) dspSamples=(\d+) nonzero=(\d+) peak=([0-9.Ee+-]+) stopped=True; sourceSha=([0-9a-f]+)'
$matches = [regex]::Matches($content,$pattern)
if ($matches.Count -ne 1) { throw 'Exactly one audio mixer validation marker required.' }
$m = $matches[0]
$peak = [double]::Parse($m.Groups[4].Value,[Globalization.CultureInfo]::InvariantCulture)
if ([int]$m.Groups[1].Value -ne 4225 -or [long]$m.Groups[2].Value -le 48000 -or
    [long]$m.Groups[3].Value -le 48000 -or $peak -le 0.001 -or $peak -ge 1 -or
    $m.Groups[5].Value -ne $expectedSha) { throw 'Audio mixer evidence outside required bounds.' }
if ($content.Contains('Sea2 input ready')) { throw 'Ordinary frontend unexpectedly started.' }
Write-Output ("PASS conditional audio Windows Player: exit0; IRQ4225; mixerSamples=" + $m.Groups[2].Value +
    '; nonzero=' + $m.Groups[3].Value + '; peak=' + $m.Groups[4].Value + '; directory=' + $directory)
Write-Output 'Scope: three original fragments only; mixer buffer evidence, NOT speaker capture or complete1:1 opening.'
