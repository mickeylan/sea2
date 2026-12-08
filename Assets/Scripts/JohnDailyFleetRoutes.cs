using System;
namespace Sea2.Prototype
{
    // 1FD9:3437/3516 NONCURRENT fleet branch for the pending port daily
    // owner. Not yet connected; not a daily simulation or generic shortest path.
    public static class JohnDailyFleetRoutes
    {
        static int W(byte[] b,int p){return b[p]|b[p+1]<<8;}
        static void W(byte[] b,int p,int v){b[p]=(byte)v;b[p+1]=(byte)(v>>8);}
        static short S(int v){return unchecked((short)v);}
        static void Banks(byte[] routes,int count,byte[] masks)
        {
            if(routes==null||count<=0||count>768||routes.Length<16*count||masks==null||masks.Length!=16)throw new ArgumentException("Daily route storage/count/masks");
        }
        // 3437 descends before reading; strict unsigned DWORD improvement
        // retains the higher node index on equal squared distance.
        public static int Nearest(byte[] routes,int count,int x,int y)
        {
            if(routes==null||count<=0||count>768||routes.Length<16*count)throw new ArgumentException("Daily route node bounds");
            uint best=uint.MaxValue;int node=-1;
            for(int i=count-1;i>=0&&best!=0;i--){
                int dx=S((W(routes,16*i)&32767)-x),dy=S(W(routes,16*i+2)-y);
                if(dx>1080)dx=S(dx-2160);else if(dx< -1080)dx=S(dx+2160);
                uint distance=unchecked((uint)(dx*dx+dy*dy));
                if(distance<best){best=distance;node=i;}
            }
            if(node<0)throw new NotSupportedException("Daily nearest node absent");
            return node|(best==0?32768:0);
        }
        // 4432 -> 33EC -> 3516 for outside-viewport noncurrent fleets.
        // Private clone preserves original route-equality writes before the gate.
        public static byte[] GateNoncurrent(byte[] ds,int fleet,byte[] routes,int count,byte[] masks)
        {
            if(ds==null||ds.Length!=65536||fleet<0x2e76||(fleet-0x2e76)%133!=0||(fleet-0x2e76)/133>=70)throw new ArgumentException("Daily gate fleet pointer");
            Banks(routes,count,masks);byte[] state=(byte[])ds.Clone();
            int d=W(state,fleet+12)&7,offset=(W(state,fleet+16+2*d)<<4)&65535;
            if(offset+4>routes.Length)throw new NotSupportedException("Daily gate route index outside retained allocation");
            if((W(routes,offset)&32767)==W(state,fleet)&&W(routes,offset+2)==W(state,fleet+2)){
                int flags=W(state,fleet+12)&~W(masks,2*d);
                flags=(flags&65528)|((d+1)&3)|512;W(state,fleet+12,flags);
                if((flags&240)==0)state[fleet+13]|=64;
            }
            int origin=(720*state[0x6ca]+W(state,0xbda6))&65535;
            int dx=(W(state,fleet)-origin)&65535,dy=(W(state,fleet+2)-W(state,0xbdaa))&65535;
            if(dx<72&&dy<72)throw new NotSupportedException("4432 visible4317 movement owner not yet admitted");
            state[fleet+13]&=127;
            if((state[fleet+13]&64)==0)return state;
            if((state[fleet+13]&8)!=0){state[fleet+13]|=32;return state;}
            return PlanNoncurrent(state,fleet,routes,count,masks);
        }
        // Required immutable B89C nine-WORD projection (not save/live data).
        static readonly int[] CountryDispatch={408,408,664,358,342,342,342,1686,1606};
        static byte[] NextDestination(byte[] ds,int fleet,int nation,int next)
        {
            if(next==3||next==7)return ds;
            if(next==4||next==5||next==6){
                int kind=ds[nation+3];if(next!=4&&kind!=3&&kind!=7)throw new NotSupportedException("5A7B randomized fleet destination not yet admitted");
                int actor=W(ds,0xc2ce);
                return DestinationFleetOutside(ds,fleet,255,ds[(actor+44)&65535]);
            }
            if(next==0||next==1||next==2||next==9)return DestinationOutside(ds,fleet,255,next==1||next==2?ds[nation+4]:ds[fleet+38]);
            throw new NotSupportedException("5A7B next-status destination wrapper not yet admitted");
        }
        static byte[] ReadyStatus0(byte[] ds,int fleet,Func<int,int> random)
        {
            if(random==null)throw new NotSupportedException("5C24 ready requires shared RNG");
            if(ds[fleet+33]!=255&&ds[fleet+28]>=100)throw new NotSupportedException("5C24 goods port detail");
            int index=ds[0xc2ea],nation=0x117a+32*(index/10),next=0;
            if(ds[fleet+28]==ds[nation+10]){
                int kind=ds[nation+3];if(kind>=CountryDispatch.Length)throw new NotSupportedException("5B9D country dispatch type");
                int unit=index%10,shift=unit>=1&&unit<5?8:unit<7?4:0;next=(CountryDispatch[kind]>>shift)&15;
            }
            if(next==8)throw new NotSupportedException("5A7B status8 randomized destination not yet admitted");
            // Preflight5891 before ANY shared draw. 5C24 ship refresh does
            // not alter57BE bit10 inputs or the viewport coordinates.
            if(next!=3&&next!=7){
                byte[] probe=(byte[])ds.Clone();probe[fleet+27]=(byte)next;NextDestination(probe,fleet,nation,next);
                // AD79 resumes4432 when this clears bit10; its full
                // movement-domain preflight is performed by PortFleetStep.
            }
            byte[] state=(byte[])ds.Clone();W(state,0xbd7c,fleet);state[0xbdb8]=(byte)(index/10);state[fleet+39]=0;
            if(state[fleet+33]!=255){
                int category=GoodsCategory(state,state[fleet+33]),detail=0x6a80+37*state[fleet+28];
                for(int j=0;j<10;j++){
                    int draw=random(3);if(draw<0||draw>=3)throw new InvalidOperationException("5C24 goods shared3 outside bound");
                    int p=detail+14+j;state[p]-=(byte)Math.Min(state[p],draw+(j==category?2:0));
                }
            }
            for(int j=0;j<10;j++){int p=fleet+43+9*j;state[p+2]=state[p+3];}
            for(int j=0;j<4;j++){
                int draw=random(2*(j+1));if(draw<0||draw>=2*(j+1))throw new InvalidOperationException("5C24 shared crew draw outside bound");
                if(draw!=0)break;
                if(state[fleet+29+j]==255){int extra=random(20);if(extra<0||extra>=20)throw new InvalidOperationException("5C24 shared crew20 outside bound");state[fleet+29+j]=(byte)(extra+50);}
            }
            int hull=0;for(int j=0;j<10;j++){int p=fleet+43+9*j;if((state[p+8]&48)==16)hull+=state[p+2];}
            state[fleet+40]=(byte)((hull+4)/5);if(hull==0)state[fleet+41]&=254;
            int delay=random(3);if(delay<0||delay>=3)throw new InvalidOperationException("5C24 shared delay3 outside bound");
            W(state,fleet+36,unchecked((short)W(state,nation))/10+delay+1);state[fleet+33]=255;W(state,fleet+34,0);state[fleet+27]=(byte)next;
            state=NextDestination(state,fleet,nation,next);
            return state;
        }
        // 5D2F ready-status1 economic callback. No RNG; source unsigned
        // word products,50000 caps, six-country influence redistribution.
        public static byte[] ReadyInvestment(byte[] ds,int fleet)
        {
            if(ds==null||ds.Length!=65536||fleet<0x2e76||(fleet-0x2e76)%133!=0||(fleet-0x2e76)/133>=70||ds[0xc2ea]>=70)throw new ArgumentException("5D2F DS/fleet");
            int country=ds[0xc2ea]/10;if(country>=6)throw new NotSupportedException("5D2F seventh-group influence domain not yet admitted");
            int port=ds[fleet+28];if(port>=100)throw new NotSupportedException("5D2F port detail");
            int nation=0x117a+32*country,detail=0x6a80+37*port;
            byte[] state=(byte[])ds.Clone();W(state,0xbd7c,fleet);state[0xbdb8]=(byte)country;state[fleet+39]=0;
            int budget=W(state,fleet+36);
            if(budget>=2&&port!=state[nation+10]){
                int half=budget/2,first=W(state,detail)>W(state,detail+4)?6:2;
                // Source chooses+2 when detail+4 > detail0, else+6.
                if(W(state,detail+4)>W(state,detail))first=2;else first=6;
                int second=first==2?6:2;
                if(W(state,detail+first)==50000)first=second;
                if(W(state,detail+first)!=50000)W(state,detail+first,Math.Min(50000,W(state,detail+first)+100*half));
                W(state,fleet+36,budget-half);
                int sum=0;for(int c=0;c<6;c++)if(c!=country)sum+=state[detail+8+c];
                int amount=Math.Min(((6*(budget-half))&65535)/10,(100-state[detail+8+country])&65535);
                state[detail+8+country]=(byte)(state[detail+8+country]+amount);int remaining=Math.Min(amount,sum);
                while(remaining>0)for(int c=0;c<6&&remaining>0;c++)if(c!=country&&state[detail+8+c]!=0){state[detail+8+c]--;remaining--;}
            }
            state[fleet+27]=0;return NextDestination(state,fleet,nation,0);
        }
        static int GoodsCategory(byte[] ds,int goods)
        {
            for(int i=0;i<10;i++)if(ds[0x784+i]>goods)return i;return 0;
        }
        static int DailyGoodsPrice(byte[] ds,int detail,int goods)
        {
            int category=GoodsCategory(ds,goods),p=(0x78f4+128*ds[detail+33]+2*goods)&65535;
            int raw=ds[p]|ds[(p+1)&65535]<<8;
            return unchecked((short)raw)*(ds[detail+14+category]+50)/100;
        }
        // 5EB8 ready-status2 transaction, then source5A7B destination.
        // Positive price domain is checked for every possible rand16 outcome
        // BEFORE drawing; zero/negative native-divide domains are not invented.
        public static byte[] ReadyTrade(byte[] ds,int fleet,Func<int,int> random)
        {
            if(ds==null||ds.Length!=65536||fleet<0x2e76||(fleet-0x2e76)%133!=0||(fleet-0x2e76)/133>=70||ds[0xc2ea]>=70)throw new ArgumentException("5EB8 DS/fleet");
            int country=ds[0xc2ea]/10,port=ds[fleet+28];if(port>=100)throw new NotSupportedException("5EB8 port detail");
            int nation=0x117a+32*country,detail=0x6a80+37*port;
            bool capital=port==ds[nation+10];
            if(!capital){
                if(random==null)throw new NotSupportedException("5EB8 requires shared RNG");
                for(int goods=10;goods<26;goods++)if(DailyGoodsPrice(ds,detail,goods)<=0)throw new NotSupportedException("5EB8 nonpositive price native division domain not yet admitted");
            }
            byte[] state=(byte[])ds.Clone();W(state,0xbd7c,fleet);state[0xbdb8]=(byte)country;state[fleet+39]=0;state[fleet+27]=0;
            // Resolve future destination admission before shared RNG.
            NextDestination(state,fleet,nation,0);
            if(!capital){
                int draw=random(16);if(draw<0||draw>=16)throw new InvalidOperationException("5EB8 shared16 outside bound");
                int goods=draw+10,category=GoodsCategory(state,goods),price=DailyGoodsPrice(state,detail,goods),budget=W(state,fleet+36),available=100*budget;
                if(available>=price){
                    int quantity=Math.Min(1000,(available/price)&65535);
                    int stockDraw=random(3);if(stockDraw<0||stockDraw>=3)throw new InvalidOperationException("5EB8 shared3 outside bound");
                    int p=detail+14+category;state[p]=(byte)(state[p]+Math.Min(stockDraw+3,(100-state[p])&65535));
                    W(state,fleet+36,budget+unchecked(quantity*price)/-100);state[fleet+33]=(byte)goods;W(state,fleet+34,quantity);
                }
            }
            return NextDestination(state,fleet,nation,0);
        }
        static bool Source57BE(byte[] ds,int index)
        {
            int unit=index%10,first=unit>=1&&unit<5?1:unit<7?5:7;
            int end=first==1?5:first==5?7:10,free=0;
            for(int j=first;j<end;j++)if((ds[0x2e76+133*(index/10*10+j)+41]&16)==0)free++;
            return free>=(first==1?2:1);
        }
        // 5891 outside-viewport destination owner. Source57BE may instead
        // keep a waiting fleet in port; this is NOT forced route eligibility.
        public static byte[] DestinationOutside(byte[] ds,int fleet,int mode,int port)
        {
            if(ds==null||ds.Length!=65536||fleet<0x2e76||(fleet-0x2e76)%133!=0||(fleet-0x2e76)/133>=70||port<0||port>=100)throw new ArgumentException("5891 fleet/port");
            int index=ds[0xc2ea];if(index>=70)throw new ArgumentException("5891 C2EA");
            byte[] state=(byte[])ds.Clone();int record=0x5f54+22*port;
            if(mode==0){W(state,fleet+4,W(state,record));W(state,fleet+6,W(state,record+2));}
            if((state[fleet+41]&64)==0&&Source57BE(state,index)&&mode!=0){
                state[fleet+27]=0;state[fleet+28]=state[fleet+38];state[fleet+39]=5;return state;
            }
            int origin=(720*state[0x6ca]+W(state,0xbda6))&65535;
            if((state[fleet+41]&16)!=0&&((W(state,fleet)-origin)&65535)<72&&((W(state,fleet+2)-W(state,0xbdaa))&65535)<72)
                throw new NotSupportedException("5891 visible3FEB search not yet admitted");
            if((mode&255)!=255)state[fleet+27]=(byte)mode;
            state[fleet+28]=(byte)port;W(state,fleet+4,W(state,record));W(state,fleet+6,W(state,record+2));
            W(state,fleet+12,0x4000);state[fleet+41]&=207;return state;
        }
        // 5959: follow another fleet; inactive targets fall back via5891 AX0.
        public static byte[] DestinationFleetOutside(byte[] ds,int fleet,int mode,int target)
        {
            if(ds==null||ds.Length!=65536||fleet<0x2e76||(fleet-0x2e76)%133!=0||(fleet-0x2e76)/133>=70||target<0||target>=70)throw new ArgumentException("5959 fleet/target");
            int index=ds[0xc2ea];if(index>=70)throw new ArgumentException("5959 C2EA");
            byte[] state=(byte[])ds.Clone();
            if((state[fleet+41]&64)==0&&Source57BE(state,index)){
                state[fleet+27]=0;state[fleet+28]=state[fleet+38];state[fleet+39]=5;return state;
            }
            int other=0x2e76+133*target;
            if((state[other+41]&1)==0)return DestinationOutside(state,fleet,0,state[fleet+38]);
            int origin=(720*state[0x6ca]+W(state,0xbda6))&65535;
            if((state[fleet+41]&16)!=0&&((W(state,fleet)-origin)&65535)<72&&((W(state,fleet+2)-W(state,0xbdaa))&65535)<72)
                throw new NotSupportedException("5959 visible3FEB search not yet admitted");
            if((mode&255)!=255)state[fleet+27]=(byte)mode;
            state[fleet+28]=state[other+42];W(state,fleet+4,W(state,other));W(state,fleet+6,W(state,other+2));
            W(state,fleet+12,0x4000);state[fleet+41]&=207;return state;
        }
        // AD79 port branch for the naturally observed status0 domain and
        // source-equivalent statuses1/2. All70 slots admitted, not four UI fleets.
        // Caller B41A publishes C2EA before each call; this does not advance time.
        public static byte[] PortFleetStep(byte[] ds,byte[] routes,int count,byte[] masks,Func<int,int> random=null)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("AD79 DS65536");
            if(ds[0xcae]==255)throw new NotSupportedException("AD79 sea branch not admitted");
            int i=ds[0xc2ea];if(i>=70)throw new ArgumentException("AD79 fleet index");int fleet=0x2e76+133*i;
            if((ds[fleet+41]&1)==0||fleet==W(ds,0xc2d4))return (byte[])ds.Clone();
            if(ds[fleet+27]>2)throw new NotSupportedException("AD79 A838/A605/ABD9 other status owners not yet admitted");
            // A838->A8B7, A605->A662->A699->A832, ABD9->ACE3 FF.
            if((ds[fleet+41]&16)!=0){
                // 5FEF dispatches5C24/5D2F/5EB8, NOT directly5C0D.
                // Each calls5C0D then returns ONLY for a nonzero result
                // (5C30/5D3B/5EC4). Count0/1 reaches economic logic: refuse
                // that unimplemented continuation, not an original timer gate.
                if(ds[fleet+39]<2){
                    // Shared RNG is a dispatcher dependency: a departure can
                    // immediately arrive again in this same AD79 call.
                    if(random==null)throw new NotSupportedException("AD79 ready dispatcher needs shared RNG capability");
                    // Future spatial admission is independent of crew/delay
                    // draw values. Private preflight uses NO shared RNG.
                    byte[] probe=ds[fleet+27]==0?ReadyStatus0(ds,fleet,delegate(int bound){return 0;}):ds[fleet+27]==1?ReadyInvestment(ds,fleet):ReadyTrade(ds,fleet,delegate(int bound){return 0;});
                    if((probe[fleet+41]&16)==0)AdvanceOutsideNonarrival(probe,fleet,routes,count,masks,delegate(int bound){return 0;});
                    byte[] ready=ds[fleet+27]==0?ReadyStatus0(ds,fleet,random):ds[fleet+27]==1?ReadyInvestment(ds,fleet):ReadyTrade(ds,fleet,random);
                    return (ready[fleet+41]&16)!=0?ready:AdvanceOutsideNonarrival(ready,fleet,routes,count,masks,random);
                }
                byte[] waiting=(byte[])ds.Clone();W(waiting,0xbd7c,fleet);waiting[0xbdb8]=(byte)(i/10);waiting[fleet+39]--;return waiting;
            }
            return AdvanceOutsideNonarrival(ds,fleet,routes,count,masks,random);
        }
        // Connected4432 -> A22A -> A340 OUTSIDE branch. Optional shared
        // RNG admits status0..2 A2CD arrivals;5891/visible movement stay limited.
        public static byte[] AdvanceOutsideNonarrival(byte[] ds,int fleet,byte[] routes,int count,byte[] masks,Func<int,int> random=null)
        {
            byte[] state=GateNoncurrent(ds,fleet,routes,count,masks);
            if((state[fleet+13]&64)!=0&&W(state,fleet)==W(state,fleet+4)&&W(state,fleet+2)==W(state,fleet+6))
                state=GateNoncurrent(state,fleet,routes,count,masks);
            int x,y;
            if((state[fleet+13]&128)!=0){x=W(state,fleet+8);y=W(state,fleet+10);}
            else if((state[fleet+13]&32)!=0){x=W(state,fleet+4);y=W(state,fleet+6);}
            else{
                int d=W(state,fleet+12)&7,offset=(W(state,fleet+16+2*d)<<4)&65535;
                if(offset+4>routes.Length)throw new NotSupportedException("A22A route allocation outside retained bank");
                x=W(routes,offset)&32767;y=W(routes,offset+2);
            }
            // A340/A4D1 uses signed16 addition THEN IDIV (C# remainder
            // retains dividend sign); do not normalize via positive modulo.
            x=S(x+2160)%2160;y=S(y+1080)%1080;
            bool arrival=(ushort)x==W(state,fleet+4)&&(ushort)y==W(state,fleet+6);
            if(arrival){
                if(state[fleet+27]>2||random==null)throw new NotSupportedException("A340 arrival needs admitted A2CD status0..2/shared RNG");
                int port=state[fleet+28];if(port>=100)throw new NotSupportedException("A2CD current port outside descriptor bank");
                int record=0x5f54+22*port;x=W(state,record);y=W(state,record+2);
            }
            W(state,fleet,x);W(state,fleet+2,y);
            int origin=(720*state[0x6ca]+W(state,0xbda6))&65535;
            if(((x-origin)&65535)<72&&((y-W(state,0xbdaa))&65535)<72)
                throw new NotSupportedException("A5F7 postmovement visible4317 branch not yet admitted");
            if(arrival){
                // A2CD statuses0..2 -> A2FC port coordinates, then rand8
                // +8; 5FEF publishes globals and5C0D decrements once. Its
                // value stays7..14, so no economic callback occurs here.
                int draw=random(8);if(draw<0||draw>=8)throw new InvalidOperationException("A2CD shared rand8 outside bound");
                state[fleet+41]|=48;state[fleet+39]=(byte)(draw+7);
                W(state,0xbd7c,fleet);state[0xbdb8]=(byte)(state[0xc2ea]/10);
            }
            return state;
        }
        public static byte[] PlanNoncurrent(byte[] ds,int fleet,byte[] routes,int count,byte[] masks)
        {
            if(ds==null||ds.Length!=65536||fleet<0x2e76||(fleet-0x2e76)%133!=0||(fleet-0x2e76)/133>=70)throw new ArgumentException("Daily fleet DS pointer");
            Banks(routes,count,masks);
            if(fleet==W(ds,0xc2d4))throw new NotSupportedException("3516 current fleet visibility branch not admitted");
            int packed=Nearest(routes,count,S(W(ds,fleet)),S(W(ds,fleet+2))),start=packed&32767;
            int destination=Nearest(routes,count,S(W(ds,fleet+4)),S(W(ds,fleet+6)))&32767;
            byte[] state=(byte[])ds.Clone();
            if((packed&32768)!=0&&start==destination){state[fleet+13]|=40;return state;}
            // Original five-byte work records and node->record lookup. FIFO,
            // not Dijkstra: existing records gain edge masks and lower costs
            // but are NOT re-enqueued. All additions retain signed WORD costs.
            int[] index=new int[count],nodes=new int[count],costs=new int[count],visited=new int[count];
            for(int i=0;i<count;i++)index[i]=-1;
            nodes[0]=destination;index[destination]=0;int head=0,tail=1;bool found=false;
            while(!found&&head!=tail&&nodes[head]!=start){
                int current=nodes[head];
                for(int edge=0;edge<4;edge++){
                    int bit=8>>edge;if((visited[head]&bit)!=0)continue;
                    int neighbor=W(routes,16*current+4+2*edge);if(neighbor==65535)continue;
                    if(neighbor>=count)throw new NotSupportedException("Daily route neighbor outside admitted storage");
                    int cost=S(costs[head]+routes[16*current+12+edge]);visited[head]|=bit;
                    // 373E scans reverse links in source order. A missing
                    // reciprocal link would scan beyond four source words;
                    // refuse it atomically rather than invent an edge.
                    int reverse=0;while(reverse<4&&W(routes,16*neighbor+4+2*reverse)!=current)reverse++;
                    if(reverse==4)throw new NotSupportedException("Daily route reciprocal link not admitted");
                    int reverseBit=8>>reverse,record=index[neighbor];
                    if(record<0){
                        if(tail==count)throw new NotSupportedException("Daily route work records exhausted");
                        record=tail++;index[neighbor]=record;nodes[record]=neighbor;visited[record]=reverseBit;costs[record]=cost;
                        // 3798 -> 379E -> 37BB exits THIS edge expansion,
                        // not merely the next FIFO iteration.
                        if(neighbor==start){found=true;break;}
                    }else{visited[record]|=reverseBit;if(costs[record]>cost)costs[record]=cost;}
                }
                head++;
            }
            int[] path=new int[4];int length=0,currentNode=start;
            if((packed&32768)==0)path[length++]=start;
            while(currentNode!=destination&&length<4){
                int record=index[currentNode];if(record<0)throw new NotSupportedException("Daily unreachable route reconstruction");
                int chosen=-1;
                for(int edge=0;edge<4;edge++){
                    if((visited[record]&(8>>edge))==0)continue;
                    int next=W(routes,16*currentNode+4+2*edge);
                    if(next>=count||index[next]<0)throw new NotSupportedException("Daily route predecessor not admitted");
                    if(S(routes[16*currentNode+12+edge]+costs[index[next]])==costs[record]){chosen=next;break;}
                }
                if(chosen<0)throw new NotSupportedException("Daily route reconstruction edge absent");
                currentNode=chosen;path[length++]=chosen;
            }
            int direction=W(state,fleet+12)&7,attempts=0;
            while((W(state,fleet+12)&W(masks,2*direction))!=0){direction=(direction+1)&3;if(++attempts>4)throw new NotSupportedException("Daily route has no free slot");}
            for(int i=0;i<length&&(state[fleet+12]&240)!=240;i++){
                W(state,fleet+12,W(state,fleet+12)|W(masks,2*direction));W(state,fleet+16+2*direction,path[i]);
                if(path[i]==destination){state[fleet+13]|=8;break;}direction=(direction+1)&3;
            }
            state[fleet+13]&=191;return state;
        }
    }
}
