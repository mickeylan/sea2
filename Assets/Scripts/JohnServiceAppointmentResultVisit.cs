using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // Bounded6F24 seven countries/three detail ranges: active fleets, source byte statuses, goods0..45.
    // Preflight limits are NOT original gates. No date advancement or random calls.
    // Caller owns7EAC and the single final796D; AEEA is text scratch only.
    public sealed class JohnServiceAppointmentResultVisit
    {
        sealed class Page {public int Id,Captain;public byte[] Text;public bool Append;}
        readonly byte[] state,ui;readonly int recipient;readonly JohnServiceRecordScreen screen;readonly JohnDriverIrqClock clock;
        readonly List<Page> pages=new List<Page>();int page;JohnWaitIndicator indicator;
        public bool Finished {get;private set;}
        public int MessageId {get{return pages[page].Id;}}
        public int PageCount {get{return pages.Count;}}
        public int PageIndex {get{return page;}}
        public byte[] State(){return (byte[])state.Clone();}
        static byte[] Join(params byte[][] parts){var b=new List<byte>();foreach(byte[] p in parts)b.AddRange(p);return b.ToArray();}
        static byte[] Name(byte[] ds,int at,int bound){var b=new List<byte>();for(int i=0;i<bound;i++){if(ds[at+i]==0)return b.ToArray();b.Add(ds[at+i]);}throw new NotSupportedException("Result current name terminator");}
        int Word(int at){return state[at]|state[at+1]<<8;}
        void Add(int id,byte[] raw,int captain,bool append=false){pages.Add(new Page{Id=id,Text=raw,Captain=captain,Append=append});}
        public JohnServiceAppointmentResultVisit(byte[] ds,byte[] canvas,byte[] primitives,JohnFacility1Resources text,JohnDrinkResources country,JohnAppointmentResultResources result,JohnServiceRecordScreen panel,JohnDriverIrqClock sharedClock)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||primitives==null||text==null||country==null||result==null||panel==null||!panel.IsOpen||sharedClock==null||sharedClock.Busy)throw new ArgumentException("Result caller ownership");
            state=(byte[])ds.Clone();ui=(byte[])primitives.Clone();recipient=JohnServiceRecipient.Pointer(state);screen=panel;clock=sharedClock;
            int category=state[recipient+16]&15,range=state[recipient+16]>>4;
            if(category>6||range>2||state[recipient+17]!=0)throw new NotSupportedException("Result country0..6/detail0..2 ready presentation");
            Add(0x21a,text.PlainMessage(0x21a),-1);
            byte[] ptr=country.SourceData(0x8de);if(ptr.Length!=14)throw new NotSupportedException("Result country directory");
            byte[] rangeText=result.Format(0x21c,text.MenuRows(category==6?0x2d:0x2c)[range]);
            Add(category==6?0x21c:0x21b,category==6?rangeText:Join(result.Format(0x21b,country.SourceString(ptr[2*category]|ptr[2*category+1]<<8)),rangeText),-1);
            var coordinates=new JohnDrinkCoordinates(country);
            for(int n=result.Start(range);n<result.End(range);n++){
                int f=0x2e76+133*(10*category+n);if((state[f+41]&1)==0){Add(0x22c,result.Format(0x22c,n-result.Start(range)+1),-1,true);continue;}
                int cap=0x12b6+50*state[f+42],target=state[f+28],status=state[f+27];
                byte[] statusText=new byte[0];
                if(status<=3||status==9)statusText=result.Format(status<=2?0x21e:status==3?0x226:0x224,Name(state,0x5f54+22*target+4,18));
                else if(status==4)statusText=result.Format(0x227);
                else if(status<=8)statusText=result.Format(status==8?0x225:0x21f,Name(state,0x12b6+50*target+13,37));
                // Above9 source jumps directly70C5:21D still gets its own ACK.
                Add(0x21d,Join(result.Format(0x21d,Name(state,cap+13,37)),statusText),cap);
                if(state[f+33]!=255)Add(0x220,result.Format(0x220,result.GoodsName(state[f+33])),-1);
                Add(0x229,Join(result.Format(0x229),coordinates.Format((ushort)Word(f),(ushort)Word(f+2)),result.Format(0x22a)),-1);
            }
            byte[][] check=new byte[pages.Count][];bool[] append=new bool[pages.Count];for(int i=0;i<pages.Count;i++){check[i]=pages[i].Text;append[i]=pages[i].Append;}screen.PreflightMessages(canvas,check,append);
            Show(canvas);
        }
        void Show(byte[] c)
        {
            Page p=pages[page];if(p.Append)screen.Append(c,p.Text);else screen.Message(c,p.Text);
            if(p.Captain>=0){state[0xaeea]=(byte)p.Captain;state[0xaeeb]=(byte)(p.Captain>>8);}
            var cursor=screen.Cursor;indicator=new JohnWaitIndicator(ui,c,31,56,cursor.XByte,cursor.Y,clock);
        }
        public bool Key(byte[] c,int key)
        {
            if(Finished||(key!=13&&key!=27&&key!=48))return false;
            indicator.Complete(c);indicator=null;
            if(page+1==pages.Count){state[recipient+16]=state[recipient+17]=255;Finished=true;return true;}
            page++;Show(c);return true;
        }
        public bool Poll(byte[] c,long now){return !Finished&&indicator.Poll(c,now);}
    }
}
