$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Text;using System.Globalization;using System.Collections.Generic;using System.Security.Cryptography;'
foreach($n in @('JohnFacility1Resources','JohnDrinkResources','JohnDrinkCoordinates','JohnDrinkPages')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class DrinkPagesCheck {
 static int checks;static Dictionary<int,byte[]> raw=new Dictionary<int,byte[]>();static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 static byte[] Get(int k,int id){return raw[(k<<16)|id];}
 static byte[] Join(params byte[][] parts){var b=new List<byte>();foreach(var a in parts)b.AddRange(a);return b.ToArray();}
 static byte[] Sub(int id,params byte[][] args){byte[] msg=Get(0,id);var b=new List<byte>();int next=0;for(int i=0;i<msg.Length;i++){if(msg[i]>=129&&msg[i]<=216){b.Add(msg[i]);b.Add(msg[++i]);}else if(msg[i]==37){C(msg[++i]==115,"source %s");b.AddRange(args[next++]);}else b.Add(msg[i]);}C(next==args.Length,"args");return b.ToArray();}
 static byte[] Cat(int c){byte[] a=Get(3,0x728);return Get(2,a[2*c]+256*a[2*c+1]);}
 static void Eq(byte[] a,byte[] b){C(a.Length==b.Length,"length");for(int i=0;i<a.Length;i++)C(a[i]==b[i],"byte"+i);}
 public static void Run(){byte[] bank=File.ReadAllBytes("Builds/PortEntryEvidence/DrinkResources/drink-resources.bytes");using(var r=new BinaryReader(new MemoryStream(bank))){r.ReadBytes(8);int n=r.ReadUInt16();for(int i=0;i<n;i++){int k=r.ReadByte(),id=r.ReadUInt16();raw.Add((k<<16)|id,r.ReadBytes(r.ReadUInt16()));}}
 var source=new Sea2.Prototype.JohnDrinkResources(bank);var p=new Sea2.Prototype.JohnDrinkPages(source);byte[] ds=new byte[65536];ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;byte[] first={0x94,0xfd},last={0x99,0x6e};Array.Copy(first,0,ds,0x12b6,2);Array.Copy(last,0,ds,0x12c3,2);byte[] before=(byte[])ds.Clone();
 Eq(p.Intro(0x24,0,ds),Get(0,0x24));for(int c=0;c<3;c++)Eq(p.Intro(0x84,c,ds),Sub(0x84,new byte[][]{new byte[]{0x9d,0x4e,0x92,0xa8},new byte[]{0x9b,0xbf,0xa0,0xf8},new byte[]{0x98,0xa2,0xa9,0xf1,0x9b,0x34}}[c],first,last));Eq(p.Intro(0x85,0,ds),Sub(0x85,first,last));
 for(int i=0;i<7;i++){byte[] pointers=Get(3,0x8de),name=Get(2,pointers[2*i]+256*pointers[2*i+1]);Eq(p.ItemHint(i),Join(Get(0,0x25),Sub(0x28,name)));}
 for(int c=0;c<3;c++)for(int i=0;i<8;i++)Eq(p.CategoryHint(c,i),Join(Sub(0x34e,Cat(c)),Get(0,0x181+i),Get(0,0x34f)));
 for(int n=0;n<256;n++){ds[0x12e7]=(byte)n;if(n%16==11||n%16==13){bool refused=false;try{p.Request(ds);}catch(InvalidDataException){refused=true;}C(refused,"source1A5-1A7 unresolved variadic arguments explicitly refused");}else Eq(p.Request(ds),Join(Get(0,0x199),Get(0,0x19a+n%16),Get(0,0x1a0)));}ds[0x12e7]=before[0x12e7];
 // Source port0 coordinates: x179 gives longitude0, y640 gives latitude0.
 for(int c=0;c<4;c++){int d=0x5f54;ds[d]=179;ds[d+1]=0;ds[d+2]=128;ds[d+3]=2;ds[d+4]=0x94;ds[d+5]=0xfd;ds[0x6a80+26]=(byte)(c==3?255:c);byte[] snapshot=(byte[])ds.Clone();byte[][] pages=p.PortHint(ds,0);
 byte[] coord={0x93,0xa0,0xa7,0xb8,48,0x98,0xf8,0x97,0xa8,0xa3,0x8f,48,0x98,0xf8};Eq(pages[0],Join(Get(0,0x25),coord,Sub(0x82,first)));Eq(pages[1],c==3?Get(0,0x2e6):Sub(0x83,Cat(c)));Eq(ds,snapshot);}
 bool fail=false;try{p.Format(0x28);}catch(InvalidDataException){fail=true;}C(fail,"missingarg");fail=false;try{p.Format(0x24,1);}catch(InvalidDataException){fail=true;}C(fail,"extraarg");fail=false;try{p.Format(0x28,new byte[]{0});}catch(InvalidDataException){fail=true;}C(fail,"NULarg");
 // Independent 5E71 oracle: full signed actor word gate, byte-wrapped scan,
 // two literal MENU0B fragment branches and exact located-page bytes.
 byte[] special=new byte[65536];special[0xd74]=5;
 for(int actorWord=0;actorWord<65536;actorWord++){
 special[0xd8a]=(byte)actorWord;special[0xd8b]=(byte)(actorWord>>8);
 int expectedRemainder=(actorWord<32768?actorWord:actorWord-65536)%3;
 C(p.Special(special).Length==(expectedRemainder==0?2:0),"5E71 fullsignedword gate "+actorWord);
 }
 special[0xd8a]=special[0xd8b]=0;special[0xd74]=11;
 for(int i=0;i<20;i++)special[0x2e57+i]=127;
 for(int value=0;value<256;value++){
 special[0x2e57+19]=(byte)value;C(p.Special(special).Length==(value==0||value==246?0:2),"wrappedF6-or-equal finalscanentry");
 }
 special[0xd74]=5;special[0x12b6+45]=255;
 byte[][] fragments={new byte[]{0xad,0xaf,0xa1,0xe8},new byte[]{0x9d,0x4e,0x9e,0xf2,0xa1,0xe8},new byte[]{0xa8,0xdc,0xad,0xaf,0xa1,0xe8}};
 byte[][] canonicalRows=new Sea2.Prototype.JohnFacility1Resources(File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes")).MenuRows(11);
 C(canonicalRows.Length>=3,"canonicalMENU0B fragments");for(int row=0;row<3;row++)Eq(fragments[row],canonicalRows[row]);
 for(int packed=0;packed<70;packed++){
 special[0x12b6+44]=(byte)packed;byte[][] output=p.Special(special);byte[] pointers=Get(3,0x8de);int item=packed/10,rem=packed%10;byte[] itemName=Get(2,pointers[item*2]+256*pointers[item*2+1]);
 Eq(output[0],Sub(0x25a,new byte[0],new byte[0],itemName,fragments[rem==0?0:rem<5?1:2]));Eq(output[1],Get(0,0x25b));
 }
 special[0x12b6+44]=70;bool rangeRefused=false;try{p.Special(special);}catch(NotSupportedException){rangeRefused=true;}C(rangeRefused,"unrecovered item7 not clamped");
 special[0x12b6+45]=0;special[0x5f54]=179;special[0x5f56]=128;special[0x5f57]=2;
 byte[] immutable=(byte[])special.Clone();byte[][] located=p.Special(special);
 Eq(located[0],Sub(0x257,new byte[0],new byte[0],new byte[0]));
 Eq(located[1],Join(Sub(0x258,new byte[0]),new byte[]{0x93,0xa0,0xa7,0xb8,48,0x98,0xf8,0x97,0xa8,0xa3,0x8f,48,0x98,0xf8},Get(0,0x259)));Eq(special,immutable);
 Console.WriteLine("PASS drinkpages "+checks+" assertions/intro24-84-85/7itemhints/24candidatepages/all256requeststyles/4portsecondpages/sourcebyteorders-coordinate0/5E71signedword65536-scan256-packed70-twoformats-MENU0Bcanonical/fullDSimmutable/strictargumentrefusals; not waits/payment/Player");
 }
}
'@
Add-Type -TypeDefinition $source
[DrinkPagesCheck]::Run()
