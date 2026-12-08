using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Conditional no-input/zero-CPU-cost control trace, NOT live input or audio.
    // tools/Export-OpeningPollSlice.py --through 11 authenticates the source and
    // exports every ordered record, including opaque calls and non-input waits.
    public sealed class OpeningPollSidecar
    {
        public const string AssetSha256 = "5a120a6c705ba51c0cb47947787038c5d60e5fda3550d278a4f06376e96aa708";
        public const string SourceSha256 = "13eed0d7e529181b64f848c0ff8cfe9f50d4808afae1c062980dd60aee2cd747";
        private static readonly string[] Kinds = {
            "slice-entry","palette-step","request","non-input-wait-begin","non-input-wait-end",
            "helper-entry","opaque-dos-disk-reset-call","opaque-keyboard-drain-call",
            "opaque-input-release-call","poll-interval-begin","poll-interval-end","slice-return",
            "callback-return","timer-reset","palette-366-step","transition-entry",
            "transition-return","opaque-display-clear-call","music-repeat-disable",
            "music-fade-request","conditional-foreground-end"
        };
        public sealed class Record
        {
            public readonly int Order, Irq, Site, RootCallSite, F1, Phase;
            // -1 is absent, not zero/false. AL masks: Enter=1, Space=2, Escape=4.
            public readonly int Helper, Invocation, Target, Changed, Amount, Callee;
            public readonly int Frame, Cycle, Duration, AcceptedAlMask, RejectedSkipAlMask;
            public readonly string Kind;
            private readonly byte[] palette;
            internal Record(BinaryReader reader)
            {
                Order=reader.ReadInt32(); Irq=reader.ReadInt32(); int kind=reader.ReadInt32();
                if(kind<0 || kind>=Kinds.Length) throw new ArgumentException("Poll record kind.");
                Kind=Kinds[kind]; Site=reader.ReadInt32(); RootCallSite=reader.ReadInt32();
                F1=reader.ReadInt32(); Phase=reader.ReadInt32(); Helper=reader.ReadInt32();
                Invocation=reader.ReadInt32(); Target=reader.ReadInt32(); Changed=reader.ReadInt32();
                Amount=reader.ReadInt32(); Callee=reader.ReadInt32(); Frame=reader.ReadInt32();
                Cycle=reader.ReadInt32(); Duration=reader.ReadInt32();
                AcceptedAlMask=reader.ReadInt32(); RejectedSkipAlMask=reader.ReadInt32();
                palette=reader.ReadBytes(48);
                if(F1<0 || F1>65535 || Phase<0 || Phase>255 || palette.Length!=48)
                    throw new ArgumentException("Poll state bounds.");
                foreach(byte value in palette) if(value>15) throw new ArgumentException("Poll palette nibble.");
            }
            public byte[] CopyPalette() { return (byte[])palette.Clone(); }
            // Eligibility in the conditional trace, NOT a request to skip.
            public bool AcceptsNormalizedAl(int al)
            {
                if(al<0 || al>255) throw new ArgumentOutOfRangeException("al");
                int bit=al==13?1:al==32?2:al==27?4:0;
                return AcceptedAlMask>=0 && (AcceptedAlMask&bit)!=0;
            }
        }
        public sealed class PollInterval
        {
            public readonly Record Begin, End;
            public readonly int Invocation;
            internal PollInterval(Record begin, Record end, int invocation)
            { Begin=begin; End=end; Invocation=invocation; }
        }
        public sealed class PollSnapshot
        {
            public readonly PollInterval Interval;
            public readonly int Irq, F1, Phase;
            public int Helper { get { return Interval.Begin.Helper; } }
            public int BeginOrder { get { return Interval.Begin.Order; } }
            public int EndOrder { get { return Interval.End.Order; } }
            internal PollSnapshot(PollInterval interval, int irq)
            {
                Interval=interval; Irq=irq;
                long sum=interval.Begin.Phase+53L*(irq-interval.Begin.Irq);
                F1=(int)Math.Max(0L,interval.Begin.F1-sum/256);
                Phase=(int)(sum%256);
            }
            public byte[] CopyPalette() { return Interval.Begin.CopyPalette(); }
        }
        private readonly Record[] records;
        private readonly PollInterval[] polls;
        private readonly int[] pollByBeginOrder;
        public int RecordCount { get { return records.Length; } }
        public int PollCount { get { return polls.Length; } }
        public int ForegroundEndIrq { get { return records[records.Length-1].Irq; } }
        private static string Hash(byte[] bytes)
        {
            using(SHA256 hash=SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        public OpeningPollSidecar(byte[] bytes)
        {
            if(bytes==null || bytes.Length!=1328324) throw new ArgumentException("Poll asset length.");
            // Own the bytes before checking and parsing; callers cannot mutate loaded state.
            bytes=(byte[])bytes.Clone();
            if(Hash(bytes)!=AssetSha256) throw new ArgumentException("Poll asset identity.");
            using(BinaryReader reader=new BinaryReader(new MemoryStream(bytes)))
            {
                if(System.Text.Encoding.ASCII.GetString(reader.ReadBytes(8))!="S2OPPOL1" ||
                    BitConverter.ToString(reader.ReadBytes(32)).Replace("-", "").ToLowerInvariant()!=SourceSha256 ||
                    reader.ReadInt32()!=11069) throw new ArgumentException("Poll asset header.");
                records=new Record[11069]; pollByBeginOrder=new int[records.Length];
                var intervals=new List<PollInterval>(); Record open=null;
                int helper=-1, invocation=-1;
                for(int i=0;i<records.Length;i++)
                {
                    Record r=new Record(reader); records[i]=r; pollByBeginOrder[i]=-1;
                    if(r.Order!=i || r.Irq<0 || (i>0 && r.Irq<records[i-1].Irq))
                        throw new ArgumentException("Poll ordered position.");
                    if(r.Kind=="helper-entry") { helper=r.Helper; invocation=r.Invocation; }
                    if(r.Kind=="poll-interval-begin")
                    {
                        if(open!=null || r.Helper!=helper || invocation<1)
                            throw new ArgumentException("Poll helper invocation.");
                        int site=r.Helper==0x510d?0x5115:r.Helper==0x5131?0x5151:
                            r.Helper==0x516d?0x5190:r.Helper==0x51d5?0x51f2:-1;
                        if(r.Site!=site || site<0 || r.AcceptedAlMask!=(r.Helper==0x51d5?4:3))
                            throw new ArgumentException("Poll helper acceptance.");
                        open=r;
                    }
                    else if(r.Kind=="poll-interval-end")
                    {
                        if(open==null || r.Helper!=open.Helper || r.Site!=open.Site ||
                            r.RootCallSite!=open.RootCallSite || r.AcceptedAlMask!=open.AcceptedAlMask)
                            throw new ArgumentException("Poll pair identity.");
                        int wait=open.F1==0?0:(256*open.F1-open.Phase+52)/53;
                        var interval=new PollInterval(open,r,invocation);
                        var end=new PollSnapshot(interval,r.Irq);
                        if(r.Irq-open.Irq!=wait || r.F1!=0 || end.F1!=r.F1 || end.Phase!=r.Phase ||
                            !EqualPalette(open,r)) throw new ArgumentException("Poll pair state.");
                        pollByBeginOrder[open.Order]=intervals.Count;
                        intervals.Add(interval); open=null;
                    }
                }
                if(open!=null || intervals.Count!=1768 || reader.BaseStream.Position!=bytes.Length ||
                    records[records.Length-1].Kind!="conditional-foreground-end" || ForegroundEndIrq!=48921)
                    throw new ArgumentException("All12 poll scope.");
                polls=intervals.ToArray();
            }
        }
        private static bool EqualPalette(Record a, Record b)
        {
            byte[] x=a.CopyPalette(), y=b.CopyPalette();
            for(int i=0;i<48;i++) if(x[i]!=y[i]) return false;
            return true;
        }
        public Record GetRecord(int order)
        {
            if(order<0 || order>=records.Length) throw new ArgumentOutOfRangeException("order");
            return records[order];
        }
        public PollInterval GetPoll(int index)
        {
            if(index<0 || index>=polls.Length) throw new ArgumentOutOfRangeException("index");
            return polls[index];
        }
        // Caller must supply the ordered interval identity, never IRQ alone.
        // Both ends are eligible: polling occurs BEFORE the F1-zero test.
        public PollSnapshot LocatePoll(int beginOrder, int irq)
        {
            if(beginOrder<0 || beginOrder>=records.Length || pollByBeginOrder[beginOrder]<0)
                throw new ArgumentOutOfRangeException("beginOrder");
            PollInterval p=polls[pollByBeginOrder[beginOrder]];
            if(irq<p.Begin.Irq || irq>p.End.Irq) throw new ArgumentOutOfRangeException("irq");
            return new PollSnapshot(p,irq);
        }
        // Return ALL candidates in source order, including zero-length intervals.
        // Empty means a non-input wait/gap/outside scope; never choose a neighbour.
        public PollSnapshot[] FindPollsAtIrq(int irq)
        {
            if(irq<0) throw new ArgumentOutOfRangeException("irq");
            int lo=0,hi=polls.Length;
            while(lo<hi) { int mid=lo+(hi-lo)/2; if(polls[mid].End.Irq<irq) lo=mid+1; else hi=mid; }
            var found=new List<PollSnapshot>();
            for(int i=lo;i<polls.Length && polls[i].Begin.Irq<=irq;i++)
                found.Add(new PollSnapshot(polls[i],irq));
            return found.ToArray();
        }
        public Record[] FindRecordsAtIrq(int irq)
        {
            if(irq<0) throw new ArgumentOutOfRangeException("irq");
            int lo=0,hi=records.Length;
            while(lo<hi) { int mid=lo+(hi-lo)/2; if(records[mid].Irq<irq) lo=mid+1; else hi=mid; }
            int end=lo; while(end<records.Length && records[end].Irq==irq) end++;
            Record[] found=new Record[end-lo]; Array.Copy(records,lo,found,0,found.Length); return found;
        }
    }
}
