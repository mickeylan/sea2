$ErrorActionPreference='Stop'
$oracle=@'
public static class NpcRemainingOracle {
 static int W(byte[] b,int p){return b[p]+256*b[p+1];}
 static byte[] S(byte[] b,int p){var r=new System.Collections.Generic.List<byte>();while(b[p]!=0)r.Add(b[p++]);return r.ToArray();}
 static byte[] F(byte[] message,int id,params byte[][] args){int p=message[2*id]*256+message[2*id+1],a=0;var r=new System.Collections.Generic.List<byte>();while(message[p]!=0){if(message[p]==37){if(message[p+1]!=115)throw new System.Exception("original format");r.AddRange(args[a++]);p+=2;}else if(message[p]>=129){r.Add(message[p++]);r.Add(message[p++]);}else r.Add(message[p++]);}if(a!=args.Length)throw new System.Exception("oracle arguments");return r.ToArray();}
 static byte[] Expected(byte[] s,byte[] message,int contact,out int id){
  int flags=s[0x5f69],kind=flags%8;byte[] name=S(s,0x5f58);id=0;
  switch(contact){
   case 3: for(int i=0;i<5;i++)if(s[0x7f74+i]!=255){id=0x280;return F(message,id,S(s,0x5892+22*((s[0x7f74+i]+40)%256)));}id=0x281;return F(message,id);
   case 4:id=0x26f+kind;return F(message,id);
   case 5:bool capital=false;for(int j=0;j<6;j++)capital|=s[0x1184+j*32]==0;if(capital){id=0x243;return F(message,id,S(s,W(s,0x8de+kind*2)),name);}if(kind==6){id=0x245;return F(message,id,name);}id=0x244;return F(message,id,S(s,W(s,0x8de+kind*2)),S(s,flags>=128?0x8b0c:0x8b13),name);
   case 7:id=0x26e;return F(message,id,S(s,W(s,0x8de+2*(s[W(s,0xc2ce)+49]%16))));
   case 8:id=0x268;var r=new System.Collections.Generic.List<byte>(F(message,id));r.AddRange(s[0x6a9a]==255?F(message,0x26a):F(message,0x269,S(s,W(s,0x728+2*s[0x6a9a]))));return r.ToArray();
  }throw new System.Exception("oracle contact");
 }
 static void Equal(byte[] a,byte[] b,string label){if(a.Length!=b.Length)throw new System.Exception(label+" length");for(int i=0;i<a.Length;i++)if(a[i]!=b[i])throw new System.Exception(label+" byte "+i);}
 static int Slot(int code){int hi=code>>8,lo=code&255;if(hi==130)return ((lo+96)&255)+235;int n=lo<=57?lo-47:lo<=90?lo-54:lo<=122?lo-60:lo-65;return hi==129?n:(hi-146)*188+590+n;}
 public static long Run(byte[] main,byte[] message,byte[] pat,byte[] bank){
  byte[] state=new byte[65536];System.Array.Copy(main,0x3d350,state,0,main.Length-0x3d350);state[0xcae]=0;state[0xc2ce]=0xb6;state[0xc2cf]=0x12;
  var m=new Sea2.Prototype.JohnCityNpcText(bank);long count=0;int raster=0;
  for(int test=0;test<320;test++){
   byte[] s=(byte[])state.Clone();int contact=test<256?5:test<281?3:test<297?7:test<305?4:8;
   if(contact==5){s[0x5f69]=(byte)test;if((test&16)!=0)for(int j=0;j<6;j++)s[0x1184+j*32]=255;}
   if(contact==3){for(int j=0;j<5;j++)s[0x7f74+j]=255;s[0x7f78]=(byte)(test-256);}
   if(contact==7)s[0x12e7]=(byte)(test-281);
   if(contact==4)s[0x5f69]=(byte)(test-297);
   if(contact==8&&(test&1)==0)s[0x6a9a]=255;
   byte[] before=(byte[])s.Clone();int expectedId,id;byte[] expected=Expected(s,message,contact,out expectedId),actual=m.Resolve(contact,s,out id);
   if(id!=expectedId)throw new System.Exception("message selector "+test);Equal(expected,actual,"formatted source "+test);Equal(before,s,"all64K immutable "+test);count+=65536+actual.Length;
   if(test%23==0||contact==4){
    byte[] canvas=new byte[307200],want=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=want[i]=(byte)((i/7)%16);
    m.Draw(canvas,actual);int x=0,y=0;
    for(int i=0;i<expected.Length;){if(expected[i]==10){x=0;y++;i++;continue;}if(x==16){x=0;y++;}int code=expected[i]*256+expected[i+1];i+=2;int n=Slot(code)-1,at=28*n+8*(n/18);byte[] g=m.Glyph(code);for(int k=0;k<28;k++)if(g[k]!=pat[at+k])throw new System.Exception("source PAT "+code);
     for(int dy=0;dy<14;dy++)for(int dx=0;dx<16;dx++)if((pat[at+2*dy+dx/8]&(128>>(dx%8)))!=0)want[(216+24*y+dy)*640+144+16*x+dx]=0;x++;
    }Equal(canvas,want,"full307200 raster");count+=307200;raster++;
   }
  }
  byte[] allFF=(byte[])state.Clone();for(int i=0;i<5;i++)allFF[0x7f74+i]=255;int fallback;Equal(m.Resolve(3,allFF,out fallback),F(message,0x281),"fiveFF fallback");if(fallback!=0x281)throw new System.Exception("fallback selector");
  foreach(int c in new[]{3,4,5,7,8}) {
   byte[] partial=(byte[])state.Clone();System.Array.Clear(partial,0,0xca4);System.Array.Clear(partial,0x8a19,65536-0x8a19);partial[0xc2ce]=0xb6;partial[0xc2cf]=0x12;
   int expectedId,id;byte[] expected=Expected(state,message,c,out expectedId);Equal(expected,m.Resolve(c,partial,out id),"partial career must retain immutable original strings "+c);if(expectedId!=id)throw new System.Exception("partial selector");count+=expected.Length;
  }
  System.Console.WriteLine("PASS 5 partial-career zero-padding negative controls: immutable subtype/prefix/specialty strings never silently empty");
  byte[] bad=(byte[])bank.Clone();bad[bad.Length-1]^=1;bool rejected=false;try{new Sea2.Prototype.JohnCityNpcText(bad);}catch(System.IO.InvalidDataException){rejected=true;}if(!rejected)throw new System.Exception("corrupt accepted");
  System.Console.WriteLine("PASS NPC remaining320 sourceDS branch fixtures/25goods/16actor-subtypes/256portflags/bothcapital-gates/two-partcontact8/"+raster+" full307200 sourcePAT rasters/all64Kimmutable; not normalPlayer or original wait timing");return count;
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnCityNpcText.cs')+"`n"+$oracle)
$main=[IO.File]::ReadAllBytes('F:/test/DHH2/MAIN.EXE')
$message=[IO.File]::ReadAllBytes('F:/test/DHH2/MESSAGE.DAT')
$pat=[IO.File]::ReadAllBytes('F:/test/DHH2/1.PAT')
$h=[Security.Cryptography.SHA256]::Create()
try {
 foreach($entry in @(@($main,'16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'),@($message,'f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'),@($pat,'c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'))){if([BitConverter]::ToString($h.ComputeHash([byte[]]$entry[0])).Replace('-','').ToLowerInvariant() -ne $entry[1]){throw 'source identity'}}
}finally{$h.Dispose()}
$n=[NpcRemainingOracle]::Run($main,$message,$pat,[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-city-npc-remaining.bytes'))
Write-Output "PASS $n measured bytes/assertions"
