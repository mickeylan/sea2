using System;
namespace Sea2.Prototype
{
    // Direct5597/592A compatibility path; explicit calculator mode projects
    // retained5597 locals and5465 arithmetic. Pointer slider/drag is separate.
    // Source542E does NOT own a generic menu rand100 poll.
    public sealed class JohnQuantityInput
    {
        public int Maximum { get; private set; }
        public int Value { get; private set; }
        public bool Confirmed { get; private set; }
        public int RangeRestarts { get; private set; }
        readonly bool calculator;
        int current,term,total,multiply,add;
        bool replacing;
        public JohnQuantityInput(int maximum):this(maximum,false){}
        public JohnQuantityInput(int maximum,bool calculatorEnabled)
        {if(maximum<0||maximum>99999999)throw new ArgumentOutOfRangeException("maximum");Maximum=maximum;calculator=calculatorEnabled;}
        static int Apply(int left,int right,int op)
        {
            //5465 default returns stack operand; products are LOW32(37BC).
            if(op==42)return unchecked(left*right);
            if(op==43)return unchecked(left+right);
            if(op==45)return unchecked(left-right);
            if(op==47)return right==0?0:unchecked((int)((long)left/right));
            return right;
        }
        void ResetCalculator(){current=term=total=multiply=add=0;replacing=false;Value=0;}
        bool CalculatorKey(int key)
        {
            if(key==46)key=61; //542E keyboard period is '='.
            bool op=key==42||key==47||key==43||key==45;
            //55DD..55ED: only consecutive arithmetic operators retain SI.
            if(!op)replacing=false;
            if(key==62){ResetCalculator();key=48;}
            if(key==63){current=Maximum;Value=current;return true;}
            if(key==44){current=unchecked(-current);Value=current;return true;}
            if(key>=48&&key<=57)
            {
                if(add==61){current=total=0;add=0;}
                int product=unchecked(current*10);
                if(current>=0)current=product>=99999990||product<current?99999999:unchecked(product+key-48);
                else current=product<=-99999990||product>current?-99999999:unchecked(product-(key-48));
                Value=current;return true;
            }
            if(key==43||key==45||key==61)
            {
                if(!replacing)
                {
                    total=Apply(total,Apply(term,current,multiply),add);
                    current=term=0;add=key;multiply=0;
                    if(total>99999999)total=99999999;if(total< -99999999)total=-99999999;
                    Value=total;
                    if(key==61){current=total;return true;}
                    replacing=true;
                }
                else {add=key;if(multiply!=0){total=term;multiply=0;}}
                return true;
            }
            if(key==42||key==47)
            {
                if(!replacing){term=Apply(term,current,multiply);Value=term;current=0;multiply=key;replacing=true;}
                else {if(add!=0){term=total;add=0;}multiply=key;}
                return true;
            }
            if(key==13)
            {
                //590E does not implicitly execute '=' or a pending operation.
                int result=total!=0?total:current;
                if(result<0||result>Maximum){RangeRestarts++;ResetCalculator();}
                else {Value=result;Confirmed=true;}
                return true;
            }
            return false;
        }
        //5597 'B': clear consecutive-operator flag, replace entry only;
        // both accumulators/operators survive.37BC truncates BEFORE3722 /100.
        public bool SliderOffset(int offset)
        {
            if(!calculator||Confirmed||offset<0||offset>100)return false;
            replacing=false;current=unchecked(Maximum*offset)/100;Value=current;return true;
        }
        public bool Key(int ascii)
        {
            if(Confirmed)return false;
            if(calculator)return CalculatorKey(ascii);
            if(ascii==13)
            {
                //592A rejects out-of-range then re-enters5597 with fresh value0.
                if(Value<0||Value>Maximum){Value=0;RangeRestarts++;return true;}
                Confirmed=true;return true;
            }
            if(ascii>=48&&ascii<=57)
            {
                long magnitude=Math.Abs((long)Value)*10;
                //56FD..5708/5764..576F compare BEFORE appending the digit.
                if(magnitude>=99999990)magnitude=99999999;
                else magnitude+=ascii-48;
                Value=(int)(Value<0?-magnitude:magnitude);return true;
            }
            if(ascii==62){Value=0;return true;} //source '>' clear all
            if(ascii==63){Value=Maximum;return true;}
            if(ascii==44){Value=-Value;return true;}
            if(ascii==42||ascii==47||ascii==43||ascii==45||ascii==61)
                throw new NotSupportedException("Original calculator operator path not covered by direct quantity entry.");
            // Esc/0 ambiguity is deliberate: source char'0' is a digit here, not cancel.
            return false;
        }
    }
}
