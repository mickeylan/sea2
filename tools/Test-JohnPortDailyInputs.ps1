$ErrorActionPreference='Stop'
$s='using System;using System.IO;using System.Security.Cryptography;'
foreach($p in @('JohnDailyFleetRoutes','JohnPortDailyWeather','OriginalWeatherBits','JohnPortDailyInputs')){$s+=[IO.File]::ReadAllText("Assets/Scripts/$p.cs").Replace('using System;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')}
$s+=@'
public static class DailyInputsCheck {
 static long n;static void C(bool ok){n++;if(!ok)throw new Exception("Daily input assertion "+n);}
 public static void Run(byte[] bank){
  var one=new Sea2.Prototype.JohnPortDailyInputs(bank);var two=new Sea2.Prototype.JohnPortDailyInputs(bank);C(one.Count==622&&one.Routes.Length==12288);one.Weather();
  byte[] ds=new byte[65536];for(int i=0;i<ds.Length;i++)ds[i]=(byte)(i*17+3);byte[] initialized=one.InitializeCount(ds);for(int i=0;i<ds.Length;i++){C(ds[i]==(byte)(i*17+3));C(initialized[i]==(i==0xbd7e?110:i==0xbd7f?2:ds[i]));}
  byte first=one.Routes[1];one.Routes[1]|=128;C((one.Routes[1]&128)!=0&&two.Routes[1]==first);C(bank[5]==first);one.Routes[1]=first;
  byte[] masks=one.Masks;masks[0]^=255;C(one.Masks[0]==128);bank[4]^=255;C(one.Routes[0]==two.Routes[0]);bank[4]^=255;
  bool refused=false;try{one.StepFleet(ds,delegate(int bound){throw new Exception("invalidcount RNG");});}catch(InvalidDataException){refused=true;}C(refused);
  byte[] inactive=new byte[65536];inactive=one.InitializeCount(inactive);byte[] step=one.StepFleet(inactive,delegate(int bound){throw new Exception("inactive RNG");});for(int i=0;i<65536;i++)C(step[i]==inactive[i]);
  for(int i=0;i<bank.Length;i+=131){byte[] bad=(byte[])bank.Clone();bad[i]^=1;refused=false;try{new Sea2.Prototype.JohnPortDailyInputs(bad);}catch(InvalidDataException){refused=true;}C(refused);}
  Console.WriteLine("PASS daily input admission "+n+" assertions/exact13210B/count622-vs768/BD7EfullDSbounds/privateMUTABLEroutes/maskclones/weatheridentity/corruption/count-refusal-noRNG; NOT hostdaily");
 }
}
'@
Add-Type -TypeDefinition $s
[DailyInputsCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-daily-inputs.bytes'))
