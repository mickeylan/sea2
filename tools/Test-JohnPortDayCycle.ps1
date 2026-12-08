$ErrorActionPreference='Stop'
$s='using System;using System.IO;using System.Security.Cryptography;'
foreach($p in @('JohnDailyFleetRoutes','JohnPortDailyWeather','OriginalWeatherBits','JohnPortDailyInputs','JohnPortDayEnd','OriginalGameTime','JohnPortDayCycle')){$s+=[IO.File]::ReadAllText("Assets/Scripts/$p.cs").Replace('using System;','').Replace('using System.IO;','').Replace('using System.Security.Cryptography;','')}
$s+=@'
public static class DayCycleCheck {
 static long n;static void C(bool b,string message){n++;if(!b)throw new Exception(message);}
 static byte[] Initial(Sea2.Prototype.JohnPortDailyInputs inputs){byte[] s=inputs.InitializeCount(new byte[65536]);s[0xcad]=24;s[0x535]=24;s[0xa4aa]=1;return s;}
 public static void Run(byte[] bank){
  for(int target=24;target<=239;target++)for(int sleep=0;sleep<2;sleep++){
   var inputs=new Sea2.Prototype.JohnPortDailyInputs(bank);byte[] s=Initial(inputs),before=(byte[])s.Clone();int draws=0;
   var cycle=new Sea2.Prototype.JohnPortDayCycle(s,inputs,delegate(int bound){draws++;throw new Exception("Inactive cycle must not draw RNG");});
   byte[] child=(byte[])s.Clone();child[0x535]=(byte)target;child[0xcb0]=(byte)(sleep*128);child[0x1234]=99;child[0x2bde+17]=7;
   cycle.ResumeActivity(child);child[0x1234]=44;
   for(int cursor=24;cursor<target;cursor++){C(cycle.Cursor==cursor,"ascending catchup cursor");cycle.Poll();C(cycle.Cursor==cursor+1,"cursor increment includes70..238");if(cursor<70)C(cycle.State()[0xc2ea]==cursor,"C2EA publication beforeAD79");}
   cycle.Poll();
   if(target<72){C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Weather,"CAD24 directweather after every activity");C(cycle.FleetCalls==Math.Min(target,70)-24,"no fictitious70+ fleet");}
   else{
    C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.DayEnd,"range guard beforeA171");cycle.Poll();C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Tail&&cycle.Cursor==0,"9877 then tail0");
    int tail=sleep==1?24:0;for(int cursor=0;cursor<tail;cursor++){cycle.Poll();C(cycle.Cursor==cursor+1&&cycle.State()[0xc2ea]==cursor,"tail0-to-newCAD-1");}cycle.Poll();C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Returned,"trueB41Areturn only after tail");
    byte[] after=cycle.State();C(after[0xcad]==tail&&after[0xcb0]==0&&after[0x2e18]==1&&after[0x2bde+17]==6,"realdayend writes before tail");C(cycle.FleetCalls==46+tail,"all46prefix+0or24tail");
   }
   C(draws==0&&cycle.State()[0x1234]==99,"latestchild clone not oldentry snapshot");for(int i=0;i<65536;i++)C(s[i]==before[i],"entry immutable");C(cycle.State()[0x534]==0,"NO calendar increment insideB41A");
   bool duplicate=false;try{cycle.ResumeActivity(s);}catch(InvalidOperationException){duplicate=true;}C(duplicate,"no duplicate return/replay");
  }
  var input=new Sea2.Prototype.JohnPortDailyInputs(bank);
  {byte[] s=Initial(input);s[0x533]=3;s[0xc2d4]=0x76;s[0xc2d5]=0x2e;int draws=0;int[] bounds={2,3,5};var cycle=new Sea2.Prototype.JohnPortDayCycle(s,input,delegate(int b){C(b==bounds[draws],"sharedweather draw order");draws++;return 0;});s[0x535]=26;cycle.ResumeActivity(s);cycle.Poll();cycle.Poll();cycle.Poll();cycle.Poll();C(draws==3&&cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.ActivityEntry,"A171 before nextB332");byte[] entry=cycle.State();cycle.CompleteActivityEntry(entry);C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Activity&&cycle.Cursor==26,"entry visual completion handshake");entry[0x535]=29;cycle.ResumeActivity(entry);for(int i=0;i<4;i++)cycle.Poll();C(cycle.Cursor==29&&cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Weather&&draws==3,"persistent cursor notreset24 and no early nextdraw");}
  for(int returned=0;returned<24;returned++){byte[] s=Initial(input);var cycle=new Sea2.Prototype.JohnPortDayCycle(s,input,delegate(int b){throw new Exception("lower-return must not draw");});s[0x535]=(byte)returned;cycle.ResumeActivity(s);cycle.Poll();C(cycle.Cursor==24&&cycle.State()[0x535]==24&&cycle.FleetCalls==0&&cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Weather,"B49A unsigned lower-return skipsfleets then B452 republishes retainedcursor");}
  foreach(int field in new[]{0xcae,0xcad,0x535,0xa4aa,0x3ea}){byte[] s=Initial(input);s[field]^=1;bool refused=false;try{new Sea2.Prototype.JohnPortDayCycle(s,input,delegate(int b){throw new Exception("bad anchor RNG");});}catch(NotSupportedException){refused=true;}C(refused,"no retroactive anchor reconstruction");}
  for(int tick=240;tick<256;tick++){byte[] s=Initial(input);var cycle=new Sea2.Prototype.JohnPortDayCycle(s,input,delegate(int b){throw new Exception("sentinel RNG");});s[0x535]=(byte)tick;cycle.ResumeActivity(s);C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Interrupted&&cycle.FleetCalls==0,"B477 sentinel beforefleet/dayend");}
  var nextDay=typeof(Sea2.Prototype.JohnPortDayCycle).GetMethod("ContinueOrdinaryInMonth");C(nextDay!=null,"source63DF-nextB41A in-month handshake required");
  for(int sleep=0;sleep<2;sleep++){
   var persistentInputs=new Sea2.Prototype.JohnPortDailyInputs(bank);byte[] s=Initial(persistentInputs);s[0x532]=21;s[0x533]=5;s[0x534]=27;s[0xc2d4]=0x76;s[0xc2d5]=0x2e;int draws=0;
   var cycle=new Sea2.Prototype.JohnPortDayCycle(s,persistentInputs,delegate(int b){int[] bounds={2,3,5};C(b==bounds[draws%3],"nextday sharedweather ordered draws");draws++;return 0;});
   for(int day=27;day<30;day++){
    byte[] child=cycle.State();child[0x535]=72;child[0xcb0]=(byte)(sleep*128);child[0x1234]=(byte)day;cycle.ResumeActivity(child);int polls=0;while(cycle.Stage!=Sea2.Prototype.JohnPortDayCycle.Phase.Returned){C(++polls<128,"true returned before outer calendar");cycle.Poll();}
    byte[] before=cycle.State();int generation=cycle.ActivityGeneration,calls=cycle.FleetCalls,priorDraws=draws;
    if(day==29){bool refused=false;try{nextDay.Invoke(cycle,null);}catch(System.Reflection.TargetInvocationException e){refused=e.InnerException is NotSupportedException;}C(refused,"month-end owner NOT invented");byte[] unchanged=cycle.State();for(int i=0;i<65536;i++)C(unchanged[i]==before[i],"month-limit atomic DS");C(cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Returned&&draws==priorDraws,"month-limit no RNG or cycle restart");break;}
    nextDay.Invoke(cycle,null);byte[] after=cycle.State();int start=sleep==1?24:0;C(cycle.Cursor==start&&cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.Weather,"next B41A CAD0-or24 not old535 or fixed24");C(cycle.ActivityGeneration==generation&&cycle.FleetCalls==calls&&draws==priorDraws,"no reset, duplicate tail or initial RNG");for(int i=0;i<65536;i++)C(after[i]==(i==0x534?day+1:i==0x535?start:before[i]),"only63DF-day and B452-clock publication");
    cycle.Poll();C(draws==priorDraws+3&&cycle.Stage==Sea2.Prototype.JohnPortDayCycle.Phase.ActivityEntry,"next weather ONCE before real B332 handshake");cycle.CompleteActivityEntry(cycle.State());C(cycle.ActivityGeneration==generation+1&&cycle.State()[0x1234]==day,"latestchild retained and generation advances only after B332");
   }
  }
  Console.WriteLine("PASS source63DF ordinary in-month nextB41A two sleep/natural anchors and two actual cycle boundaries per fixture; cachedmonth-end atomic limit; synthetic NOT hostday acceptance");
  Console.WriteLine("PASS B41A persistent24cursor/432synthetic activity returns/latestchildDS/all70domain/no70+records/9877-before0..CADtail/no-calendar/no-RNG/clone-and-duplicate-sentinel guards "+n+" assertions; NOT hostelapsed sleep or naturalexpiry");
 }
}
'@
Add-Type -TypeDefinition $s
[DayCycleCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-daily-inputs.bytes'))
