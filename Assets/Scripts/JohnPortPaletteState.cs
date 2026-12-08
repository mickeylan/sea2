using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Original completed city-display endpoint, not the unknown first fade-in.
    // FEA645D clears inversion; 00008C53 selects target viaFEA98CE, then8DA0
    // calls99E8/99CE to completion. With03EA0, currentBCD6 equals target8C36.
    public sealed class JohnPortPaletteState
    {
        readonly byte[] selectors,city,storage;
        public JohnPortPaletteState(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="a33a4b0f0981daf2438ecc1e7ed9d90749818f7b1f43da57a859117fd142df3b")throw new InvalidDataException("Original port palettes identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2CPAL01")throw new InvalidDataException("Port palette header");
                selectors=r.ReadBytes(6);if(r.ReadUInt16()!=4)throw new InvalidDataException("Source palette count");
                city=r.ReadBytes(192);storage=r.ReadBytes(48);if(city.Length!=192||storage.Length!=48||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Port palette bounds");
            }
        }
        public byte[] CityTarget(int time)
        {
            if(time<0||time>=72)throw new NotSupportedException("Only original six time-selector entries recovered");
            var result=new byte[48];Array.Copy(city,48*selectors[time/12],result,0,48);return result;
        }
        public byte[] StorageTarget(){return (byte[])storage.Clone();}
        // Call exactly at normal initial John city-ready endpoint. Do not use
        // this API to skip an interactive facility/sleep transition.
        public byte[] CompleteInitialCity(byte[] retained)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(retained[0x12b5]!=0||retained[0xcae]!=0||retained[0x535]!=24||retained[0x3ea]!=0)throw new NotSupportedException("Only normal initial John city completed display endpoint");
            byte[] s=(byte[])retained.Clone(),target=CityTarget(24);
            s[0xc2d6]=0;Array.Copy(target,0,s,0x8c36,48);Array.Copy(target,0,s,0xbcd6,48);return s;
        }
        // First port B332 entry AFTER A171 and the completed city endpoint.
        // A4AA0/CB3low0 calls FEA9914: tick24 loads A50C and returns1.
        // B36B then chooses that SAME target and99E8 has no changed pass.
        // This bounded endpoint must not be used to skip later palette waits.
        public byte[] PrepareInitialActivity(byte[] retained)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(retained[0x12b5]!=0||retained[0xcae]!=0||retained[0x535]!=24||retained[0x3ea]!=0||retained[0xc2d6]!=0||retained[0xa4aa]!=0||(retained[0xcb3]&15)!=0)
                throw new NotSupportedException("Only first normal John B332 activity endpoint");
            byte[] target=CityTarget(24);
            for(int i=0;i<48;i++)if(retained[0x8c36+i]!=target[i]||retained[0xbcd6+i]!=target[i])
                throw new NotSupportedException("First B332 requires completed city palette; cannot skip99E8 waits");
            byte[] s=(byte[])retained.Clone();s[0xa4aa]=1;return s;
        }
        // B390..B3E3 DATA writes only. Host must perform the conditional
        // B303 repaint BETWEEN the sentinel check and these palette/sleep writes.
        // No99E8/convergence occurs here; the next B332 entry owns its waits.
        // Never use this as a sleep or completed-day shortcut.
        public byte[] PublishActivityReturn(byte[] retained,byte duration)
        {return PublishActivityReturn(retained,duration,null);}
        // B3A5 host redraw runs with the ADDED535, before sleep72 or target
        // publication. The callback owns real B303 rendering, not a fake fade.
        public byte[] PublishActivityReturn(byte[] retained,byte duration,Action<byte[]> redrawCity)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(retained[0xcae]>=100)throw new NotSupportedException("Port B332 return only");
            byte[] s=(byte[])retained.Clone();s[0x535]=unchecked((byte)(s[0x535]+duration));
            // B395/B4FA exits BEFORE second B303, sleep72, target andA4AA.
            if(s[0x533]>=240||s[0x534]>=240||s[0x535]>=240)return s;
            if(redrawCity!=null)redrawCity(s);
            if((s[0xcb0]&128)!=0)s[0x535]=72;
            else if(s[0xc2d6]==0){byte[] target=CityTarget(s[0x535]>=72?0:s[0x535]);Array.Copy(target,0,s,0x8c36,48);}
            s[0xa4aa]=1;return s;
        }
        // Original0000:9918 single pass. This does not choose a scheduler or
        // fabricate a duration. A changed pass requires caller5998(1) before
        // another pass; even the last changing pass returns changed=true.
        // Target is a caller pointer: sleep99F2 uses stack black, not8C36.
        public static byte[] StepCurrent(byte[] retained,byte[] target,out bool changed,out ushort[] hardwareWords)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            if(target==null||target.Length!=48)throw new ArgumentException("Original48component target");
            for(int i=0;i<48;i++)if(target[i]>15||retained[0xbcd6+i]>15)throw new NotSupportedException("Only initialized nibble palette admitted");
            byte[] s=(byte[])retained.Clone();changed=false;
            for(int i=0;i<48;i++)
            {
                int a=s[0xbcd6+i],b=target[i];if(a==b)continue;
                changed=true;s[0xbcd6+i]=(byte)(a<b?a+1:a-1);
            }
            hardwareWords=changed?new ushort[16]:new ushort[0];
            if(changed)for(int i=0;i<16;i++)
            {
                int at=0xbcd6+3*i,a=s[at],b=s[at+1],c=s[at+2];
                if(s[0xc2d6]!=0){a=15-a;b=15-b;c=15-c;}
                hardwareWords[i]=(ushort)(a|(b<<4)|(c<<8));
            }
            return s;
        }
        // MAIN159B: source triplet channels1/2/0 become VGA R/G/B,
        // each nibble shifted2; export policy scales DAC0..63 to RGB8.
        public static byte[] DisplayRgb(byte[] retained)
        {
            if(retained==null||retained.Length!=65536)throw new ArgumentException("Retained DS64K");
            var rgb=new byte[48];int[] order={1,2,0};bool invert=retained[0xc2d6]!=0;
            for(int i=0;i<16;i++)for(int ch=0;ch<3;ch++)
            {
                int n=retained[0xbcd6+3*i+order[ch]];if(n>15)throw new InvalidDataException("Uninitialized original current palette");
                if(invert)n=15-n;rgb[3*i+ch]=(byte)((n*4*255+31)/63);
            }
            return rgb;
        }
    }
}
