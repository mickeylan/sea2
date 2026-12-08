$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnPortInput.cs')
$oracle=@'
public static class JohnPortInputOracle {
 public static long Check(byte[] b) {
  if(b.Length!=108)throw new System.Exception("Expected original 12x9 table");
  long n=0;
  for(int k=0;k<256;k++)for(int y=-1;y<=480;y++)for(int x=503;x<=640;x++) {
   int translated=k==32?13:k==22?47:k==20?42:k==2||k==45?43:k==25||k==43?61:k;
   int expected=-1;
   if(k!=0)for(int i=0;i<12;i++) {
    int p=i*9,l=System.BitConverter.ToInt16(b,p),t=System.BitConverter.ToInt16(b,p+2),r=System.BitConverter.ToInt16(b,p+4),d=System.BitConverter.ToInt16(b,p+6);
    if(translated==b[p+8]||(x>=l&&x<=r&&y>=t&&y<=d)){expected=i;break;}
   }
   if(Sea2.Prototype.JohnPortInput.Hit(k,x,y)!=expected)throw new System.Exception("input mismatch "+k+","+x+","+y);n++;
  }
  for(int k=0;k<256;k++) {
   int expected=k==22?8:k==20?9:k==2||k==45?10:k==25||k==43?11:k==47?8:k==42?9:k==61?11:k==56?0:k==54?1:k==50?2:k==52?3:k==30?4:k==28?5:k==31?6:k==29?7:-1;
   if(Sea2.Prototype.JohnPortInput.Hit(k,-32768,-32768)!=expected)throw new System.Exception("outside key "+k);n++;
  }
  return n;
 }
}
'@
$b=[IO.File]::ReadAllBytes('Builds/UserInteractionEvidence/local-ds-a59e-rectangles.bin')
$sha=[Security.Cryptography.SHA256]::Create()
# The oracle input is bound directly to the approved MAIN, not production constants.
$f=[IO.File]::OpenRead('F:/test/DHH2/MAIN.EXE')
try {
 $actual=$sha.ComputeHash($f)
 if([BitConverter]::ToString($actual).Replace('-','').ToLowerInvariant() -ne '16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'){throw 'MAIN identity'}
 $f.Position=0x3d350+0xa59e
 for($i=0;$i -lt 108;$i++){if($f.ReadByte() -ne $b[$i]){throw "Original rectangle byte $i"}}
} finally {$f.Dispose();$sha.Dispose()}
Add-Type -TypeDefinition ($source+"`n"+$oracle)
$n=[JohnPortInputOracle]::Check($b)
Write-Output "PASS JohnPortInput $n independent raw-table key/coordinate cases; F1-F4/aliases/Enter-hover/Space/first-match/borders/NUL; NOT BIOS timing/RNG/native-input certification"
