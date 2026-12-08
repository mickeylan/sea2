$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnDailyFleetRoutes.cs')
$oracle=@'
using System;
using Sea2.Prototype;
public static class DailyRoutesCheck {
 static long checks; static void C(bool v,string m){checks++;if(!v)throw new Exception(m);}
 static int W(byte[] b,int p){return b[p]|b[p+1]<<8;} static void W(byte[] b,int p,int v){b[p]=(byte)v;b[p+1]=(byte)(v>>8);}
 public static void Gate(byte[] masks){
  int f=0x2e76+133;byte[] r=new byte[16];W(r,0,100);W(r,2,200);for(int i=0;i<4;i++)W(r,4+2*i,65535);
  for(int route=0;route<4;route++){
   byte[] ds=new byte[65536];W(ds,0xc2d4,0x2e76);W(ds,f,route==0?101:100);W(ds,f+2,200);W(ds,f+4,100);W(ds,f+6,200);W(ds,f+12,route==0?0x8000:route==1?0x4800:0x4100);if(route==3){W(ds,f,0);W(ds,f+2,0);}
   byte[] before=(byte[])ds.Clone(),expected=(byte[])ds.Clone();bool refused=false;byte[] after=null;
   try{after=JohnDailyFleetRoutes.GateNoncurrent(ds,f,r,1,masks);}catch(NotSupportedException){refused=true;}
   C(refused==(route==3),"gate visible4317 atomic refusal");if(route==0)W(expected,f+12,0);else if(route==1)W(expected,f+12,0x6a01);else if(route==2)W(expected,f+12,0x6b01);
   for(int i=0;i<65536;i++){C(ds[i]==before[i],"gate input immutable");if(!refused)C(after[i]==expected[i],"gate endpoint-equality flags/source33EC-before-clear "+route+"/"+i);}
  }
  Console.WriteLine("PASS gate4432 four endpoint-equality/bit08/bit40/visible-refusal routes/fullDS source flag oracle");
 }
 public static void Natural(byte[] real,byte[] masks,string log){
  var records=System.Text.RegularExpressions.Regex.Matches(log,@"FACILITY_SLEEP_FLEET fleet=(\d+)/record=([0-9A-F-]+)");int measured=0;
  foreach(System.Text.RegularExpressions.Match m in records){int n=int.Parse(m.Groups[1].Value);if(n==0)continue;byte[] ds=new byte[65536];int f=0x2e76+133*n;string[] hex=m.Groups[2].Value.Split('-');C(hex.Length==43,"natural source record length");for(int i=0;i<43;i++)ds[f+i]=Convert.ToByte(hex[i],16);W(ds,0xc2d4,0x2e76);ds[0xc2ea]=(byte)n;byte[] before=(byte[])ds.Clone();
   byte[] after=JohnDailyFleetRoutes.PlanNoncurrent(ds,f,real,622,masks);for(int i=0;i<65536;i++){C(ds[i]==before[i],"natural caller immutable");if(i!=f+12&&i!=f+13&&(i<f+16||i>=f+24))C(ds[i]==after[i],"natural write bounds");}C((after[f+13]&64)==0||(after[f+13]&40)==40,"natural routeflag contract");for(int d=0;d<4;d++)if((W(after,f+12)&W(masks,2*d))!=0)C(W(after,f+16+2*d)<622,"natural node count not allocation capacity");
   byte[] expected=(byte[])after.Clone();int offset=W(after,f+16+2*(W(after,f+12)&7))*16;int x=W(real,offset)&32767,y=W(real,offset+2);W(expected,f,unchecked((short)(x+2160))%2160);W(expected,f+2,unchecked((short)(y+1080))%1080);
   byte[] moved=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks);for(int i=0;i<65536;i++){C(ds[i]==before[i],"natural movement input immutable");C(moved[i]==expected[i],"natural gate-A22A-A340 nextnode/fullDS "+n+"/"+i);}measured++;
  }
  C(measured>0,"fresh natural observations absent");Console.WriteLine("PASS natural booking-state "+measured+" noncurrentAD79-4432-3516-A22A-A340 fixture projections/fullDS-clones-and-writebounds; STATIC REPLAY not elapsed daily Player acceptance");
 }
 static void StopFound(byte[] masks){
  byte[] r=new byte[64];for(int n=0;n<4;n++){W(r,16*n,100+100*n);W(r,16*n+2,200);for(int e=0;e<4;e++)W(r,16*n+4+2*e,65535);}
  W(r,4,1);r[12]=1;W(r,20,2);r[28]=1;W(r,22,3);r[29]=0;W(r,24,0);r[30]=1;W(r,36,1);r[44]=1;W(r,52,1);r[60]=0;
  int f=0x2e76+133;byte[] ds=new byte[65536];W(ds,0xc2d4,0x2e76);W(ds,f,300);W(ds,f+2,200);W(ds,f+4,100);W(ds,f+6,200);W(ds,f+12,0x4100);
  byte[] got=JohnDailyFleetRoutes.PlanNoncurrent(ds,f,r,4,masks);C(W(got,f+16)==1&&W(got,f+18)==0&&(got[f+13]&8)!=0,"3798 immediate-found must stop remaining zero-cost branching edges");
  Console.WriteLine("PASS 3798 immediate-found branch with zero-cost trailing reciprocal edge");
 }
 static void Destination(){
  for(int bits=0;bits<1024;bits++)for(int unit=0;unit<10;unit++){
   byte[] ds=new byte[65536];int index=20+unit,f=0x2e76+133*index;ds[0xc2ea]=(byte)index;W(ds,f,300);W(ds,f+2,400);ds[f+27]=2;ds[f+28]=7;ds[f+38]=8;for(int j=0;j<10;j++)ds[0x2e76+133*(20+j)+41]=(byte)(((bits>>j)&1)*16);W(ds,0x5f54+22*9,500);W(ds,0x5f54+22*9+2,600);
   int free=0;for(int j=0;j<10;j++){bool same=unit>=1&&unit<=4?j>=1&&j<=4:unit<=6?j>=5&&j<=6:j>=7; // source unit0 joins5/6, not1..4
    if(same&&((bits>>j)&1)==0)free++;}
   bool hold=free>=(unit>=1&&unit<=4?2:1);byte[] got=JohnDailyFleetRoutes.DestinationOutside(ds,f,255,9);C(got[f+27]==(hold?0:2)&&got[f+28]==(hold?8:9),"57BE group0+1..4+5..6+7..9 predicate");C(got[f+39]==(hold?5:0),"5891 heldtimer");C(W(got,f+12)==(hold?0:0x4000),"5891 route gate reset");
   if(bits==0||bits==1023){byte[] expected=(byte[])ds.Clone();if(hold){expected[f+27]=0;expected[f+28]=8;expected[f+39]=5;}else{expected[f+28]=9;W(expected,f+4,500);W(expected,f+6,600);W(expected,f+12,0x4000);expected[f+41]&=207;}for(int a=0;a<65536;a++)C(got[a]==expected[a],"5891 fullDS publication");}
  }
  Console.WriteLine("PASS 57BE1024groupflags*10units/sourceunit0special/5891held-or-destination/fullDSedgefixtures");
 }
 public static void Run(byte[] real,byte[] masks){
  Destination();StopFound(masks);int f=0x2e76+133;
  for(int goods=0;goods<256;goods++){
   byte[] ds=new byte[65536];int fleet=0x2e76+133*21,detail=0x6a80+37*9,nation=0x117a+64;ds[0xc2ea]=21;ds[fleet+41]=17;ds[fleet+28]=9;ds[fleet+38]=8;ds[fleet+33]=(byte)goods;ds[fleet+39]=1;W(ds,nation,100);for(int j=0;j<10;j++){ds[0x784+j]=(byte)(12+2*j);ds[detail+14+j]=(byte)(j==0?0:j==1?1:j+2);}
   byte[] expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[0xbdb8]=2;expected[fleet+39]=5;expected[fleet+28]=8;expected[fleet+41]=16;expected[fleet+33]=255;W(expected,fleet+36,13);int category=0;for(int j=9;j>=0;j--)if(ds[0x784+j]>goods)category=j;
   if(goods!=255)for(int j=0;j<10;j++)expected[detail+14+j]=(byte)Math.Max(0,ds[detail+14+j]-(j%3)-(category==j?2:0));int calls=0;
   byte[] got=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks,delegate(int bound){int n=calls++;if(goods!=255&&n<10){C(bound==3,"5C24 ten goods rand3 in order");return n%3;}int k=n-(goods==255?0:10);C(bound==(k==0?2:3)&&k<2,"5C24 crew-delay AFTER ten goods draws");return k==0?1:2;});C(calls==(goods==255?2:12),"5C24 FF sentinel skips goods RNG");for(int a=0;a<65536;a++)C(got[a]==expected[a],"5C24 all256goods-threshold-default/clamp-subtract/finaldiscard fullDS");
  }
  Console.WriteLine("PASS 5C24 all256goods/10orderedrand3-beforecrew-delay/thresholdfallback0/stockclamps/FFskip/fullDS");
  int[] tradeBudgets={0,1,101,65535};
  for(int choice=0;choice<16;choice++)for(int stockDraw=0;stockDraw<3;stockDraw++)foreach(int budget in tradeBudgets){
   byte[] ds=new byte[65536];int fleet=0x2e76+133*21,detail=0x6a80+37*9;ds[0xc2ea]=21;ds[fleet+41]=17;ds[fleet+27]=2;ds[fleet+28]=9;ds[fleet+38]=8;ds[fleet+39]=1;ds[fleet+33]=255;W(ds,fleet+36,budget);for(int j=0;j<10;j++){ds[0x784+j]=(byte)(12+2*j);ds[detail+14+j]=(byte)(20+7*j);}for(int good=10;good<26;good++)W(ds,0x78f4+2*good,good==10?2:100+good*13);for(int j=0;j<10;j++)ds[0x6a80+37*8+14+j]=(byte)(j+1);
   int goods=choice+10,category=0;for(int j=9;j>=0;j--)if(goods<12+2*j)category=j;int basePrice=goods==10?2:100+goods*13;long price=(long)basePrice*(20+7*category+50)/100;bool purchase=budget*100>=price;int quantity=purchase?(int)Math.Min(1000,(budget*100/price)%65536):0;
   byte[] expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[0xbdb8]=2;expected[fleet+27]=0;expected[fleet+28]=8;expected[fleet+39]=5;if(purchase){expected[detail+14+category]=(byte)Math.Min(100,20+7*category+stockDraw+3);W(expected,fleet+36,budget-(int)(quantity*price/100));expected[fleet+33]=(byte)goods;W(expected,fleet+34,quantity);}
   int calls=0;byte[] got=JohnDailyFleetRoutes.ReadyTrade(ds,fleet,delegate(int bound){C(bound==(calls==0?16:3)&&calls<2,"5EB8 exact16-conditional3 RNG order");return calls++==0?choice:stockDraw;});C(calls==(purchase?2:1),"5EB8 insufficient price skips stock draw");calls=0;byte[] connected=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks,delegate(int bound){C(bound==(calls==0?16:3)&&calls<2,"AD79ready2 private preflight cannot consume shared RNG");return calls++==0?choice:stockDraw;});C(calls==(purchase?2:1),"connected5EB8 exact shared draws");for(int a=0;a<65536;a++){C(got[a]==expected[a],"5EB8 independentgoods-price-LOW16quotient-cost/fullDS");C(connected[a]==expected[a],"AD79-5FEF-5EB8-5A7B-5891 fullDS");}
  }
  Console.WriteLine("PASS 5EB8 192readytradefixtures/all16goods*3stockdraws*4budgets/sourceclassifier/LOW16quantity/conditionalRNG/fullDS");
  {
   byte[] ds=new byte[65536];int fleet=0x2e76+133*21;ds[0xc2ea]=21;ds[fleet+41]=17;ds[fleet+27]=2;ds[fleet+28]=9;ds[fleet+38]=8;ds[fleet+39]=1;ds[fleet+33]=255;W(ds,fleet+36,101);for(int g=10;g<26;g++)W(ds,0x78f4+2*g,200);for(int j=0;j<10;j++){ds[0x784+j]=(byte)(12+2*j);ds[0x6a80+37*8+14+j]=(byte)(j+1);}ds[fleet+43+3]=10;ds[fleet+43+8]=16;int draws=0;
   byte[] state=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks,delegate(int bound){C(bound==(draws==0?16:3),"chained5EB8 draws");draws++;return 0;});C(draws==2&&state[fleet+33]==10&&state[fleet+39]==5,"chainedpurchase source-heldtimer5");
   for(int tick=4;tick>=1;tick--){byte[] expected=(byte[])state.Clone();expected[fleet+39]=(byte)tick;byte[] next=JohnDailyFleetRoutes.PortFleetStep(state,real,622,masks,delegate(int bound){throw new Exception("pendingcallbacks no sharedRNG");});for(int a=0;a<65536;a++)C(next[a]==expected[a],"5EB8→four genuine5C0D timer transitions/fullDS");state=next;}
   byte[] done=(byte[])state.Clone();for(int j=0;j<10;j++)done[0x6a80+37*8+14+j]=(byte)Math.Max(0,j+1-(j%3)-(j==0?2:0));done[fleet+43+2]=10;done[fleet+40]=2;done[fleet+33]=255;W(done,fleet+34,0);W(done,fleet+36,3);done[fleet+39]=5;draws=0;
   byte[] finished=JohnDailyFleetRoutes.PortFleetStep(state,real,622,masks,delegate(int bound){int n=draws++;C(bound==(n==10?2:3)&&n<12,"goods-disposal ten3 then2-3 shared draws");return n<10?n%3:n==10?1:2;});C(draws==12,"chainedgoods exact12 shared draws");for(int a=0;a<65536;a++)C(finished[a]==done[a],"5EB8→5C0D→5C24 stock-disposal chain fullDS");
  }
  Console.WriteLine("PASS synthetic sameDS 5EB8purchase-4callbackcountdowns-5C24goods-disposal/ships/budget/fullDS/exactRNG; NOT elapseddays or Player");
  for(int mode=0;mode<3;mode++){
   byte[] ds=new byte[65536];int fleet=0x2e76+133*21;ds[0xc2ea]=21;ds[fleet+41]=17;ds[fleet+27]=2;ds[fleet+28]=9;ds[fleet+38]=8;ds[fleet+39]=1;if(mode==0)ds[0x117a+64+10]=9;if(mode==2)for(int g=10;g<26;g++)W(ds,0x78f4+2*g,65535);byte[] before=(byte[])ds.Clone();bool refused=false;int calls=0;byte[] got=null;
   try{got=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks,delegate(int b){calls++;throw new Exception("5EB8 capital-or-refusal should have no shared draws");});}catch(NotSupportedException){refused=true;}C(refused==(mode!=0)&&calls==0,"5EB8 capital skip/nonpositive price preflight");if(mode==0){W(before,0xbd7c,fleet);before[0xbdb8]=2;before[fleet+39]=5;before[fleet+27]=0;before[fleet+28]=8;for(int a=0;a<65536;a++)C(got[a]==before[a],"5EB8 capital fullDS no pricing/draw");}else for(int a=0;a<65536;a++)C(ds[a]==before[a],"5EB8 price refusal atomic DS");
  }
  Console.WriteLine("PASS 5EB8 capital skips RNG-and-price/all16nonpositive-preflight atomic sharedRNG+DS");
  int[] budgets={0,1,2,3,999,10922,32767,65535};
  for(int country=0;country<6;country++)for(int priority=0;priority<2;priority++)for(int cap=0;cap<3;cap++)foreach(int budget in budgets){
   byte[] ds=new byte[65536];int index=country*10+1,fleet=0x2e76+133*index,nation=0x117a+32*country,detail=0x6a80+37*9;ds[0xc2ea]=(byte)index;ds[fleet+41]=17;ds[fleet+27]=1;ds[fleet+28]=9;ds[fleet+38]=8;ds[fleet+39]=1;W(ds,fleet+36,budget);W(ds,detail,priority);W(ds,detail+4,1-priority);W(ds,detail+2,cap>0?50000:49900);W(ds,detail+6,cap==2?50000:47000);for(int c=0;c<6;c++)ds[detail+8+c]=(byte)(c==country?budget%101:c*13);
   byte[] before=(byte[])ds.Clone(),expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[0xbdb8]=(byte)country;expected[fleet+39]=5;expected[fleet+27]=0;expected[fleet+28]=8;
   if(budget>=2){int p=priority==0?2:6;if(W(ds,detail+p)==50000)p=p==2?6:2;W(expected,detail+p,Math.Min(50000,W(ds,detail+p)+(budget/2)*100));int left=budget-budget/2;W(expected,fleet+36,left);int gain=Math.Min((left*6%65536)/10,100-ds[detail+8+country]);expected[detail+8+country]+=(byte)gain;var order=new System.Collections.Generic.List<int>();for(int round=1;round<=255;round++)for(int c=0;c<6;c++)if(c!=country&&ds[detail+8+c]>=round)order.Add(c);for(int k=0;k<gain&&k<order.Count;k++)expected[detail+8+order[k]]--;}
   byte[] got=JohnDailyFleetRoutes.ReadyInvestment(ds,fleet);byte[] connected=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks,delegate(int bound){throw new Exception("5D2F must not draw shared RNG");});for(int a=0;a<65536;a++){C(ds[a]==before[a],"5D2F caller immutable");C(got[a]==expected[a],"5D2F independent investment-influence/fullDS "+country+"/"+priority+"/"+cap+"/"+budget+"/"+a);C(connected[a]==expected[a],"AD79→5FEF→5D2F connectedfullDS");}
  }
  Console.WriteLine("PASS 5D2F 288investmentfixtures/all6countries/2priorities/50000caps/LOW16sixproduct/independent-roundorderredistribution/fullDS");
  for(int own=0;own<256;own++){
   byte[] ds=new byte[65536];int fleet=0x2e76+133,detail=0x6a80+37*9;ds[0xc2ea]=1;ds[fleet+41]=17;ds[fleet+27]=1;ds[fleet+28]=9;ds[fleet+38]=8;ds[fleet+39]=1;W(ds,fleet+36,2001);ds[detail+8]=(byte)own;for(int c=1;c<6;c++)ds[detail+8+c]=(byte)(c*5);
   byte[] expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[fleet+27]=0;expected[fleet+28]=8;expected[fleet+39]=5;W(expected,fleet+36,1001);W(expected,detail+6,50000);int gain=Math.Min(600,(100-own)&65535);expected[detail+8]=(byte)(own+gain);int remaining=Math.Min(75,gain);for(int round=1;round<=25;round++)for(int c=1;c<6;c++)if(remaining>0&&ds[detail+8+c]>=round){expected[detail+8+c]--;remaining--;}
   byte[] got=JohnDailyFleetRoutes.PortFleetStep(ds,real,622,masks,delegate(int bound){throw new Exception("5D2F influence256 no RNG");});for(int a=0;a<65536;a++)C(got[a]==expected[a],"5D2F all256owninfluence unsigned100-minus-own+bytewrap/fullDS");
  }
  Console.WriteLine("PASS 5D2F all256own-influence/unsigned100-own-wrap/LOW8publication/redistribution-sumlimit/fullDS");
  for(int target=0;target<70;target++)for(int active=0;active<2;active++)for(int held=0;held<2;held++){
   if(target==24)continue;byte[] ds=new byte[65536];int fleet=0x2e76+133*24,other=0x2e76+133*target;ds[0xc2ea]=24;ds[fleet+41]=held==1?(byte)17:(byte)81;W(ds,fleet,300);W(ds,fleet+2,400);ds[fleet+27]=4;ds[fleet+38]=8;ds[other+41]=(byte)active;ds[other+42]=11;W(ds,other,500);W(ds,other+2,600);W(ds,0x5f54+22*8,700);W(ds,0x5f54+22*8+2,800);
   byte[] expected=(byte[])ds.Clone();if(held==1){expected[fleet+27]=0;expected[fleet+28]=8;expected[fleet+39]=5;}else{expected[fleet+27]=(byte)(active==1?4:0);expected[fleet+28]=(byte)(active==1?11:8);W(expected,fleet+4,active==1?500:700);W(expected,fleet+6,active==1?600:800);W(expected,fleet+12,0x4000);expected[fleet+41]&=207;}
   byte[] got=JohnDailyFleetRoutes.DestinationFleetOutside(ds,fleet,255,target);for(int a=0;a<65536;a++)C(got[a]==expected[a],"5959 fullDS held-follow-inactivefallback");
  }
  Console.WriteLine("PASS 5959 69targets*2active*2held/fullDS/target+42/fallback5891AX0/4000-CF");
  // Six-node linear reciprocal graph with original neighbor/cost layout.
  byte[] r=new byte[96];for(int n=0;n<6;n++){W(r,16*n,100+100*n);W(r,16*n+2,200);for(int e=0;e<4;e++)W(r,16*n+4+2*e,65535);if(n>0){W(r,16*n+4,n-1);r[16*n+12]=1;}if(n<5){W(r,16*n+6,n+1);r[16*n+13]=1;}}
  for(int timer=0;timer<2;timer++)for(int stop=0;stop<5;stop++){
   byte[] ds=new byte[65536];int fleet=0x2e76+133*24,nation=0x117a+32*2;ds[0xc2ea]=24;W(ds,0xc2d4,0x2e76);ds[fleet+41]=17;ds[fleet+39]=(byte)timer;ds[fleet+33]=255;ds[fleet+28]=3;ds[fleet+38]=8;ds[nation+10]=2;W(ds,nation,100);for(int j=0;j<4;j++)ds[fleet+29+j]=255;
   for(int j=0;j<10;j++){int p=fleet+43+9*j;ds[p+3]=(byte)(10+j);ds[p+8]=16;}
   byte[] before=(byte[])ds.Clone(),expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[0xbdb8]=2;for(int j=0;j<10;j++)expected[fleet+43+9*j+2]=(byte)(10+j);for(int j=0;j<stop;j++)expected[fleet+29+j]=69;expected[fleet+40]=29;W(expected,fleet+36,13);W(expected,fleet+34,0);expected[fleet+28]=8;expected[fleet+39]=5;
   var bounds=new System.Collections.Generic.List<int>();var values=new System.Collections.Generic.List<int>();for(int j=0;j<4;j++){bounds.Add(2*(j+1));values.Add(j==stop?1:0);if(j==stop)break;bounds.Add(20);values.Add(19);}bounds.Add(3);values.Add(2);int sampled=0;
   byte[] got=JohnDailyFleetRoutes.PortFleetStep(ds,r,6,masks,delegate(int bound){C(sampled<bounds.Count&&bound==bounds[sampled],"5C24 exact conditional shared RNG order");return values[sampled++];});C(sampled==bounds.Count,"5C24 no additional draw");for(int i=0;i<65536;i++){C(ds[i]==before[i],"5C24 caller clone");C(got[i]==expected[i],"5C24-ready shiprefresh-crew-hull-delay-helddestination/fullDS "+timer+"/"+stop+"/"+i);}
  }
  Console.WriteLine("PASS AD79ready5C24 10timer0-1/conditionalcrewbreakfixtures/full10shiprefresh/83F9hull/5B9D-awaycapital/5891held/sharedRNG/fullDS");
  for(int next=1;next<=2;next++){
   byte[] ds=new byte[65536];int fleet=0x2e76+133*24,nation=0x117a+64;ds[0xc2ea]=24;W(ds,0xc2d4,0x2e76);for(int j=21;j<=24;j++)ds[0x2e76+133*j+41]=17;W(ds,fleet,300);W(ds,fleet+2,400);ds[fleet+33]=255;ds[fleet+28]=3;ds[nation+10]=3;ds[nation+3]=(byte)(next==1?0:2);ds[nation+4]=9;W(ds,nation,100);W(ds,0x5f54+22*9,600);W(ds,0x5f54+22*9+2,200);
   byte[] expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[0xbdb8]=2;W(expected,fleet+36,13);expected[fleet+27]=(byte)next;expected[fleet+28]=9;expected[fleet+41]=0;W(expected,fleet+4,600);W(expected,fleet+6,200);W(expected,fleet+12,0x4000);expected=JohnDailyFleetRoutes.AdvanceOutsideNonarrival(expected,fleet,r,6,masks);int sampled=0;
   byte[] got=JohnDailyFleetRoutes.PortFleetStep(ds,r,6,masks,delegate(int bound){C(bound==(sampled==0?2:3)&&sampled<2,"ready-departure exact2-3 draw order/private preflight RNG isolation");return sampled++==0?1:2;});C(sampled==2,"ready-departure shared draw count");C(W(got,fleet)==300&&W(got,fleet+2)==200,"AD79 resumes movement after5C24 clears bit10");for(int a=0;a<65536;a++)C(got[a]==expected[a],"readydeparture fullDS");
  }
  Console.WriteLine("PASS ready5C24-country1-2/5891-departure-4432-A22A-A340 same-call continuation/fullDS/exactshared2-3-privatepreflightisolation");
  for(int kind=3;kind<=7;kind+=4)for(int held=0;held<2;held++)for(int active=0;active<2;active++)for(int wrap=0;wrap<2;wrap++){
   byte[] ds=new byte[65536];int index=kind==3?25:21,fleet=0x2e76+133*index,other=0x2e76+133*30,nation=0x117a+64;ds[0xc2ea]=(byte)index;W(ds,0xc2d4,0x2e76);int actor=wrap==0?0x12b6:0xfff0;W(ds,0xc2ce,actor);ds[(actor+44)&65535]=30;ds[fleet+41]=(byte)(held==1?17:81);ds[other+41]=(byte)active;ds[other+42]=30;W(ds,other,600);W(ds,other+2,200);W(ds,fleet,300);W(ds,fleet+2,400);ds[fleet+33]=255;ds[fleet+28]=3;ds[fleet+38]=9;ds[nation+10]=3;ds[nation+3]=(byte)kind;W(ds,nation,100);W(ds,0x5f54+22*9,600);W(ds,0x5f54+22*9+2,200);
   byte[] expected=(byte[])ds.Clone();W(expected,0xbd7c,fleet);expected[0xbdb8]=2;W(expected,fleet+36,13);expected[fleet+27]=6;expected[fleet+41]&=254;
   if(held==1){expected[fleet+27]=0;expected[fleet+28]=9;expected[fleet+39]=5;}else{expected[fleet+27]=(byte)(active==1?6:0);expected[fleet+28]=(byte)(active==1?30:9);expected[fleet+41]&=207;W(expected,fleet+12,0x4000);W(expected,fleet+4,600);W(expected,fleet+6,200);expected=JohnDailyFleetRoutes.AdvanceOutsideNonarrival(expected,fleet,r,6,masks);}
   int calls=0;byte[] got=JohnDailyFleetRoutes.PortFleetStep(ds,r,6,masks,delegate(int bound){C(bound==(calls==0?2:3)&&calls<2,"5A7B deterministic target no extra shared draw");return calls++==0?1:2;});C(calls==2,"5C24 country6 exact draw count");for(int a=0;a<65536;a++)C(got[a]==expected[a],"ready6-5A7B-5959 fullDS");
  }
  Console.WriteLine("PASS ready5C24-countrykind3and7-next6/5A7B-C2CEactor+44-5959/held-active-inactive/sameAD79movement/fullDS/exactRNG");
  for(int status=0;status<3;status++)for(int draw=0;draw<8;draw++)for(int hidden=0;hidden<2;hidden++){
   byte[] ds=new byte[65536];ds[0xc2ea]=1;W(ds,0xc2d4,0x2e76);W(ds,f,500);W(ds,f+2,200);W(ds,f+4,600);W(ds,f+6,200);W(ds,f+12,0x4100);ds[f+27]=(byte)status;ds[f+28]=3;ds[f+41]=1;int port=0x5f54+22*3;W(ds,port,hidden==0?0:700);W(ds,port+2,hidden==0?0:300);
   byte[] expected=JohnDailyFleetRoutes.GateNoncurrent(ds,f,r,6,masks),before=(byte[])ds.Clone(),after=null;W(expected,f,700);W(expected,f+2,300);expected[f+41]|=48;expected[f+39]=(byte)(draw+7);W(expected,0xbd7c,f);expected[0xbdb8]=0;int calls=0;bool refused=false;
   try{after=JohnDailyFleetRoutes.PortFleetStep(ds,r,6,masks,delegate(int bound){C(bound==8,"A2CD exact rand8");calls++;return draw;});}catch(NotSupportedException){refused=true;}
   C(refused==(hidden==0)&&calls==hidden,"A2CD future visiblepreflight before RNG");for(int i=0;i<65536;i++){C(ds[i]==before[i],"arrival input immutable");if(!refused)C(after[i]==expected[i],"A340-A2CD-5FEF-5C0D fullDS arrival "+status+"/"+draw+"/"+i);}
  }
  Console.WriteLine("PASS A340-A2CD-5FEF-5C0D 48arrival/sharedrand8/7..14countdown/portteleport/fullDS/visibleatomicpreflight");
  for(int timer=0;timer<256;timer++)for(int status=0;status<3;status++){
   byte[] ds=new byte[65536];ds[0xc2ea]=24;W(ds,0xc2d4,0x2e76);int fleet=0x2e76+133*24;ds[fleet+41]=17;ds[fleet+27]=(byte)status;ds[fleet+39]=(byte)timer;byte[] before=(byte[])ds.Clone(),expected=(byte[])ds.Clone(),after=null;bool refused=false;
   try{after=JohnDailyFleetRoutes.PortFleetStep(ds,r,6,masks);}catch(NotSupportedException){refused=true;}C(refused==(timer<2),"5C0D readycallback cannot be skipped");if(timer>=2){W(expected,0xbd7c,fleet);expected[0xbdb8]=2;expected[fleet+39]--;}
   for(int i=0;i<65536;i++){C(ds[i]==before[i],"5FEF privateDS");if(!refused)C(after[i]==expected[i],"5FEF-source-dispatchglobals-countdown/fullDS "+timer+"/"+status+"/"+i);}
  }
  Console.WriteLine("PASS 5FEF-5C0D all256timers*3statuses/fullDS/globals/source countdown/readycallback atomic refusal");
  for(int index=0;index<70;index++)for(int status=0;status<3;status++)for(int active=0;active<2;active++){
   int fleet=0x2e76+133*index;byte[] ds=new byte[65536];ds[0xc2ea]=(byte)index;W(ds,0xc2d4,0x2e76);W(ds,fleet,100);W(ds,fleet+2,200);W(ds,fleet+4,600);W(ds,fleet+6,200);W(ds,fleet+12,0x4100);ds[fleet+27]=(byte)status;ds[fleet+41]=(byte)active;
   byte[] before=(byte[])ds.Clone(),expected=(byte[])ds.Clone();if(active!=0&&index!=0){expected=JohnDailyFleetRoutes.GateNoncurrent(ds,fleet,r,6,masks);W(expected,fleet,200);}
   byte[] after=JohnDailyFleetRoutes.PortFleetStep(ds,r,6,masks);for(int i=0;i<65536;i++){C(ds[i]==before[i],"AD79 input immutable");C(after[i]==expected[i],"AD79 all70/status0..2/active-current-first "+index+"/"+status+"/"+active+"/"+i);}
  }
  Console.WriteLine("PASS AD79 all70slots*3statuses*2active/current first/fullDS65536 connected4432-A22A-A340");
  for(int start=0;start<5;start++)for(int exact=0;exact<2;exact++){
   byte[] ds=new byte[65536];W(ds,0xc2d4,0x2e76);W(ds,f,100+100*start+exact);W(ds,f+2,200);W(ds,f+4,600);W(ds,f+6,200);W(ds,f+12,0x4100);
   byte[] expected=JohnDailyFleetRoutes.GateNoncurrent(ds,f,r,6,masks),before=(byte[])ds.Clone(),after=null;int next=100+100*(start+(exact==0?1:0));W(expected,f,next);W(expected,f+2,200);bool refused=false;try{after=JohnDailyFleetRoutes.AdvanceOutsideNonarrival(ds,f,r,6,masks);}catch(NotSupportedException){refused=true;}
   C(refused==(next==600),"A340 arrival cannot be discarded");for(int i=0;i<65536;i++){C(ds[i]==before[i],"connected movement privateDS");if(!refused)C(after[i]==expected[i],"4432-A22A-A340 exact outside next node "+start+"/"+exact+"/"+i);}
  }
  Console.WriteLine("PASS connected4432-A22A-A340 ten outside movement/fullDS projections/arrival atomic refusal");
  for(int start=0;start<6;start++)for(int end=0;end<6;end++)for(int exact=0;exact<2;exact++)for(int dir=0;dir<4;dir++){
   byte[] ds=new byte[65536];for(int i=0;i<ds.Length;i++)ds[i]=(byte)(i*73+19);W(ds,0xc2d4,0x2e76);W(ds,f,100+100*start+exact);W(ds,f+2,200);W(ds,f+4,100+100*end);W(ds,f+6,200);W(ds,f+12,0x4100|dir);
   byte[] before=(byte[])ds.Clone(),result=JohnDailyFleetRoutes.PlanNoncurrent(ds,f,r,6,masks),expected=(byte[])ds.Clone();
   if(exact==0&&start==end)expected[f+13]|=40;
   else {int[] path=new int[4];int length=0,node=start;if(exact!=0)path[length++]=node;while(node!=end&&length<4){node+=Math.Sign(end-node);path[length++]=node;}int d=dir;for(int p=0;p<length;p++){W(expected,f+12,W(expected,f+12)|W(masks,2*d));W(expected,f+16+2*d,path[p]);if(path[p]==end){expected[f+13]|=8;break;}d=(d+1)&3;}expected[f+13]&=191;}
   for(int i=0;i<65536;i++){C(ds[i]==before[i],"caller DS mutated");C(result[i]==expected[i],"chain source route publication "+start+"/"+end+"/"+exact+"/"+dir+"/"+i);}
  }
  // Independent3437 full622-node brute-force distance; strict descending tie.
  for(int x=0;x<2160;x+=31)for(int y=0;y<1080;y+=37){uint best=uint.MaxValue;int answer=-1;for(int n=621;n>=0;n--){int dx=unchecked((short)((W(real,16*n)&32767)-x)),dy=unchecked((short)(W(real,16*n+2)-y));if(dx>1080)dx=unchecked((short)(dx-2160));else if(dx< -1080)dx=unchecked((short)(dx+2160));uint d=unchecked((uint)(dx*dx+dy*dy));if(d<best){best=d;answer=n;}}if(best==0)answer|=32768;C(JohnDailyFleetRoutes.Nearest(real,622,x,y)==answer,"nearest descending/wrap");}
  byte[] tie=new byte[32];W(tie,0,10);W(tie,16,30);C(JohnDailyFleetRoutes.Nearest(tie,2,20,0)==1,"higher index tie");
  byte[] fault=new byte[65536];W(fault,0xc2d4,f);byte[] saved=(byte[])fault.Clone();bool rejected=false;try{JohnDailyFleetRoutes.PlanNoncurrent(fault,f,r,6,masks);}catch(NotSupportedException){rejected=true;}C(rejected,"current visibility branch must refuse");for(int i=0;i<65536;i++)C(fault[i]==saved[i],"atomic refusal");
  Console.WriteLine("PASS daily3437/3516 NONCURRENT288 chain routes/"+checks+" assertions/622-node independent nearest-wrap-tie oracle/fullDS65536-clones/atomic-current-refusal; NOT connected daily or natural expiry");
 }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$oracle.Replace('using System;','').Replace('using Sea2.Prototype;','').Replace('JohnDailyFleetRoutes.','Sea2.Prototype.JohnDailyFleetRoutes.'))
[DailyRoutesCheck]::Run([IO.File]::ReadAllBytes('Builds/PortEntryEvidence/SleepRouteTable/routes.bin'),[IO.File]::ReadAllBytes('Builds/PortEntryEvidence/SleepMovementBranches/ae30.bin'))
[DailyRoutesCheck]::Gate([IO.File]::ReadAllBytes('Builds/PortEntryEvidence/SleepMovementBranches/ae30.bin'))
