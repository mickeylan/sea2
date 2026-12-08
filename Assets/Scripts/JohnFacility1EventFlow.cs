using System;
namespace Sea2.Prototype
{
    public enum JohnFacility1EventStage
    {
        Intro, Special25C01, Special25D56, Hint25And28,
        Nearby25A99, Fallback25BA4, Finished, Routing
    }
    // Returned 25D99/25EE8 control flow ONLY. No guessing 37EE/input bounds,
    // downstream event writes, UI waits, or a permanent char22 improvement.
    // Each stage exposes a required original owner; caller must complete it.
    public sealed class JohnFacility1EventFlow
    {
        readonly ushort scale, portScale;
        readonly byte d5e, entryD62, character23;
        public JohnFacility1EventStage Stage { get; private set; }
        public int IntroMessage { get; private set; }
        public int LeadingCategory { get; private set; }
        public int HintIndex { get; private set; }
        public int FallbackBound { get; private set; }
        public byte D62 { get; private set; }
        public JohnFacility1EventFlow(ushort scale,ushort portScale,byte d5e,byte d62,byte character23,ushort[] firstThreeWords)
        {
            if(firstThreeWords==null||firstThreeWords.Length!=3)throw new ArgumentException("Three protagonist words required");
            this.scale=scale;this.portScale=portScale;this.d5e=d5e;entryD62=d62;D62=d62;this.character23=character23;
            int largest=firstThreeWords[0];LeadingCategory=0;
            for(int i=1;i<3;i++)if(firstThreeWords[i]>largest){largest=firstThreeWords[i];LeadingCategory=i;}
            IntroMessage=largest<1000?0x24:largest<5000?0x84:0x85;
            HintIndex=-1;FallbackBound=-1;Stage=JohnFacility1EventStage.Intro;
        }
        void Require(JohnFacility1EventStage stage)
        {if(Stage!=stage)throw new InvalidOperationException("Unexpected facility1 event phase: "+Stage);}
        public void CompleteIntro(Func<int,int> random,Func<int,byte> recordType)
        {
            Require(JohnFacility1EventStage.Intro);
            if(d5e!=0){Stage=JohnFacility1EventStage.Special25C01;return;}
            if((entryD62&3)!=0&&(entryD62&4)==0){Stage=JohnFacility1EventStage.Special25D56;return;}
            RouteOrdinary(random,recordType);
        }
        public void Complete25C01(int sourceReturn,Func<int,int> random,Func<int,byte> recordType)
        {
            Require(JohnFacility1EventStage.Special25C01);
            if(sourceReturn!=0){Stage=JohnFacility1EventStage.Finished;return;}
            RouteOrdinary(random,recordType);
        }
        // Callback supplies the D62 AFTER 25D56: preserve any bits that owner wrote.
        public void Complete25D56(byte returnedD62)
        {Require(JohnFacility1EventStage.Special25D56);D62=(byte)(returnedD62|2);Stage=JohnFacility1EventStage.Finished;}
        static int Draw(Func<int,int> random,int bound)
        {
            if(random==null)throw new ArgumentNullException("random");
            int value=random(bound);
            if(value<0||(bound==0?value!=0:value>=bound))throw new InvalidOperationException("Invalid source bounded random result");
            return value;
        }
        void RouteOrdinary(Func<int,int> random,Func<int,byte> recordType)
        {
            if(recordType==null)throw new ArgumentNullException("recordType");
            if(random==null)throw new ArgumentNullException("random");
            // A provider fault after drawing must not allow replay of the same
            // entry key and draw a second timeline. Routing is deliberately not resumable.
            Stage=JohnFacility1EventStage.Routing;
            // Seven attempts, not one draw, and NO prefilter of types3/7.
            if(Draw(random,200)<character23)
                for(int i=0;i<7;i++)
                {
                    int draw=Draw(random,3);
                    // Source6114 JE6124 advances on zero; only nonzero examines type.
                    if(draw==0)continue;
                    byte type=recordType(i);
                    if(type==3||type==7){HintIndex=i;Stage=JohnFacility1EventStage.Hint25And28;return;}
                }
            int bound=unchecked((ushort)(1300-12*scale));
            int result=Draw(random,bound); // bound0 invokes source wrapper; it must not advance LCG.
            FallbackBound=bound;
            Stage=result>portScale?JohnFacility1EventStage.Nearby25A99:JohnFacility1EventStage.Fallback25BA4;
        }
        public void CompleteDownstream()
        {
            if(Stage!=JohnFacility1EventStage.Hint25And28&&Stage!=JohnFacility1EventStage.Nearby25A99&&Stage!=JohnFacility1EventStage.Fallback25BA4)
                throw new InvalidOperationException("No ordinary downstream owner pending");
            Stage=JohnFacility1EventStage.Finished;
        }
    }
}
