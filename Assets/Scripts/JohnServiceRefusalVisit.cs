using System;
namespace Sea2.Prototype
{
    // 75A7 poor branch:92/490B ->9076/7F06 ->93/490B ->796D.
    // Owns no money or eligibility writes; portrait limits are presentation limits.
    public sealed class JohnServiceRefusalVisit
    {
        readonly byte[] state,ui,message;readonly int speaker;readonly byte[] fixedFace;
        readonly JohnCrewHireDialogue lower;readonly JohnGeneratedPortraits generated;
        readonly JohnDriverIrqClock clock;readonly Func<int,int> random;
        JohnWaitIndicator indicator;JohnWindowRestore restore;
        public bool Busy {get{return restore!=null&&!restore.Finished;}}
        public bool Finished {get;private set;}
        public int MessageId {get;private set;}
        public int Speaker {get{return speaker;}}
        public int RestoreWaits {get{return restore==null?0:restore.Waits;}}
        public static bool Insufficient(byte[] ds)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            int high=unchecked((short)(ds[0x12b0]|ds[0x12b1]<<8));return high<0||(high==0&&(ds[0x12ae]|ds[0x12af]<<8)<10);
        }
        public JohnServiceRefusalVisit(byte[] ds,Func<string,byte[]> load,Func<byte,byte[]> ascii,JohnFacility1Resources text,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom)
        {
            if(!Insufficient(ds)||load==null||ascii==null||text==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Service refusal owners");
            state=(byte[])ds.Clone();clock=sharedClock;random=sharedRandom;speaker=JohnTradeSpeaker.Select(state);ui=load("john-dialogue-ui.bytes");message=text.Message(0x93);
            lower=new JohnCrewHireDialogue(load,ascii,text.Glyph);
            if(speaker>=120)generated=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));
            else
            {
                int p=0x12b6+50*speaker,face=state[p+26]|state[p+27]<<8;
                if((face&0xc000)!=0){generated=new JohnGeneratedPortraits(load("john-generated-portraits.bytes"));fixedFace=generated.Portrait((ushort)face,state[p+49]&15);}
                else if(face==31){byte[] bank=load("john-slot7-ui.bytes");fixedFace=new byte[5120];Array.Copy(bank,56+136*112+2*5120,fixedFace,0,5120);}
                else throw new NotSupportedException("Service refusal fixed portrait outside retained31; not eligibility");
            }
            // Validate future lower renderer without shared RNG/publication.
            var probe=new JohnCrewHireDialogue(load,ascii,text.Glyph);probe.Open(new byte[307200],state,false,message,speaker,fixedFace??generated.Portrait(0xc000,0));
        }
        int Draw(int bound){int n=random(bound);if(n<0||n>=bound)throw new InvalidOperationException("Refusal RNG range");return n;}
        public void Begin(byte[] c)
        {
            if(MessageId!=0)throw new InvalidOperationException("Refusal begins once");
            byte[] face=fixedFace;if(speaker>=120)face=generated.Portrait((ushort)(Draw(0x3fff)|0xc000),Draw(7));
            lower.Open(c,state,false,message,speaker,face);MessageId=0x93;
            indicator=new JohnWaitIndicator(ui,c,31,56,lower.Cursor.XByte,lower.Cursor.Y,clock);
        }
        public bool Key(byte[] c,int key)
        {
            if(indicator==null||(key!=13&&key!=27&&key!=48))return false;
            indicator.Complete(c);indicator=null;restore=new JohnWindowRestore(lower.RestoredTarget(c),160,232,312,144,(state[0xca4]&1)!=0,clock);return true;
        }
        public bool Poll(byte[] c,long now)
        {
            if(indicator!=null)return indicator.Poll(c,now);
            if(restore==null||Finished)return false;
            bool changed=restore.Poll(c,now);if(restore.Finished){lower.CompleteRestore();Finished=true;}return changed;
        }
    }
}
