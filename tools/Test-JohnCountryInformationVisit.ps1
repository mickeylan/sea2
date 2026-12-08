$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`nusing System.Text;`n"
foreach($name in @('JohnWindowRestore','JohnWaitIndicator','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnFacility1Resources','JohnCountryInformationResources','JohnPostedQuote','JohnPostedQuoteCursor','JohnPostedQuoteScreen','JohnCountryInformationScreen','JohnFacility1MenuScreen','JohnPriceChoice','JohnCountryInformationVisit')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class CountryVisitOracle {
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static byte[] Ascii(byte c){var b=new byte[8];for(int i=0;i<8;i++)b[i]=c==32?(byte)0:(byte)(c+i*17);return b;}
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static byte[] State(int country,uint money){var s=new byte[65536];int at=0x117a+32*country;s[at+2]=255;s[at+4]=new byte[]{17,3,61,52,27,59}[country];for(int i=0;i<4;i++)s[0x12ae+i]=(byte)(money>>(8*i));return s;}
 static void Bounds(byte[] original,byte[] actual,bool paid,int country){for(int i=0;i<65536;i++){if(i==0xbb3a||i==0xbb3b)continue;if(paid&&i>=0x12ae&&i<0x12b2)continue;Check(original[i]==actual[i],"unexpected DS write "+i);}int p=0x117a+32*country;Check(actual[0xbb3a]==(byte)p&&actual[0xbb3b]==(byte)(p>>8),"BB3A actual pointer");}
 static byte[] FinishCanvas(byte[] original,byte[] message){
  byte[] c=(byte[])original.Clone(),ui=Load("john-dialogue-ui.bytes");var r=new JohnCountryInformationResources(Load("john-country-information.bytes"));r.LoadInformationPorts(Load("john-country-information-ports.bytes"));new JohnPostedQuoteScreen(ui).DrawPortText(c,message,r.Glyph,24,Ascii);
  // Independent original B5F6 three pattern blits x3 columns x4 rows.
  for(int row=0;row<4;row++)for(int col=0;col<3;col++)for(int part=0;part<3;part++){
   int px=96+128*col+(part==0?0:64),py=176+64*row+(part==1?32:0),height=part==0?64:32,source=part==2?0x3da0:0x3ca0;
   for(int y=0;y<height;y++)for(int x=0;x<64;x++)c[(py+y)*640+px+x]=(byte)((ui[source+y*8+x/8]>>(7-x%8))&1);
  }return c;
 }
 public static void Run(){int routes=0;
  for(int country=0;country<6;country++)foreach(uint money in new uint[]{0,99,100,65536,0x7fffffff,0x80000000,0xffffffff}){
   byte[] s=State(country,money),c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)(i%16);byte[] original=(byte[])c.Clone();var visit=new JohnCountryInformationVisit(s,c,Load,Ascii,new JohnDriverIrqClock());Check(visit.Stage==JohnCountryInformationVisit.Phase.Countries&&visit.Message==0xa2,"entryA2+selector");
   for(int j=0;j<country;j++)visit.Key(c,31);visit.Key(c,13);Check(visit.Stage==JohnCountryInformationVisit.Phase.Confirmation&&visit.Message==0x56,"source confirmation");
   Check(!visit.Click(c,490,161),"confirmation click fell through");visit.Key(c,13);
   bool paid=money>=100&&money<0x80000000;Check(visit.Paid==paid,"signedDWORD100 eligibility");uint result=BitConverter.ToUInt32(visit.State(),0x12ae);Check(result==(paid?money-100:money),"SUB/SBB100");Bounds(s,visit.State(),paid,country);
   Check(!visit.Key(c,0),"zero acknowledged wait");Check(!visit.PollWait(c,0)&&visit.WaitToggles==0,"countrywait F124 start");Check(visit.PollWait(c,400000)&&visit.WaitToggles==1,"countrywait originaltimeout toggles withoutpageadvance");Check(BitConverter.ToUInt32(visit.State(),0x12ae)==result,"blink cannotrepeatdebit");Bounds(s,visit.State(),paid,country);for(int key=1;key<256;key++)if(key!=13&&key!=27&&key!=48&&key!=32)Check(!visit.Key(c,key),"source59D7 rejects unaccepted rawcountrywait key "+key);if(paid){Check(visit.Stage==JohnCountryInformationVisit.Phase.InformationWait&&visit.Message==0x355,"source leader>=7 report");visit.Key(c,13);Check(visit.Stage==JohnCountryInformationVisit.Phase.LocationWait&&visit.Message==0x59,"source place message");}else Check(visit.Stage==JohnCountryInformationVisit.Phase.RefusalWait&&visit.Message==0xa3,"source insufficient message");
   var endResources=new JohnCountryInformationResources(Load("john-country-information.bytes"));endResources.LoadInformationPorts(Load("john-country-information-ports.bytes"));byte[] finalRaw=paid?endResources.FormatMessage(0x59,endResources.InformationPort(s[0x117a+32*country+4])):endResources.Message(0xa3),finishExpected=FinishCanvas(original,finalRaw);visit.Key(c,27);Check(visit.Stage==JohnCountryInformationVisit.Phase.Finished,"return to caller");for(int i=0;i<c.Length;i++)Check(c[i]==finishExpected[i],"source D471B6E0 lower pattern/latest upper message preserved");Check(!visit.Key(c,13),"double charged after finish");byte[] expectedInput=State(country,money);for(int i=0;i<s.Length;i++)Check(s[i]==expectedInput[i],"input mutated");routes++;
  }
  for(int key=0;key<2;key++){byte[] s=State(0,1000),c=new byte[307200];var v=new JohnCountryInformationVisit(s,c,Load,Ascii,new JohnDriverIrqClock());v.Key(c,13);if(key==0)v.Key(c,27);else{v.Key(c,28);v.Key(c,13);}Check(!v.Paid&&v.Message==0x57&&v.Stage==JohnCountryInformationVisit.Phase.RefusalWait,"No/Esc must not invoke haggling or payment");Bounds(s,v.State(),false,0);v.Key(c,13);byte[] expected=FinishCanvas(new byte[307200],new JohnCountryInformationResources(Load("john-country-information.bytes")).Message(0x57));for(int i=0;i<c.Length;i++)Check(c[i]==expected[i],"No/Esc latest57 plus source lower pattern");routes++;}
  {byte[] s=State(0,1000),c=new byte[307200];var v=new JohnCountryInformationVisit(s,c,Load,Ascii,new JohnDriverIrqClock());v.Key(c,27);Check(v.Stage==JohnCountryInformationVisit.Phase.Finished&&!v.Paid,"selector cancel");byte[] a=v.State();for(int i=0;i<a.Length;i++)Check(a[i]==s[i],"cancel DS");routes++;}
  for(int leader=0;leader<7;leader++){byte[] s=State(0,1000),c=new byte[307200];s[0x117c]=(byte)leader;var v=new JohnCountryInformationVisit(s,c,Load,Ascii,new JohnDriverIrqClock());v.Key(c,13);v.Key(c,13);Check(v.Message==0x58&&v.Paid,"source report leader0..6");v.Key(c,13);Check(v.Message==0x59,"report location wait");v.Key(c,13);Check(v.Stage==JohnCountryInformationVisit.Phase.Finished,"report final wait");routes++;}
  {byte[] s=State(0,1000),c=new byte[307200];s[0x117e]=0;for(int i=0;i<c.Length;i++)c[i]=(byte)(i%16);byte[] before=(byte[])c.Clone();var v=new JohnCountryInformationVisit(s,c,Load,Ascii,new JohnDriverIrqClock());v.Key(c,13);bool refused=false;try{v.Key(c,13);}catch(NotSupportedException){refused=true;}Check(refused&&!v.Paid&&v.Stage==JohnCountryInformationVisit.Phase.Finished,"unknown runtime location must refuse before charge without dead modal");Check(BitConverter.ToUInt32(v.State(),0x12ae)==1000,"failure charged");for(int i=0;i<c.Length;i++)Check(before[i]==c[i],"failure underlay restore");routes++;}
  int stripPixels=0;
  for(int action=0;action<3;action++){
   byte[] s=State(0,1000),c=new byte[307200];s[0xca4]=1;for(int i=0;i<c.Length;i++)c[i]=(byte)((i*13+i/640)%16);byte[] original=(byte[])c.Clone();var clock=new JohnDriverIrqClock();var v=new JohnCountryInformationVisit(s,c,Load,Ascii,clock);byte[] visible=(byte[])c.Clone();
   if(action==2)Check(v.Click(c,500,164),"selector pointer");else Check(v.Key(c,action==0?27:13),"selector key");
   Check(v.Stage==JohnCountryInformationVisit.Phase.SelectorRestore,"796D must precede country callback");for(int i=0;i<c.Length;i++)Check(c[i]==visible[i],"no immediate selector pop");
   byte[][] rows=new JohnCountryInformationResources(Load("john-country-information.bytes")).CountryRows();int max=0;foreach(byte[] row in rows)max=Math.Max(max,row.Length);int width=(max+4)*8+8;var expected=(byte[])visible.Clone();
   for(int pair=0;pair<=10;pair++){
    Check(!v.Key(c,13)&&!v.Key(c,27)&&!v.Click(c,500,164),"restore blocks all input");Check(!v.Paid&&v.Message==0xa2,"no premature confirmation/payment");byte[] pending=v.State();for(int j=0;j<65536;j++)Check(pending[j]==s[j],"callback DS before final wait");
    v.PollWait(c,pair*20000L);for(int k=0;k<8;k++){int a=144+8*pair+k,b=144+172-8-8*pair+k;Array.Copy(original,a*640+480,expected,a*640+480,width);Array.Copy(original,b*640+480,expected,b*640+480,width);}
    for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"source top/bottom strip order/unchanged outside "+pair+":"+i);stripPixels++;}
    Check(v.Stage==JohnCountryInformationVisit.Phase.SelectorRestore,"final strip still owes F1 wait");Check(clock.Busy,"each pair owns shared F1");Check(!v.PollWait(c,pair*20000L),"no elapsed IRQ credit");
   }
   Check(v.PollWait(c,220000),"final wait dispatch");Check(v.SelectorRestoreWaits==11&&!clock.Busy,"all eleven waits including final overlap");Check(v.Stage==(action==0?JohnCountryInformationVisit.Phase.Finished:JohnCountryInformationVisit.Phase.Confirmation),"callback only after 796D");Check(!v.Paid,"selection cannot debit");if(action==0){byte[] target=FinishCanvas(original,new JohnCountryInformationResources(Load("john-country-information.bytes")).Message(0xa2));for(int i=0;i<c.Length;i++)Check(c[i]==target[i],"animated cancel sourceB6E0/latestA2");}
  }
  int confirmationPixels=0;
  for(int action=0;action<5;action++){
   byte[] s=State(0,action==4?99u:1000u),c=new byte[307200];s[0xca4]=1;for(int i=0;i<c.Length;i++)c[i]=(byte)((i*11+i/640)%16);byte[] original=(byte[])c.Clone();var clock=new JohnDriverIrqClock();var v=new JohnCountryInformationVisit(s,c,Load,Ascii,clock);v.Key(c,13);for(int pair=0;pair<=11;pair++)v.PollWait(c,20000L*pair);Check(v.Stage==JohnCountryInformationVisit.Phase.Confirmation,"animated selector completed before confirmation");
   var resources=new JohnCountryInformationResources(Load("john-country-information.bytes"));var renderer=new JohnPostedQuoteScreen(Load("john-dialogue-ui.bytes"));byte[] target=(byte[])original.Clone();renderer.DrawPortText(target,resources.Message(0xa2),resources.Glyph,24,Ascii);renderer.DrawPortText(target,resources.Message(0x56),resources.Glyph,24,Ascii);var cursor=renderer.LastPortCursor;int x=312,y=cursor.Y+(cursor.XByte==32?0:24)+40;
   if(action==1)v.Key(c,28);byte[] visible=(byte[])c.Clone();v.Key(c,action==2?27:action==3?48:13);Check(v.Stage==JohnCountryInformationVisit.Phase.ConfirmationRestore&&!v.Paid&&v.Message==0x56,"48F3 before callback and debit");for(int i=0;i<c.Length;i++)Check(c[i]==visible[i],"no instant confirmation pop");byte[] retained=v.State(),expected=(byte[])visible.Clone();
   for(int pair=0;pair<4;pair++){
    Check(!v.Key(c,13)&&!v.Key(c,27)&&!v.Click(c,500,164),"confirmationrestore blocks input");v.PollWait(c,220000L+20000L*pair);
    for(int k=0;k<8;k++){int top=y+8*pair+k,bottom=y+56-8-8*pair+k;Array.Copy(target,top*640+x,expected,top*640+x,144);Array.Copy(target,bottom*640+x,expected,bottom*640+x,144);}
    for(int i=0;i<c.Length;i++){Check(c[i]==expected[i],"confirmation four source strip pairs/fullcanvas");confirmationPixels++;}byte[] pending=v.State();for(int i=0;i<65536;i++)Check(pending[i]==retained[i],"no state callback before lastwait");Check(v.Stage==JohnCountryInformationVisit.Phase.ConfirmationRestore&&!v.Paid&&v.Message==0x56&&clock.Busy,"lastpair owes wait before approval");Check(!v.PollWait(c,220000L+20000L*pair),"no elapsed IRQ replay");
   }
   v.PollWait(c,300000);Check(v.ConfirmationRestoreWaits==4,"four confirmation waits incl overlapping final pair");Check(v.Stage==(action==0?JohnCountryInformationVisit.Phase.InformationWait:JohnCountryInformationVisit.Phase.RefusalWait),"post796D callback dispatch");Check(v.Message==(action==0?0x355:action==4?0xa3:0x57),"original report/refusal message");Check(v.Paid==(action==0)&&BitConverter.ToUInt32(v.State(),0x12ae)==(action==0?900u:action==4?99u:1000u),"debit only afterYes finalwait");Bounds(s,v.State(),action==0,0);
  }
  Console.WriteLine("PASS country confirmation48F3 five animated Yes/No/Esc/0/insufficient routes/20sharedF1waits/"+confirmationPixels+" independentfullcanvaspixels/noDS-payment-before-finalwait/input-exclusion; NOT full enclosing country return");
  Console.WriteLine("PASS country selector796D keyboard/cancel/pointer 33 sharedF1 waits/"+stripPixels+" independent fullcanvas pixels/input+DS isolation/finalwait-before-callback");
  Console.WriteLine("PASS D321 "+routes+" rendered routes/all6countries/signedmoneyedges100SUB-SBB/No+Esc+cancel/nohaggling/BB3Apointer/fullDSwritebounds/full307200-sourceB6E0-latestA2-57-A3-59/exceptionrollbackpreserved/doublepaymentrefusal/MSG58+355->59; fixture syntheticASCII, NOT normalPlayer acceptance");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.CountryVisitOracle]::Run()
