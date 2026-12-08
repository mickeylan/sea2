using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Bounded John new-game facility entrances (slots 1,2,3,5,9,10), not a general SNR VM.
    public sealed class JohnInitialFacilityVisit
    {
        readonly byte[] state;
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>();
        readonly int[] pages;
        readonly int[] portraits;
        int page;
        bool closedPulse;

        public int Facility { get; private set; }
        public int Slot { get; private set; }
        public int Portrait { get; private set; }
        public int Message { get; private set; }
        public bool Finished { get; private set; }
        public int ScriptReturn { get; private set; }
        public int MusicLogical { get; private set; }
        public bool WindowsClosedPulse { get { return closedPulse; } }
        public byte[] State(){return (byte[])state.Clone();}
        public byte[] RawMessage(int id){byte[] b;if(!messages.TryGetValue(id,out b))throw new ArgumentOutOfRangeException("id");return (byte[])b.Clone();}
        static int W(byte[] s,int p){return s[p]|s[p+1]<<8;}
        static void P(byte[] s,int p,int v){s[p]=(byte)v;s[p+1]=(byte)(v>>8);}

        public JohnInitialFacilityVisit(byte[] firstTradeBank,byte[] retained,byte time,int facility,byte[] facilityBank,byte[] facility9Bank=null,byte[] facility10Bank=null)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(facilityBank==null)throw new ArgumentNullException("facilityBank");
            Facility=facility;
            if(Facility!=1&&Facility!=2&&Facility!=3&&Facility!=5&&Facility!=9&&Facility!=10)throw new NotSupportedException("Unrecovered initial John facility");
            Slot=0;
            if(retained[0x12b5]!=0||retained[0xcae]!=0||(retained[0xcd6]&~0x90)!=0)
                throw new NotSupportedException("Noninitial John/story state");
            ReadFacility(facilityBank);
            if(Facility==9){if(facility9Bank==null)throw new InvalidDataException("Facility9 bounded MSGAD bank required");messages[0xad]=ReadFacility9Message(facility9Bank);}
            if(Facility==10)ReadFacility10Messages(facility10Bank);

            if(Facility==5&&(retained[0xd62]&1)!=0)throw new NotSupportedException("Public AD10 alternate path");
            if(Facility==5){state=(byte[])retained.Clone();P(state,0xd7a,0x12b5);P(state,0xd7c,0);P(state,0xd7e,0x1267);P(state,0xda2,state[0x1267]);}
            else {var e=new JohnFirstTradeEvent(firstTradeBank,retained);e.ExecutePublic();state=e.State();}
            P(state,0xcba,W(state,0xcba)+1);state[0x535]=time;P(state,0xde6,0);
            if(Facility==1)
            {
                if((state[0xcd6]&0x10)!=0){pages=new[]{0x37};portraits=new[]{97};}
                else {pages=new[]{0x38,0x39,0x3a,0x3b,0x3c,0x3d,0x3e};portraits=new[]{97,98,97,0,97,0,98};}
            }
            else if(Facility==2){pages=new[]{0x7d,0x7e,0x7f};portraits=new[]{0,0,0};}
            else if(Facility==3){P(state,0xd68+2*63,1);pages=new[]{0x85,0x86};portraits=new[]{0,0};}
            else if(Facility==9){P(state,0xde6,1);pages=new[]{0xad};portraits=new[]{0};}
            else if(Facility==10){P(state,0xde6,1);pages=(state[0xcd6]&0x80)==0?new[]{0x5a,0x5b,0x5c,0x5d,0x5e}:new[]{0x59};portraits=new int[pages.Length];}
            else {pages=new[]{0x57};portraits=new[]{0};}
            // EB seed used by these initial entries; no career RNG draw occurs here.
            long factor=(short)W(state,0x12dc)+(long)state[0x12da];
            uint seed=unchecked((uint)((state[0x532]*(long)state[0x533]*factor+state[0x534]+time)*256L));
            for(int i=0;i<4;i++)state[0xb890+i]=(byte)(seed>>(8*i));
            P(state,0xd5c,1);state[0xb876]=(byte)Facility;state[0xb87a]=0xc7;
            MusicLogical=-1;ScriptReturn=1;Publish();
        }

        static byte[] ReadFacility9Message(byte[] bank)
        {
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="9fbc148367b57690725c6c8c1369400cfa8e5304bc7cdb33fa9770bf2bc33ef6")throw new InvalidDataException("Facility9 identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false))){r.ReadBytes(8);if(r.ReadUInt16()!=0xad)throw new InvalidDataException("Facility9 message ID");return r.ReadBytes(r.ReadUInt16());}
        }
        void ReadFacility10Messages(byte[] bank)
        {
            using(var h=SHA256.Create())if(bank==null||BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="3bb663ca14eec86d014cc008e2ad283e73c84a5b707e614bec75332b61aadedd")throw new InvalidDataException("Facility10 bounded source identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JF10E1"||r.ReadUInt16()!=6)throw new InvalidDataException("Facility10 header");
                for(int id=0x59;id<=0x5e;id++){if(r.ReadUInt16()!=id)throw new InvalidDataException("Facility10 message order");int len=r.ReadUInt16();if(len==0||len>255)throw new InvalidDataException("Facility10 bounds");messages[id]=r.ReadBytes(len);}
                if(r.ReadUInt16()!=62)throw new InvalidDataException("Facility10 glyph count");r.ReadBytes(62*30);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility10 tail");
            }
        }
        void ReadFacility(byte[] bank)
        {
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="34c5433eaef4ee2d96f12bcc2b6d15bfc7aafefb4cc182b2b7a0da6b45578e5f")throw new InvalidDataException("Facility identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JFENT1")throw new InvalidDataException("Facility header");
                int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(15232);}
                n=r.ReadUInt16();for(int i=0;i<n;i++)
                {
                    int id=r.ReadUInt16(),len=r.ReadUInt16();if(len<0||len>256)throw new InvalidDataException("Facility message bound");
                    byte[] b=r.ReadBytes(len);if(b.Length!=len)throw new EndOfStreamException();messages[id]=b;
                }
                n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(28);}
                n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(5120);}
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Facility trailing data");
            }
        }
        void Publish(){Message=pages[page];Portrait=portraits[page];Slot=Facility==1?(Message==0x3b||Message==0x3d?2:1):Facility==2&&Message==0x7e||Facility==10&&(Message==0x5b||Message==0x5e)?2:0;if(!messages.ContainsKey(Message))throw new InvalidDataException("Missing facility message");}
        public void CompleteWait()
        {
            if(Finished)throw new InvalidOperationException("No pending C7 wait");
            closedPulse=false;page++;
            if(Facility==1&&page==4){closedPulse=true;MusicLogical=4;}
            if(page<pages.Length){Publish();return;}
            if(Facility==1&&(state[0xcd6]&0x10)==0)state[0xcd6]|=0x10;
            if(Facility==10)state[0xcd6]|=0x80;
            // Initial slot3 jumps to file77A/F2 without F8: preserve AX1.
            // The other covered entries execute F8 before terminating at F2.
            P(state,0xd5c,0);state[0xb87a]=0xf2;ScriptReturn=Facility==3?1:0;Finished=true;Message=-1;Portrait=-1;
        }
    }
}
