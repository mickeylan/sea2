$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnDrinkRumorRoute.cs')
$source+=@'
public static class DrinkRumorCheck {
 static long checks;static void C(bool b,string why){checks++;if(!b)throw new Exception(why);}
 static int seed,calls;static System.Collections.Generic.List<int> bounds=new System.Collections.Generic.List<int>();
 static int Rand(int n){calls++;bounds.Add(n);seed=unchecked(seed*214013+2531011);return (int)(((uint)seed>>16)&32767)%n;}
 static int oracleSeed,oracleCalls;static System.Collections.Generic.List<int> oracleBounds=new System.Collections.Generic.List<int>();
 static int R(int n){oracleCalls++;oracleBounds.Add(n);oracleSeed=unchecked(oracleSeed*214013+2531011);return (int)(((uint)oracleSeed>>16)&32767)%n;}
 static int[] Nearby(byte[] s){for(int i=0;i<10;i++){int d=R(5),sign=R(2);int p=s[0xcae]+(sign==0?-d:d);if(p<0||p>99)continue;if((s[0x5f54+22*p+21]&16)==0)return new[]{1,p,-1,-1};}return new[]{0,-1,-1,-1};}
 static int[] Expected(byte[] s,bool fallback){if(!fallback)return Nearby(s);int c=255;for(int i=0;i<50;i++){int a=R(10),b=R(5);c=s[0x52d4+30*a+22+b];if(c!=255)break;}if(c==255)return Nearby(s);int best=0,pick=0;for(int i=0;i<8;i++){int at=0x78f4+128*i+2*c;int v=s[at]+256*s[at+1];if(v>=32768)v-=65536;if(v>best&&R(8)!=0){pick=i;best=v;}}return new[]{2,-1,c,pick};}
 public static void Run(){int routes=0;foreach(bool fallback in new[]{false,true})for(int port=0;port<100;port++)for(int fixture=0;fixture<8;fixture++){
  byte[] s=new byte[65536];s[0xcae]=(byte)port;
  for(int p=0;p<100;p++)s[0x5f54+22*p+21]=(byte)(fixture==0?16:((p+fixture)%5==0?16:0));
  for(int i=0;i<10;i++)for(int k=0;k<5;k++)s[0x52d4+30*i+22+k]=(byte)(fixture<2?255:(i+k+fixture)%3);
  for(int i=0;i<8;i++)for(int k=0;k<3;k++){int value=(i*997+k*313+fixture*8191)&65535,at=0x78f4+128*i+2*k;s[at]=(byte)value;s[at+1]=(byte)(value>>8);}
  byte[] before=(byte[])s.Clone();seed=oracleSeed=fixture*123457+port;calls=oracleCalls=0;bounds.Clear();oracleBounds.Clear();int[] expected=Expected(s,fallback);var actual=new Sea2.Prototype.JohnDrinkRumorRoute(s,Rand,fallback);
  C((int)actual.Page==expected[0]&&actual.Port==expected[1]&&actual.Category==expected[2]&&actual.Candidate==expected[3],"source result");C(calls==oracleCalls&&seed==oracleSeed,"exact RNG count/state");for(int i=0;i<calls;i++)C(bounds[i]==oracleBounds[i],"ordered bound");for(int i=0;i<65536;i++)C(s[i]==before[i],"immutable DS");routes++;
 }
 Console.WriteLine("PASS drinkrumor "+routes+" port/fallback fixtures/"+checks+" assertions/ten-nearby-50fleet-limits/signed-eight-candidates/strictbest-conditionalrand8/exactRNGbounds-state/fullDSimmutable; result chooser NOT UI/payment/Player");}
}
'@
Add-Type -TypeDefinition $source
[DrinkRumorCheck]::Run()
