$ErrorActionPreference='Stop'
$oracle=@'
public static class PortDayEndCheck {
 static long count;static void C(bool b,string s){count++;if(!b)throw new System.Exception(s);}static int W(byte[]b,int p){return b[p]|b[p+1]<<8;}static void W(byte[]b,int p,int n){b[p]=(byte)n;b[p+1]=(byte)(n>>8);}
 public static void Run(){int draws=0;
  for(int fixture=0;fixture<256;fixture++){
   byte[] ds=new byte[65536];for(int i=0;i<65536;i++)ds[i]=(byte)(i*73+fixture);ds[0xcae]=(byte)(fixture%100);ds[0xcb0]=(byte)fixture;ds[0xcb3]=(byte)fixture;ds[0x2e18]=(byte)fixture;ds[0x10a6]=(byte)fixture;
   for(int p=0;p<100;p++){int r=0x5f54+22*p,d=0x6a80+37*p;ds[r+21]=(byte)((fixture+p)&255);W(ds,d,(p+fixture)%2==0?149:150);for(int c=0;c<6;c++)ds[d+8+c]=(byte)(((fixture>>c)&1)!=0?75:74);for(int g=0;g<10;g++)ds[d+14+g]=(byte)((fixture+g+p)&255);ds[d+35]=(byte)((fixture+p)&255);}
   for(int i=0;i<30;i++)ds[0x2bde+19*i+17]=(byte)((fixture+i)&255);
   byte[] before=(byte[])ds.Clone(),expected=(byte[])ds.Clone();expected[0xcad]=(byte)((fixture&128)==0?0:24);expected[0xcb0]=0;expected[0xcb3]=(byte)(fixture&127);expected[0x2e18]=(byte)((fixture+1)&255);if(fixture!=0)expected[0x10a6]--;
   int wanted=0;
   for(int p=0;p<100;p++){
    int r=0x5f54+22*p,d=0x6a80+37*p,flags=ds[r+21];
    for(int c=0;c<6;c++){bool high=((fixture>>c)&1)!=0;int owner=flags%8;if(high&&owner!=c){flags=(flags/8)*8+c;if(W(ds,d)<150&&p>=42)flags|=8;}else if(!high&&owner==c)flags=(flags&0xf6)|6;}
    if((flags&8)!=0&&W(ds,d)>149){flags&=0xf7;for(int g=0;g<10;g++){int amount=10+(wanted*3)%5;wanted++;int value=ds[d+14+g];expected[d+14+g]=(byte)(value>100?value+amount:System.Math.Min(value+amount,100));}}
    expected[r+21]=(byte)flags;int timer=ds[d+35];expected[d+35]=(byte)(timer==0||timer==255?timer:timer-1);
   }
   for(int i=0;i<30;i++){int a=0x2bde+19*i+17;int v=ds[a];expected[a]=(byte)(v==0||v==255?v:v-1);}
   int calls=0;byte[] after=Sea2.Prototype.JohnPortDayEnd.Apply(ds,delegate(int bound){C(bound==5,"976D only shared rand5");return (calls++*3)%5;});C(calls==wanted,"all100 ports conditional original RNG count/order");draws+=calls;
   for(int i=0;i<65536;i++){C(ds[i]==before[i],"input immutable");C(after[i]==expected[i],"fullDS9877 publication fixture "+fixture+" offset "+i);}
  }
  byte[] sea=new byte[65536];sea[0xcae]=255;bool rejected=false;int sampled=0;try{Sea2.Prototype.JohnPortDayEnd.Apply(sea,delegate(int b){sampled++;return 0;});}catch(System.NotSupportedException){rejected=true;}C(rejected&&sampled==0,"sea preflight before RNG");
  System.Console.WriteLine("PASS port9877 256fixtures/all100ports/6countries/unsigned-min overflow/30appointment 0-FF sentinels/all256timers/CAD0-24/8067portepilogue/fullDS65536 input-and-result "+count+" assertions/"+draws+" shared5draws; NO calendarincrement/fleetloop/B332/integration or naturalexpiry claim");
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnPortDayEnd.cs')+$oracle)
[PortDayEndCheck]::Run()
