$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')
$dir=[IO.Path]::GetFullPath('Builds/JohnTradeScreenValidation')
[IO.Directory]::CreateDirectory($dir)|Out-Null
$started=[DateTime]::UtcNow
$p=Start-Process -FilePath $exe -ArgumentList @('-sea2HarborTest','-sea2TradeScreenTest','-sea2TradeScreenCapture',$dir,'-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',($dir+'/player.log')) -PassThru
if(!$p.WaitForExit(45000)){throw "Conditional trade Player timeout, pendingPID=$($p.Id)"}
$path=Join-Path $dir 'player.log'
if(!(Test-Path $path) -or (Get-Item $path).LastWriteTimeUtc -lt $started){throw 'Missing fresh trade log'}
$log=[IO.File]::ReadAllText($path)
if($p.ExitCode -ne 0){$log -split "`n"|Where-Object{$_ -match 'FAILED|Exception|Error'}|Write-Output;throw "Trade Player exit=$($p.ExitCode)"}
if(!$log.Contains('PASS JOHN_TRADE_CONDITIONAL')){throw 'Missing conditional trade GPU assertion'}
$shot=Join-Path $dir 'conditional-trade-screen.png'
if(!(Test-Path $shot) -or (Get-Item $shot).LastWriteTimeUtc -lt $started){throw 'Missing fresh trade screenshot'}
$log -split "`n"|Where-Object{$_ -match 'PASS JOHN_TRADE'}|Write-Output
Write-Output 'PASS Test-JohnTradePlayer exit0/fresh640x480 screenshot and GPU307200RGB exact; conditional eligible1 fixture, NOT initialJohn event admission'
