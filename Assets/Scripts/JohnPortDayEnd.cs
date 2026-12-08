using System;
namespace Sea2.Prototype
{
    // FEA:9877 port branch only, in original call order. B41A must complete
    // its fleet/city lifecycle before this call; this is NOT date advancement.
    public static class JohnPortDayEnd
    {
        static int W(byte[] b,int p){return b[p]|b[p+1]<<8;}
        public static byte[] Apply(byte[] ds,Func<int,int> random)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("9877 DS65536");
            if(ds[0xcae]==255)throw new NotSupportedException("9877 sea9716 and8067 owners not admitted");
            if(random==null)throw new ArgumentNullException("random");
            byte[] state=(byte[])ds.Clone();
            state[0xcad]=(byte)((state[0xcb0]&128)!=0?24:0);
            state[0xcb3]&=127;state[0xcb0]=0;state[0x2e18]++;
            // 9732->9716 immediately returns in port.
            for(int port=0;port<100;port++){
                int record=0x5f54+22*port,detail=0x6a80+37*port;
                for(int country=0;country<6;country++){
                    int owner=state[record+21]&7;
                    if(state[detail+8+country]>=75){
                        if(owner!=country){
                            state[record+21]=(byte)((state[record+21]&248)|country);
                            if(W(state,detail)<150&&port>41)state[record+21]|=8;
                        }
                    }else if(owner==country)state[record+21]=(byte)((state[record+21]&246)|6);
                }
                if((state[record+21]&8)!=0&&W(state,detail)>=150){
                    state[record+21]&=247;
                    for(int good=0;good<10;good++){
                        int draw=random(5);if(draw<0||draw>=5)throw new InvalidOperationException("976D shared rand5 outside bound");
                        int room=(100-state[detail+14+good])&65535;
                        state[detail+14+good]+=(byte)Math.Min(room,draw+10);
                    }
                }
                if(state[detail+35]!=255&&state[detail+35]!=0)state[detail+35]--;
            }
            // 984F: source count30, stride19; 0/FF stay untouched.
            for(int i=0;i<30;i++){int p=0x2bde+19*i+17;if(state[p]!=0&&state[p]!=255)state[p]--;}
            if(state[0x10a6]!=0)state[0x10a6]--;
            // 8067 port jump8494 is the six-byte epilogue, no ship writes.
            return state;
        }
    }
}
