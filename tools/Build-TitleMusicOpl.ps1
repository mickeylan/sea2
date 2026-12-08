$ErrorActionPreference='Stop'
$compiler='D:/mingw-w64/bin/g++.exe'
if(!(Test-Path $compiler)){throw 'Existing MinGW64 compiler required; do not install automatically'}
$folder='Assets/Plugins/x86_64'
[IO.Directory]::CreateDirectory($folder)|Out-Null
& $compiler -std=c++14 -O2 -shared -static-libgcc -static-libstdc++ tools/TitleMusicOpl.cpp tools/third_party/ymfm/ymfm_opl.cpp tools/third_party/ymfm/ymfm_adpcm.cpp tools/third_party/ymfm/ymfm_pcm.cpp -o "$folder/Sea2TitleOpl.dll"
if($LASTEXITCODE-ne0){throw "Title YM3812 plugin compile exit=$LASTEXITCODE"}
# Keep the upstream license adjacent to the redistributable plugin.
Copy-Item tools/third_party/ymfm/LICENSE "$folder/YMFM-LICENSE.txt" -Force
Write-Output 'PASS runtime YM3812 Windows x64 plugin built; no original program executed'
