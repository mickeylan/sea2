$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalWeatherBits.cs')+[IO.File]::ReadAllText('Assets/Scripts/JohnPortDailyWeather.cs').Replace('using System;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','').Replace('InvalidDataException','System.IO.InvalidDataException').Replace('SHA256.Create()','System.Security.Cryptography.SHA256.Create()')
$oracle=@'
public static class PortWeatherCheck {
 static long assertions;static void C(bool v,string m){assertions++;if(!v)throw new System.Exception(m);}static void W(byte[] b,int p,int v){b[p]=(byte)v;b[p+1]=(byte)(v>>8);}
 public static void Run(byte[] a,byte[] b){
  var weather=new Sea2.Prototype.JohnPortDailyWeather(a,b);byte[] originalA=(byte[])a.Clone(),originalB=(byte[])b.Clone();a[0]^=255;b[0]^=255;int f=0x2e76;
  byte[] ds=new byte[65536];for(int i=0;i<ds.Length;i++)ds[i]=(byte)(19+73*i);W(ds,0xc2d4,f);ds[0xcae]=0;ds[0x533]=4;W(ds,f,0);W(ds,f+2,0);
  for(int cell=0;cell<450;cell++)for(int flags=0;flags<256;flags+=17){
   W(ds,f,(cell%30)*72+71);W(ds,f+2,(cell/30)*72+71);ds[0xcb3]=(byte)flags;ds[0xcb1]=(byte)(cell+flags);int calls=0;int[] bounds={2,3,5},draw={1,2,4};
   byte[] after=weather.Apply(ds,delegate(int bound){C(calls<3&&bound==bounds[calls],"exact shared draw order");return draw[calls++];});
   int expected;if((flags&15)!=0){expected=(ds[0xcb1]&63)|(originalA[cell]&192);C(calls==0,"abnormal weather RNG-free");}else{int low=System.Math.Min((originalA[cell]&7)+1,7);expected=(((originalA[cell]&248)+8)&56)+low;C(calls==3,"normal weather exactly three draws");}
   C(after[0xcb1]==expected&&after[0xcb2]==originalB[cell]&&after[0xcb3]==(flags&240),"authentic source cell composition/port clear AFTER draw");
  }
  W(ds,f,116);W(ds,f+2,358);for(int flags=0;flags<256;flags++){
   ds[0xcb3]=(byte)flags;byte[] before=(byte[])ds.Clone();byte[] after=weather.Apply(ds,delegate(int bound){return 0;});for(int i=0;i<65536;i++){C(ds[i]==before[i],"input cloned");if(i!=0xcb1&&i!=0xcb2&&i!=0xcb3)C(after[i]==before[i],"weather outside source writes");}
  }
  for(int bad=0;bad<3;bad++){byte[] input=(byte[])ds.Clone();if(bad==0)input[0xcae]=255;else if(bad==1)input[0x533]=9;else W(input,f,32767);byte[] saved=(byte[])input.Clone();int calls=0;bool rejected=false;try{weather.Apply(input,delegate(int bound){calls++;return 0;});}catch(System.NotSupportedException){rejected=true;}C(rejected&&calls==0,"unsupported domain preflight before random");for(int i=0;i<65536;i++)C(input[i]==saved[i],"fault atomicDS");}
  bool corrupt=false;try{new Sea2.Prototype.JohnPortDailyWeather(a,originalB);}catch(System.IO.InvalidDataException){corrupt=true;}C(corrupt,"corrupt template rejected");
  System.Console.WriteLine("PASS portA171/32C4 authentic450cells*16flags/all256 fullDS65536 input+writebounds/exact2-3-5 shared draw order/season-sea-coordinate preflight/template clones/corruption "+assertions+" assertions; NOT connected daily or natural expiry");
 }
}
'@
Add-Type -TypeDefinition ($source+$oracle)
[PortWeatherCheck]::Run([IO.File]::ReadAllBytes('Builds/PortEntryEvidence/PortDailyWeather/season03to08.bin'),[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/PortDailyWeather/second.bin'))
