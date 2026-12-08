using System;
namespace Sea2.Prototype
{
    // 191E8/192A1 one sequential10slot pass. Arrays refer to fixed source slots,
    // not DS offsets. This is NOT the full195B6 (events/qualification remain).
    public sealed class OriginalSupplyPass
    {
        readonly ushort[] resource,crew;
        readonly byte[] state;
        readonly int[] sources;
        public ushort[] Resources { get { return (ushort[])resource.Clone(); } }
        public ushort[] Crew { get { return (ushort[])crew.Clone(); } }
        public byte[] States { get { return (byte[])state.Clone(); } }
        public int[] Sources { get { return (int[])sources.Clone(); } }
        OriginalSupplyPass(ushort[] r,ushort[] c,byte[] s)
        {resource=(ushort[])r.Clone();crew=(ushort[])c.Clone();state=(byte[])s.Clone();sources=new int[10];for(int i=0;i<10;i++)sources[i]=-2;}
        public static OriginalSupplyPass Run(ushort[] resources,ushort[] crews,byte[] states,byte[] slotFlags,byte[] captain1c,byte ration,byte mode1005)
        {
            Check(resources,"resources");Check(crews,"crews");Check(states,"states");Check(slotFlags,"slotFlags");Check(captain1c,"captain1c");
            var r=new OriginalSupplyPass(resources,crews,states);
            for(int destination=0;destination<10;destination++)
            {
                if((slotFlags[destination]&48)!=16)continue;
                int source=destination;
                if(r.resource[source]==0)
                {
                    source=-1;
                    for(int i=0;i<10;i++)if((slotFlags[i]&48)==16&&r.resource[i]!=0){source=i;break;}
                }
                r.sources[destination]=source;
                if(source<0)
                {
                    r.state[destination]=OriginalSupplyArithmetic.NoSourceState(r.state[destination]);
                    r.crew[destination]=OriginalSupplyArithmetic.CrewAfterLowState(r.crew[destination],r.state[destination]);
                }
                else
                {
                    // Destination demand, SOURCE stock/captain/state/crew loss.
                    // Only one source, even if it cannot meet the full demand.
                    r.resource[source]=OriginalSupplyArithmetic.RemainingResource(r.resource[source],ration,r.crew[destination],mode1005);
                    r.state[source]=OriginalSupplyArithmetic.SourceState(r.state[source],captain1c[source],ration);
                    r.crew[source]=OriginalSupplyArithmetic.CrewAfterLowState(r.crew[source],r.state[source]);
                }
            }
            return r;
        }
        static void Check(Array a,string name)
        {if(a==null||a.Length!=10)throw new ArgumentException("Ten fixed ship slots required",name);}
    }
}
