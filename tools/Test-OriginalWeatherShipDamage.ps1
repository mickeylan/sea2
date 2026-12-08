$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalWeatherShipDamage.cs')
$oracle=@'
using System;
using Sea2.Prototype;
public static class WeatherDamageOracle {
 static int n;
 static void Check(bool b){n++;if(!b)throw new Exception("WeatherDamage assertion "+n);}
 public static int Run(){
  byte[] slot={17,29,100,80,90,70,66,7,16};
  for(int a=0;a<256;a++)for(int b=0;b<256;b++)for(int r=0;r<2;r++)foreach(byte desc in new byte[]{0,64}){
   int calls=0;
   var v=OriginalWeatherShipDamage.Apply(slot,0,(byte)a,(byte)b,desc,128,bound=>{calls++;Check(bound==2);return r;});
   int signed=100-b,div=a/5+3,q=(signed<0?-1:1)*(Math.Abs(signed)/div)+1;
   int word=(q+65536)%65536,d=(word<10?word:10)+r;if(desc==0)d*=5;
   Check(v.Applied&&calls==1&&v.Damage==d);
   byte[] s=v.Slot;
   Check(s[2]==Math.Min(Math.Max(0,100-d),79)&&s[3]==79&&s[4]==90-d/2&&s[5]==70-d/2);
   for(int i=0;i<9;i++)if(i<2||i>5)Check(s[i]==slot[i]);
  }
  for(int old=0;old<256;old++)for(int type=0;type<256;type++){
   byte[] s=(byte[])slot.Clone();s[2]=255;s[3]=(byte)old;
   var v=OriginalWeatherShipDamage.Apply(s,0,100,100,64,(byte)type,b=>0);
   int expected=old==0?255:Math.Max(type/4,old-1);
   Check(v.Slot[3]==expected&&v.Slot[2]==Math.Min(254,expected));
  }
  for(int mode=0;mode<256;mode++)for(int f=0;f<256;f++){
   byte[] s=(byte[])slot.Clone();s[8]=(byte)f;
   bool eligible=(mode&24)==0&&(f&48)==16;
   var v=OriginalWeatherShipDamage.Apply(s,(byte)mode,0,0,0,0,eligible?(Func<int,int>)(b=>0):null);
   Check(v.Applied==eligible);
   if(!eligible)for(int i=0;i<9;i++)Check(v.Slot[i]==s[i]);
  }
  byte[] before=(byte[])slot.Clone();var result=OriginalWeatherShipDamage.Apply(slot,0,0,0,0,0,b=>1);
  for(int i=0;i<9;i++)Check(slot[i]==before[i]);
  var copy=result.Slot;copy[0]=0;Check(result.Slot[0]==17);
  var doomed=(byte[])slot.Clone();doomed[2]=1;
  Check(OriginalWeatherShipDamage.Apply(doomed,0,0,0,0,0,b=>0).RequiresSinkingHandling);
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source.Replace('using System;',''))
$count=[WeatherDamageOracle]::Run()
Write-Output "PASS WeatherShipDamage $count assertions/all256captainbytes*2draws*2descriptor/65536DECmaxcases/65536modeflags/oneRand2pervalidship/untouchedcrew+cargo/underflow0toFF/sinkhandoff/clones; single-slot ONLY no sinking cleanup or fullstate1"
