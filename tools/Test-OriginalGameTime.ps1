$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/OriginalGameTime.cs')
$oracle=@'
using System;
using Sea2.Prototype;
public static class TimeOracle {
 static int n;
 static void Check(bool b){n++;if(!b)throw new Exception("Time assertion "+n);}
 public static int Run(){
  int[] lengths={31,28,31,30,31,30,31,31,30,31,30,31};
  for(int y=0;y<=52;y++){
   Check(OriginalGameTime.SourceLeapYear((byte)y)==(y==0));
   for(int m=0;m<12;m++){
    int expected=lengths[m]+(y==0&&m==1?1:0);
    Check(OriginalGameTime.MonthLength((byte)y,m)==expected);
    for(int d=0;d<expected;d++){
     var t=new OriginalGameTime((byte)y,(byte)m,(byte)d,0);
     Check(t.DisplayYear==1501+y&&t.DisplayMonth==m+1&&t.DisplayDay==d+1&&!t.YearLimitExceeded);
    }
   }
  }
  // Exact16030 CMP DX,1/SBB AX,AX/INC AX, not the packet's inverted prose.
  for(int remainder=0;remainder<400;remainder++){
   int cf=remainder<1?1:0;int ax=((0-cf)&65535)+1;ax&=65535;
   Check(ax==(remainder==0?0:1));
  }
  for(int y=0;y<256;y++)Check(OriginalGameTime.SourceLeapYear((byte)y)==(y==0||y==200));
  for(int tick=0;tick<256;tick++){
   var t=new OriginalGameTime(0,0,0,(byte)tick);Check(t.DaySimulationFinished==(tick>=72));
   if(tick<72)Check(t.LinearMinutes==tick/3*60+tick%3*20);
   for(int d=0;d<256;d++)Check(OriginalGameTime.AddCityDuration((byte)tick,(byte)d)==(tick+d)%256);
   // B458 refuses tick>=72; B45C branches DIRECTLY to A171 when
   // CAD!=0. Only CAD0 takes the remainder12 test at B463..B46B.
   for(int start=0;start<256;start++)Check(OriginalGameTime.WeatherDue((byte)start,(byte)tick)==(tick<72&&(start!=0||tick==0||tick==12||tick==24||tick==36||tick==48||tick==60)));
   Check(OriginalGameTime.HasInterruptSentinel(0,0,(byte)tick)==(tick>=240));
   Check(OriginalGameTime.HasInterruptSentinel((byte)tick,0,0)==(tick>=240));
   Check(OriginalGameTime.HasInterruptSentinel(0,(byte)tick,0)==(tick>=240));
  }
  var ds=new byte[65536];for(int i=0;i<ds.Length;i++)ds[i]=(byte)(i*13+7);
  ds[0x532]=23;ds[0x533]=1;ds[0x534]=27;ds[0x535]=71;
  var saved=OriginalGameTime.SaveClockFields(ds);
  for(int i=0;i<65536;i++)Check(saved[i]==(i>=0xcaa&&i<=0xcad?ds[0x532+i-0xcaa]:ds[i]));
  var restored=OriginalGameTime.RestoreClockFields(saved);
  for(int i=0;i<65536;i++)Check(restored[i]==saved[i]);
  Check(OriginalGameTime.Read(restored).DisplayYear==1524);
  Check(new OriginalGameTime(53,0,0,0).YearLimitExceeded);
  bool refused=false;try{new OriginalGameTime(23,1,28,0);}catch(ArgumentOutOfRangeException){refused=true;}Check(refused);
  refused=false;try{new OriginalGameTime(0,12,0,0);}catch(ArgumentOutOfRangeException){refused=true;}Check(refused);
  return n;
 }
}
'@
Add-Type -TypeDefinition ($oracle+"`n"+$source.Replace('using System;',''))
$count=[TimeOracle]::Run()
Write-Output "PASS OriginalGameTime $count assertions/53sourceyears/noGregorianfix/all65536durationwrap/weathercadence/sentinel/131072DSfields; value+fieldmodel ONLY no day simulation/realtime/aging integration"
