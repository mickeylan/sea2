$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'Assets/Scripts/TitleMusicSequencer.cs'
function Require($ok, $message) { if (-not $ok) { throw $message } }
Require (Test-Path -LiteralPath $source) 'missing sequencer source'
Add-Type -Path $source
$cases = @(
  @{ Id=18; Bank='Assets/Resources/Audio/title18.bank'; Seq='scene-18-title-one-repeat.seq'; Frame=1963008; Count=4751 },
  @{ Id=2; Bank='Assets/StreamingAssets/OriginalCity/scene-music-2.bytes'; Seq='scene-02-early-slot1-one-repeat.seq'; Frame=5053611; Count=31791 },
  @{ Id=11; Bank='Assets/StreamingAssets/OriginalCity/scene-music-11.bytes'; Seq='scene-11-john-city-one-repeat.seq'; Frame=6923435; Count=29578 },
  @{ Id=20; Bank='Assets/StreamingAssets/OriginalCity/scene-music-20.bytes'; Seq='scene-20-facility-slot1-one-repeat.seq'; Frame=3568982; Count=8091 },
  @{ Id=16; Bank='Assets/StreamingAssets/OriginalCity/scene-music-16.bytes'; Seq='scene-16-facility-slot5-one-repeat.seq'; Frame=5671424; Count=2459 }
)
function Capture([byte[]]$bank,[long[]]$cuts) {
  $s = New-Object Sea2.Prototype.TitleMusicSequencer (,$bank)
  $out = New-Object 'System.Collections.Generic.List[string]'
  $cb = [Action[int,int]] { param($r,$v) $out.Add("$r,$v") }
  foreach ($cut in $cuts) { $s.AdvanceTo($cut,$cb) }
  return @($s,$out)
}
foreach($case in $cases) {
  $bank=[IO.File]::ReadAllBytes((Join-Path $root $case.Bank))
  $seq=[IO.File]::ReadAllBytes((Join-Path $root ('Builds/SceneMusicAudio/'+$case.Seq)))
  Require ($bank.Length -lt 4096) "resource $($case.Id) bank resembles register capture"
  $one=Capture $bank @($case.Frame)
  Require ($one[0].ResourceId -eq $case.Id) "resource identity $($case.Id)"
  Require ($one[1].Count -eq $case.Count) "resource $($case.Id): expected $($case.Count), got $($one[1].Count)"
  for($i=0;$i -lt $case.Count;$i++) {
    $at=16+8*$i; $r=[BitConverter]::ToUInt16($seq,$at+4); $v=$seq[$at+6]
    Require ($one[1][$i] -eq "$r,$v") "resource $($case.Id) prefix mismatch at $i"
  }
  $chunk=Capture $bank @(0,1,[long]($case.Frame/3),[long]($case.Frame*2/3),$case.Frame)
  Require (($chunk[1]-join ';') -ceq ($one[1]-join ';')) "resource $($case.Id) chunk invariance"
  $longFrame=[long]($case.Frame*4)
  $many=Capture $bank @($longFrame)
  Require ($many[0].RepeatCount -ge 5) "resource $($case.Id) fewer than five FF traversals"
  $manyChunk=Capture $bank @(1,$case.Frame,[long]($case.Frame*2),[long]($case.Frame*3),$longFrame)
  Require (($manyChunk[1]-join ';') -ceq ($many[1]-join ';')) "resource $($case.Id) long chunk invariance"
  $bad=[byte[]]$bank.Clone(); $bad[$bad.Length-1]=$bad[$bad.Length-1] -bxor 1
  $rejected=$false;try{[void](New-Object Sea2.Prototype.TitleMusicSequencer (,$bad))}catch{$rejected=$true}
  Require $rejected "resource $($case.Id) unauthenticated mutation accepted"
  Write-Host "PASS resource$($case.Id): exact $($case.Count) writes; repeats=$($many[0].RepeatCount); identity=$($one[0].ResourceId)"
}
Require ([Sea2.Prototype.TitleMusicSequencer]::NativeFrameForIrq(5943) -eq 1014272) 'IRQ ceil mapping'
