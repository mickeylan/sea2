$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalWeatherBits.cs')
$oracle=@'
using System;
using System.Collections.Generic;
using Sea2.Prototype;
public static class WeatherOracle {
 static int n;
 static void Check(bool b){n++;if(!b)throw new Exception("Weather assertion "+n);}
 public static int Run(){
  for(int old=0;old<256;old++)for(int t=0;t<256;t++){
   int xor=old^t;xor&=63;xor^=t;
   Check(OriginalWeatherBits.Compose((byte)old,1,(byte)t,null)==xor);
  }
  for(int t=0;t<256;t++)for(int r2=0;r2<2;r2++)for(int r3=0;r3<3;r3++)for(int r5=0;r5<5;r5++){
   var bounds=new List<int>();int[] draws={r2,r3,r5};
   byte cb1=OriginalWeatherBits.Compose(255,0,(byte)t,b=>{int v=draws[bounds.Count];bounds.Add(b);return v;});
   int dir=t/8%8;if(r5==4)dir=(dir+r3-1+8)%8;
   int low=t%8+r2;if(low>7)low=7;
   Check(cb1==dir*8+low);Check(bounds.Count==3&&bounds[0]==2&&bounds[1]==3&&bounds[2]==5);
  }
  for(int f=0;f<256;f++){
   Check(OriginalWeatherBits.SecondTemplate((byte)f)==f);
   Check(OriginalWeatherBits.EndDayFlags((byte)f)==f%128);
   Check(OriginalWeatherBits.NextDayStart((byte)f)==(f>=128?24:0));
   Check(OriginalWeatherBits.IncrementDayCounter((byte)f)==(f+1)%256);
   Check(OriginalWeatherBits.ClearLowState((byte)f)==f/16*16);
   Check(OriginalWeatherBits.AfterFirstDisplay((byte)f)==((f&191)|128));
   for(int s=1;s<=3;s++){
    int committed=OriginalWeatherBits.CommitState((byte)f,s);
    Check(committed==((f&240)|s|64));
    if(f>=128)Check(!OriginalWeatherBits.TryRecovery(s,(byte)f,128,1,null));
   }
  }
  for(int s=1;s<=3;s++)for(int c=0;c<256;c++)for(int t=0;t<8;t++){
   int bound=s==1?8:s==2?20:30;
   for(int r=0;r<bound;r++){
    int called=0;
    bool recovered=OriginalWeatherBits.TryRecovery(s,0,(byte)c,(byte)t,b=>{Check(b==bound);called++;return r;});
    Check(called==1);Check(recovered==(s==2?(r==0&&t!=0):(r==0||c<128)));
   }
  }
  bool refused=false;try{OriginalWeatherBits.Compose(0,0,0,b=>b);}catch(ArgumentOutOfRangeException){refused=true;}Check(refused);
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source.Replace('using System;',''))
$count=[WeatherOracle]::Run()
Write-Output "PASS WeatherBits $count assertions/65536abnormalmask/7680normaltriples+exactRNG2-3-5/statecommit/display40to80/dayclear80/start0or24/bytecounterwrap/3recoverytails; composition ONLY no fullweather or damage integration"
