param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path (Join-Path $root 'Assets/Scripts/OpeningPictureBank.cs')
$script:checks = 0
function Check([bool]$ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }; $script:checks++
}
function Sha([byte[]]$bytes) {
    $h=[Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($h.ComputeHash($bytes)).Replace('-','').ToLowerInvariant() } finally { $h.Dispose() }
}
function Reject([scriptblock]$action) {
    try { & $action } catch {
        $e=$_.Exception;while($e.InnerException){$e=$e.InnerException}
        if($e -is [ArgumentException]){$script:checks++;return};throw
    };throw 'FAIL:invalid bank or lookup accepted'
}
$folder=Join-Path $root 'Builds/OriginalUiEvidence'
[byte[]]$bytes=[IO.File]::ReadAllBytes((Join-Path $folder 'opening-picture-bank.bytes'))
$f=Get-Content -LiteralPath (Join-Path $folder 'opening-picture-bank.json') -Raw|ConvertFrom-Json
Check ($f.kind -eq 'complete-decoded-picture-bank-not-animation') 'not animation claim'
Check ($f.fields.Count -eq 107 -and $bytes.Length -eq 3226492) 'complete decoded picture count/length'
Check ((Sha $bytes) -eq $f.sha256 -and $f.sha256 -eq [Sea2.Prototype.OpeningPictureBank]::BankSha256) 'bank identity'
$bank=New-Object Sea2.Prototype.OpeningPictureBank(,$bytes)
$bytes[$bytes.Length-1]=255
foreach($a in $f.fields) {
    $p=$bank.Get($a.record,$a.picture)
    Check ($p.Width -eq $a.width -and $p.Height -eq $a.height -and $p.Id -eq $a.id) 'dimensions and stable resource ID'
    [byte[]]$pixels=$p.CopyIndices()
    Check ($pixels.Length -eq $a.length -and (Sha $pixels) -eq $a.sha256) 'all resource pixels match independent extraction'
    $pixels[0]=255
    Check ((Sha ($p.CopyIndices())) -eq $a.sha256) 'returned pixels cannot mutate bank'
}
Reject {New-Object Sea2.Prototype.OpeningPictureBank(,$null)}
Reject {New-Object Sea2.Prototype.OpeningPictureBank(,(New-Object byte[] 12))}
Reject {New-Object Sea2.Prototype.OpeningPictureBank(,$bytes)}
Reject {$bank.Get(-1,0)}
Reject {$bank.Get(14,0)}
Reject {$bank.Get(0,-1)}
Reject {$bank.Get(0,65536)}
Reject {$bank.Get(0,65535)}
[byte[]]$bytes=[IO.File]::ReadAllBytes((Join-Path $folder 'opening-picture-bank.bytes'))
$bytes[0]=0
Reject {New-Object Sea2.Prototype.OpeningPictureBank(,$bytes)}
Write-Output "PASS C# opening picture bank:$script:checks assertions;107resources;identity/immutable storage/invalid inputs;NOT scene animation"
