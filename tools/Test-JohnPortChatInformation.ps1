$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnPostedQuoteCursor','JohnSourceRandom','JohnPortChatInformation')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Tests {public static class ChatInformationOracle {
 static long n;static void C(bool b,string m){n++;if(!b)throw new Exception(m);}
 public static void Run(){byte[] bank=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-port-chat-information.bytes");var r=new Sea2.Prototype.JohnPortChatInformation(bank);var rec=new Dictionary<int,byte[]>();var glyphs=new Dictionary<int,byte[]>();using(var b=new BinaryReader(new MemoryStream(bank))){b.ReadBytes(10);for(int i=0;i<18;i++){int k=b.ReadByte(),id=b.ReadUInt16();rec[k*65536+id]=b.ReadBytes(b.ReadUInt16());}int count=b.ReadUInt16();for(int i=0;i<count;i++){int code=b.ReadUInt16();glyphs[code]=b.ReadBytes(28);}}
 byte[] ds=new byte[65536],template=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(template,0,ds,0xca4,template.Length);ds[0xcae]=0;r.Preflight(ds,85);byte[] beforeDS=(byte[])ds.Clone();
 for(int port=0;port<8;port++){
  int actor=-1;for(int a=0;a<120;a++)if(ds[0x12b6+50*a+45]==port&&(ds[0x12b6+50*a+49]&32)!=0){actor=a;break;}
  int id=port==0?47:actor>=0?570:571;byte[][] args=port==0?new[]{rec[3*65536]}:actor>=0?new[]{rec[65536+port],rec[2*65536+actor]}:new[]{rec[65536+port]};var fmt=new List<byte>();int used=0;byte[] raw=rec[id];for(int i=0;i<raw.Length;i++){if(raw[i]==37){C(raw[++i]==115,"only%s");fmt.AddRange(args[used++]);}else fmt.Add(raw[i]);}byte[] actual=r.FormatForPort(ds,port);C(actual.Length==fmt.Count,"exactformatlength");for(int i=0;i<actual.Length;i++)C(actual[i]==fmt[i],"rawmessage+originalorderedargs");
  byte[] c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)((i*3+i/640)%16);byte[] oracle=(byte[])c.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)oracle[y*640+x]=7;
  int xb=31,yy=208;for(int i=0;i<fmt.Count;i+=2){byte[] g=glyphs[fmt[i]*256+fmt[i+1]];for(int bit=0;bit<224;bit++)oracle[(yy+40+bit/16)*640+xb*8+bit%16]=(byte)((g[bit/8]&(128>>(bit%8)))!=0?0:7);xb+=2;if(xb>56){xb=31;yy+=24;}}
  var cursor=r.Draw(c,actual,24);C(cursor.XByte==xb&&cursor.Y==yy,"independentpostincrementwrap");for(int i=0;i<c.Length;i++)C(c[i]==oracle[i],"fullcanvas source7F6E+56EE");
 }
 for(int a=0;a<8;a++)for(int b=0;b<4;b++){int draws=0;int result=r.ChoosePort(delegate(int bound){draws++;C(bound==(draws==1?8:4),"sourceorderedrand8then4");return draws==1?a:b;});C(draws==2&&result==a-Math.Min(a,b),"sourceunsigned4D7Cmin/sub");}
 for(int i=0;i<65536;i++)C(ds[i]==beforeDS[i],"noeconomic/worldwrites");
 // Independent67C9 priority regression: current-port MSG2F must never
 // dereference firstactiveactor0 surname absent from this bounded bank.
 byte[] current=(byte[])ds.Clone();current[0x12b6+45]=0;current[0x12b6+49]|=32;byte[] currentBefore=(byte[])current.Clone();r.Preflight(current,85);byte[] regional=r.FormatForPort(current,0),expectedRegion=r.FormatForPort(ds,0);C(regional.Length==expectedRegion.Length,"currentport region-only irrespective firstactor");for(int i=0;i<regional.Length;i++)C(regional[i]==expectedRegion[i],"67C9 before actorcount");for(int i=0;i<65536;i++)C(current[i]==currentBefore[i],"currentbranch noforcedactor mutation");
 byte[] wrong=(byte[])ds.Clone();wrong[0x12b6+50*94+13]^=1;bool fail=false;try{r.Preflight(wrong,85);}catch(NotSupportedException){fail=true;}C(fail,"changedactualsurname refusedbeforeRNG");wrong=(byte[])ds.Clone();wrong[0xd5e]=1;wrong[0xd74]=11;wrong[0xd8a]=85;fail=false;try{r.Preflight(wrong,85);}catch(NotSupportedException){fail=true;}C(fail,"actualstorytasknotbypassed");
 fail=false;byte[] broken=(byte[])bank.Clone();broken[20]^=1;try{new Sea2.Prototype.JohnPortChatInformation(broken);}catch(InvalidDataException){fail=true;}C(fail,"corruptbankrefusal");Console.WriteLine("PASS6710 eightdestinations/all32orderedrand8-4branches/threeoriginalmessages-sprintf/"+n+" assertions includingfullcanvas/DS64Kunchanged/storygate-and-name-refusal; sourcecomponent NOT normalPlayer information acceptance");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Tests.ChatInformationOracle]::Run()
