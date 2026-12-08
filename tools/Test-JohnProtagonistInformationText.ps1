$ErrorActionPreference='Stop'
$production=([IO.File]::ReadAllText('Assets/Scripts/JohnMoneyDisplay.cs')+[IO.File]::ReadAllText('Assets/Scripts/JohnProtagonistInformationText.cs')) -replace '(?m)^using [^;]+;\r?\n',''
$check=@'
using System;
using System.Text;
using Sea2.Prototype;
public static class ProtagonistTextOracle {
 static long checks;
 static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static string S(byte[] b){return Encoding.ASCII.GetString(b);}
 public static long Run(){
  byte[] ds=new byte[65536];byte[][] menu={new byte[]{65},new byte[]{66},new byte[]{67}},countries={new byte[]{68},new byte[]{69},new byte[]{70},new byte[]{71},new byte[]{72},new byte[]{73}};
  for(ulong raw=0;raw<=0xffffffffUL;raw+=65537UL){
   for(int i=0;i<4;i++)ds[0x12ae+i]=(byte)(raw>>(8*i));
   long signed=raw<2147483648UL?(long)raw:(long)raw-4294967296L;
   long magnitude=signed<0?-signed:signed,q=magnitude/10000,r=magnitude-q*10000;if(signed<0){q=-q;r=-r;}
   var runs=JohnProtagonistInformationText.Layout(ds,menu,countries);
   C(runs.Length==13,"13 calls");
   C(S(runs[1].Raw).EndsWith(r.ToString().PadLeft(5)),"signed remainder no-long");
   C(S(runs[2].Raw).EndsWith(((q%65536+65536)%65536).ToString().PadLeft(5)),"unsigned quotient LOW16 no-long");
  }
  for(int n=0;n<65536;n++){
   ds[0x125a]=(byte)n;ds[0x125b]=(byte)(n>>8);
   var a=JohnProtagonistInformationText.Layout(ds,menu,countries);
   C(S(a[4].Raw)=="\x1b"+"C5\x1b"+"F1   A:\x1b"+"C0"+n.ToString().PadLeft(5),"WORD skill unsigned width5");
  }
  for(int n=0;n<256;n++){
   for(int i=0;i<6;i++)ds[0x125a+6+i]=(byte)n;
   var a=JohnProtagonistInformationText.Layout(ds,menu,countries);
   for(int i=0;i<6;i++){
    C(a[7+i].XByte==28&&a[7+i].Y==72+16*i,"six fixed columns rows");
    string tail=(n<100?"\x1b"+"C2":"")+Math.Abs(n-100).ToString().PadLeft(3);
    C(S(a[7+i].Raw).EndsWith(tail),"allBYTE affinity signed abs and color threshold");
   }
  }
  byte[] before=(byte[])ds.Clone();var all=JohnProtagonistInformationText.Layout(ds,menu,countries);
  for(int i=0;i<65536;i++)C(before[i]==ds[i],"projection DS immutable");
  byte[] mutated=all[0].Raw;mutated[0]=0;C(all[0].Raw[0]==27,"run clone");
  ds[0x12b5]=255;ds[0x125a+14*255]=123;ds[0x125a+14*255+1]=0;
  C(S(JohnProtagonistInformationText.Layout(ds,menu,countries)[4].Raw).EndsWith("  123"),"unsigned actor byte stride14");
  bool bad=false;try{JohnProtagonistInformationText.Layout(new byte[5],menu,countries);}catch(ArgumentException){bad=true;}C(bad,"bad DS refusal");
  return checks;
 }
}
'@
Add-Type -TypeDefinition ("using System.Collections.Generic; using System.Globalization;`n"+$check+"`n"+$production)
$n=[ProtagonistTextOracle]::Run()
Write-Output "PASS CD71 text projection $n assertions/65536 money-sign-magnitude cases/65536 unsignedWORD stats/all256 affinity/six source rows/clone/DS immutable; NOT connected modal or Player proof"
