$ErrorActionPreference='Stop'
# Local captured source only: never reads or runs the original game.
$sha=[Security.Cryptography.SHA256]::Create()
try {
 $raw=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/crew-row2-coordinates5624.bin')
 if($raw.Length-ne113-or([BitConverter]::ToString($sha.ComputeHash($raw)).Replace('-','').ToLowerInvariant())-ne'd754a870ca5050a626138c4a130f9f401bde036ab9e0077ebb44037b18fe0725'){throw '5624 source identity/extent'}
 $abs=[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/slot6-abs4d76.bin')
 if([BitConverter]::ToString($abs[0..5])-ne'99-33-C2-2B-C2-CB'){throw '4D76 signed absolute source'}
} finally {$sha.Dispose()}
$source='using System;using System.IO;using System.Text;using System.Globalization;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($n in @('JohnDrinkResources','JohnDrinkCoordinates')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class DrinkCoordinatesCheck {
 static int checks;
 static void C(bool value,string why){checks++;if(!value)throw new Exception(why);}
 // Independent signed word oracle, using modular integer arithmetic, not casts.
 static int Word(int value){value=((value%65536)+65536)%65536;return value>=32768?value-65536:value;}
 static int Div(int a,int b){return (a<0?-1:1)*(Math.Abs(a)/b);}
 static byte[] Expected(int x,int y){
  int delta=Word(640-y),shift=Word(Math.Abs(delta)*8);
  int dividend=Word(x+1981),rem=dividend-Div(dividend,2160)*2160;
  bool west=rem>1080;if(west)rem=2160-rem;
  var b=new List<byte>(delta<0?new byte[]{0x98,0xb1,0xa7,0xb8}:new byte[]{0x93,0xa0,0xa7,0xb8});
  b.AddRange(Encoding.ASCII.GetBytes(Div(shift,57).ToString(CultureInfo.InvariantCulture)));b.AddRange(new byte[]{0x98,0xf8});
  b.AddRange(west?new byte[]{0x94,0xe8,0xa3,0x8f}:new byte[]{0x97,0xa8,0xa3,0x8f});
  b.AddRange(Encoding.ASCII.GetBytes(Div(rem,6).ToString(CultureInfo.InvariantCulture)));b.AddRange(new byte[]{0x98,0xf8});return b.ToArray();
 }
 static void Equal(byte[] a,byte[] b){C(a.Length==b.Length,"coordinate length");for(int i=0;i<a.Length;i++)C(a[i]==b[i],"coordinate byte"+i);}
 public static void Run(){
  var resources=new Sea2.Prototype.JohnDrinkResources(File.ReadAllBytes("Builds/PortEntryEvidence/DrinkResources/drink-resources.bytes"));
  var coordinates=new Sea2.Prototype.JohnDrinkCoordinates(resources);
  // Exhaust both independent 16-bit axes, including signed wrap and IDIV remainders.
  for(int v=0;v<65536;v++){Equal(coordinates.Format((ushort)v,640),Expected(v,640));Equal(coordinates.Format(179,(ushort)v),Expected(179,v));}
  foreach(int x in new[]{0,178,179,1258,1259,1260,30786,30787,65535})foreach(int y in new[]{0,639,640,641,4736,33408,65535})Equal(coordinates.Format((ushort)x,(ushort)y),Expected(x,y));
  byte[] first=coordinates.Format(780,770);Equal(first,Expected(780,770));first[0]^=7;Equal(coordinates.Format(780,770),Expected(780,770));
  bool refused=false;try{new Sea2.Prototype.JohnDrinkCoordinates(null);}catch(ArgumentNullException){refused=true;}C(refused,"missing source refused");
  Console.WriteLine("PASS drink5624 "+checks+" assertions/65536 values per axis+63 crossboundaries/source113B+signedabs seal/exact MESSAGE7E..81 bytes/signed word wrap+IDIV+no direction normalization/output isolation; no RNG/payment/Player certification");
 }
}
'@
Add-Type -TypeDefinition $source
[DrinkCoordinatesCheck]::Run()
