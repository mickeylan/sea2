using System;
namespace Sea2.Prototype
{
    public enum JohnHagglingOutcome { ReturnToGoods, Requote, AcceptOffer, AcceptFloor }
    // 246C2 contract only. Caller must render and wait for the response sequence
    // before using AgreedPrice in244FD. This object NEVER buys or draws by itself.
    public sealed class JohnHagglingDecision
    {
        public int Actor { get; private set; }
        public int InterventionFlag { get; private set; }
        public int Floor { get; private set; }
        public int Threshold { get; private set; }
        public int CounterPrice { get; private set; }
        public int AgreedPrice { get; private set; }
        public int ResponseMessage { get; private set; }
        public bool ShowIntervention353 { get; private set; }
        public JohnHagglingOutcome Outcome { get; private set; }
        public bool Finished { get; private set; }
        public JohnHagglingDecision(byte protagonist){Actor=protagonist;}
        public static int SourceFloor(int price,byte rank)
        {
            if(price<0||price>65535)throw new ArgumentOutOfRangeException("price");
            return unchecked((ushort)(price*unchecked((ushort)(19-rank))))/20;
        }
        public static int SourceThreshold(int price,int floor)
        {return unchecked((ushort)(price-(unchecked((ushort)(price-floor))>>1)));}
        public JohnHagglingOutcome Submit(byte[] state,int price,byte rank,int offer)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("Career DS64K");
            if(Finished)throw new InvalidOperationException("Haggling already returned");
            if(price<0||price>65535||offer<0||offer>price)throw new ArgumentOutOfRangeException("offer");
            ShowIntervention353=false;ResponseMessage=0;AgreedPrice=0;CounterPrice=0;
            Floor=SourceFloor(price,rank);Threshold=SourceThreshold(price,Floor);
            if(offer==0){Finished=true;return Outcome=JohnHagglingOutcome.ReturnToGoods;}
            if(offer>=Threshold)
            {
                ResponseMessage=10;AgreedPrice=offer;Finished=true;
                return Outcome=JohnHagglingOutcome.AcceptOffer;
            }
            int gap=unchecked((ushort)(Threshold-Floor));
            if((gap&0xfffe)==0){ResponseMessage=11;return Outcome=JohnHagglingOutcome.Requote;}
            int half=gap>>1;
            CounterPrice=Math.Max(Floor,(int)unchecked((ushort)(price-half)));
            ResponseMessage=12;
            if((state[0x12b6+50*Actor+0x30]&1)!=0)
            {
                // SI still halfGap on this shortcut. 353 is shown here too.
                ShowIntervention353=true;InterventionFlag=1;
            }
            else
            {
                // 5CEE selects the FIRST duty4, not9076's priority/fallback scan.
                for(int i=0;i<30;i++)
                {
                    int id=state[0x2e1b+i];if(id==255)continue;
                    if(state[0x12b6+50*id+0x2e]!=4)continue;
                    Actor=id;
                    if((state[0x12b6+50*Actor+0x30]&2)!=0)
                    {ShowIntervention353=true;InterventionFlag=1;}
                    break; // Even an unskilled first duty4 masks later candidates.
                }
            }
            if(InterventionFlag==0)return Outcome=JohnHagglingOutcome.Requote;
            AgreedPrice=Floor;Finished=true;return Outcome=JohnHagglingOutcome.AcceptFloor;
            // AcceptFloor response order: 0C(counter), optional353(L),354(L),96.
            // AcceptOffer response order: 0A,96. Views own waits and then TABLE.
        }
    }
}
