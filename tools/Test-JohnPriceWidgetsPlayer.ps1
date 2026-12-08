$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe');$dir=[IO.Path]::GetFullPath('Builds/JohnPriceWidgetsValidation');[void][IO.Directory]::CreateDirectory($dir)
$started=[DateTime]::UtcNow
$p=Start-Process -FilePath $exe -ArgumentList @('-sea2HarborTest','-sea2PriceWidgetsTest','-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',($dir+'/player.log')) -PassThru
if(!$p.WaitForExit(45000)){throw "Price widgets timeout pendingPID=$($p.Id)"}
$path=Join-Path $dir 'player.log';if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$started){throw 'Missing fresh widgets log'}
$log=[IO.File]::ReadAllText($path)
if($p.ExitCode-ne0){$log-split"`n"|Where-Object{$_-match'FAILED|Exception|Error'}|Write-Output;throw "Price widgets exit=$($p.ExitCode)"}
if(!$log.Contains('PASS JOHN_PRICE_WIDGETS frames5 each307200CPU+GPU')){throw 'Missing5-frameCPU+GPU assertion'}
foreach($name in @('market19-kao31','market19-restored','price-choice-yes','price-choice-no','price-choice-restored')){$shot=Join-Path $dir ($name+'-texture.png');if(!(Test-Path $shot)-or(Get-Item $shot).LastWriteTimeUtc-lt$started){throw "Missing fresh frame$name"}}
$log-split"`n"|Where-Object{$_-match'PASS JOHN_PRICE_WIDGETS'}|Write-Output
Write-Output 'PASS independent original price widgets Player5freshtextureframes/307200CPU+GPUeach; fixture not normalUI transaction/OS screenshot/strictscreen gate'
