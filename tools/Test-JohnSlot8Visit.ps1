$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Text;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`n"
foreach($n in @('JohnSlot8Visit','JohnFacility1MenuScreen','JohnFacility1Resources','JohnPostedQuoteScreen','JohnPostedQuoteCursor','JohnPostedQuote','JohnQuantityInput','JohnQuantityScreen','JohnWindowRestore','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnWaitIndicator')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype { public static class Slot8Oracle {
 static int assertions,routes; static long now;
 static void Check(bool b,string m){assertions++;if(!b)throw new Exception(m);}
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static byte[] Font(byte ch){byte[] g=new byte[8];for(int i=0;i<8;i++)g[i]=(byte)(ch+i*17);return g;}
 static void Put(byte[] s,int at,int value,int count){for(int i=0;i<count;i++)s[at+i]=(byte)(value>>(8*i));}
 static byte[] DS(int cash,int balance,bool animated){byte[] s=new byte[65536];s[0xde6]=1;s[0xca4]=(byte)(animated?1:0);Put(s,0x12ae,cash,4);int q=balance/100;if(balance<0&&balance%100!=0)q--;Put(s,0x12b2,q,2);s[0x12b4]=(byte)(balance-q*100);s[0x125a+13]=1;for(int i=0;i<30;i++)s[0x2e1b+i]=255;s[0x2e1b]=69;Put(s,0x12b6+50*69+26,31,2);return s;}
 static int Balance(byte[] s){return (short)(s[0x12b2]|s[0x12b3]<<8)*100+s[0x12b4];}
 static void Bounds(byte[] before,byte[] after){for(int i=0;i<65536;i++)if(i<0x12ae||i>0x12b4)Check(before[i]==after[i],"extra DS write "+i);}
 static void Restore(JohnSlot8Visit v,byte[] c){int n=0;while(v.Restoring){Check(!v.Key(c,13)&&!v.Click(c,490,160),"restore input");now+=20000;v.Poll(c,now);Check(++n<100,"restore stuck");}}
 static void Ack(JohnSlot8Visit v,byte[] c){Check(v.Stage==JohnSlot8Visit.Phase.Wait,"expected wait "+v.Stage);byte[] before=v.State();Check(!v.Key(c,65),"wait accepted letter");Check(v.Key(c,13),"ACK failed");Restore(v,c);}
 static JohnSlot8Visit Open(byte[] s,byte[] c){now=0;for(int i=0;i<c.Length;i++)c[i]=(byte)(i%16);byte[] before=(byte[])c.Clone();var v=new JohnSlot8Visit(s,c,Load,Font,new JohnDriverIrqClock(),delegate(int n){Check(n==100,"wrong RNG domain");return 0;});for(int y=0;y<480;y++)for(int x=0;x<640;x++)if(x<480||x>=568||y<144||y>=268)Check(c[y*640+x]==before[y*640+x],"initial MENU0 painted outside snapshot");return v;}
 static void Choose(JohnSlot8Visit v,byte[] c,int row){Check(v.Stage==JohnSlot8Visit.Phase.Menu,"expected menu");for(int i=0;i<row;i++)v.Key(c,31);Check(v.Key(c,13),"menu select");Restore(v,c);}
 static void Number(JohnSlot8Visit v,byte[] c,int n){Check(v.Stage==JohnSlot8Visit.Phase.Quantity,"expected number");foreach(char ch in n.ToString())v.Key(c,ch);Check(v.Key(c,13),"quantity submit");Restore(v,c);}
 static void Transaction(bool animation,int row,int cash,int balance,int amount,int resultCash,int resultBalance,int first,int second,int result1,int result2){byte[] s=DS(cash,balance,animation),c=new byte[307200];var v=Open(s,c);Choose(v,c,row);Check(v.Message==first,"first message");Ack(v,c);Check(v.Stage==JohnSlot8Visit.Phase.Quantity&&v.Message==second,"numeric prompt");Number(v,c,amount);Check(v.Message==result1&&v.Stage==JohnSlot8Visit.Phase.Wait,"first result");Check(BitConverter.ToInt32(v.State(),0x12ae)==cash&&Balance(v.State())==balance,"early mutation");Ack(v,c);Check(v.Message==result2,"second result");Check(BitConverter.ToInt32(v.State(),0x12ae)==cash&&Balance(v.State())==balance,"early finalACK mutation");Ack(v,c);Check(v.Stage==JohnSlot8Visit.Phase.Menu,"menu return");Check(BitConverter.ToInt32(v.State(),0x12ae)==resultCash&&Balance(v.State())==resultBalance,"transaction amounts "+row);Bounds(s,v.State());Check(BitConverter.ToInt32(s,0x12ae)==cash,"input modified");routes++;}
 public static void Run(){foreach(bool animation in new[]{false,true}){
  Transaction(animation,0,2000,0,123,1877,123,0x68,0x69,0x6a,0x67);
  Transaction(animation,1,1000,123,23,1023,100,0x67,0x6c,0x6e,0x67);
  Transaction(animation,2,1000,0,100,1100,-100,0x72,0x73,0x74,0x75);
  Transaction(animation,3,1100,-100,100,1000,0,0x95,0x77,0x78,0x75);
  byte[] s=DS(1000,0,animation),c=new byte[307200];var v=Open(s,c);Choose(v,c,0);Check(v.Message==0x64,"authentic poor cash panel");byte[] ui=Load("john-dialogue-ui.bytes");for(int yy=0;yy<16;yy++)for(int xx=0;xx<16;xx++)Check(c[(272+yy)*640+344+xx]==(((ui[0x20b0+2*yy+xx/8]>>(7-xx%8))&1)!=0?2:0),"source31..56 wait indicator");Ack(v,c);Check(v.Stage==JohnSlot8Visit.Phase.Menu,"panel restore return");Bounds(s,v.State());Check(Balance(v.State())==0&&BitConverter.ToInt32(v.State(),0x12ae)==1000,"refusal wrote");v.Key(c,27);Restore(v,c);Check(v.Stage==JohnSlot8Visit.Phase.Wait&&v.Message==0xa4,"exit MSGA4 before return");Ack(v,c);Check(v.Stage==JohnSlot8Visit.Phase.Finished,"exit ACK return");routes++;
 }
 int oldAssertions=assertions;
 foreach(bool animation in new[]{false,true}){
  byte[] ds=DS(1000,0,animation),canvas=new byte[307200];var visit=Open(ds,canvas);Choose(visit,canvas,2);Ack(visit,canvas);
  Check(visit.Stage==JohnSlot8Visit.Phase.Quantity,"slider needs real quantity");
  foreach(int[] p in new[]{new[]{524,300},new[]{625,300},new[]{550,295},new[]{550,304}})Check(!visit.Click(canvas,p[0],p[1])&&!visit.PointerCaptured&&visit.Value==0,"initial halfopen slider boundary");
  int cap=visit.Maximum;Check(visit.Click(canvas,550,296)&&visit.PointerCaptured&&visit.Value==cap/4,"slider initial fraction");
  byte[] saved=(byte[])canvas.Clone();Check(!visit.Key(canvas,13)&&!visit.Click(canvas,620,300),"captured slider owns keys/clicks");
  Check(visit.Pointer(canvas,550,296,true)&&visit.Value==cap/4,"same accepted pair");for(int i=0;i<canvas.Length;i++)Check(saved[i]==canvas[i],"same pair no repaint");
  Check(visit.Pointer(canvas,626,999,true)&&visit.Value==cap/4,"outside x ignored not clamped");
  Check(visit.Pointer(canvas,625,-500,true)&&visit.Value==cap,"held right endpoint and y unbounded");
  Check(visit.Pointer(canvas,535,999,true)&&visit.Value==cap/10,"held source tenth");
  Check(visit.Pointer(canvas,600,300,false)&&!visit.PointerCaptured&&visit.Value==cap/10,"release MUST NOT sample600");
  Check(!visit.Pointer(canvas,525,300,true)&&!visit.Key(canvas,32),"uncaptured ignored pointer and numeric Space ignored");
  Bounds(ds,visit.State());Number(visit,canvas,0); // Existing cap/10 followed digit0 ->cap; economic writes still only after ACK.
  Check(visit.Message==0x74&&BitConverter.ToInt32(visit.State(),0x12ae)==1000,"slider confirm no early cash");
 }
 Console.WriteLine("PASS slot8 slider twoanimationroutes/halfopen-start-inclusive-held-right/no-held-y-bound/no-release-sample/inputexclusion/wholecanvas-unchanged-onduplicate/"+(assertions-oldAssertions)+" assertions");
 Console.WriteLine("PASS slot8 "+routes+" animated/immediate source transaction+actor69-refusal+MSGA4 routes/"+assertions+" assertions/ACK-beforeDSwrites/full64Kbounds/inputclones; component not actualPlayer");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.Slot8Oracle]::Run()
