using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
namespace Sea2.Prototype
{
    // CD71 text projection only. Raw ESC C/F/B controls remain for the renderer.
    // Not a modal owner: no MENU header scratch, 7358, 490B or F79 redraw here.
    public static class JohnProtagonistInformationText
    {
        public sealed class Run
        {
            public readonly int XByte,Y;
            readonly byte[] raw;
            public byte[] Raw {get{return (byte[])raw.Clone();}}
            public Run(int x,int y,byte[] bytes){XByte=x;Y=y;raw=(byte[])bytes.Clone();}
        }
        static byte[] Hex(string value){var b=new byte[value.Length/2];for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(value.Substring(2*i,2),16);return b;}
        static byte[] Join(params byte[][] parts){var b=new List<byte>();foreach(var p in parts)b.AddRange(p);return b.ToArray();}
        static byte[] Number(int value,int width){return Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture).PadLeft(width));}
        static byte[] Field(byte[] value,int width,bool left)
        {
            if(value==null||value.Length==0||Array.IndexOf(value,(byte)0)>=0)throw new ArgumentException("Bounded source string");
            for(int i=0;i<value.Length;i++)if(value[i]>=128){if(++i>=value.Length)throw new ArgumentException("Source PAT pair");}
            var pad=new byte[Math.Max(0,width-value.Length)];for(int i=0;i<pad.Length;i++)pad[i]=32;
            return left?Join(value,pad):Join(pad,value);
        }
        static int Word(byte[] ds,int at){return ds[at]|ds[at+1]<<8;}
        public static Run[] Layout(byte[] ds,byte[][] menu2A,byte[][] countries)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS64K");
            if(menu2A==null||menu2A.Length!=3||countries==null||countries.Length!=6)throw new ArgumentException("Source MENU2A/country pointers");
            int actor=0x125a+14*ds[0x12b5];
            // %5d/%5u have NO l modifier: 4194/430D consume low WORD,
            // despite CD71 pushing DX:AX. Same signed division as money sidebar.
            uint money=(uint)(Word(ds,0x12ae)|Word(ds,0x12b0)<<16);
            string[] rows=JohnMoneyDisplay.Rows(money);
            var list=new List<Run>();
            list.Add(new Run(17,48,Hex("1b43361b46341b423797709953987620202020209cc2ad9998f8")));
            list.Add(new Run(17,72,Join(Hex("1b43351b46319876a4db3a1b4330"),Encoding.ASCII.GetBytes(rows[0]))));
            list.Add(new Run(17,88,Join(Hex("1b43359876a2773a1b4330"),Encoding.ASCII.GetBytes(rows[1]))));
            list.Add(new Run(17,112,Hex("1b43361b463494749e42")));
            for(int i=0;i<3;i++)list.Add(new Run(17,136+16*i,Join(Hex("1b43351b4631"),Field(menu2A[i],4,false),new byte[]{58,27,67,48},Number(Word(ds,actor+2*i),5))));
            for(int i=0;i<6;i++)
            {
                int affinity=ds[actor+6+i];
                list.Add(new Run(28,72+16*i,Join(Hex("1b4335"),Field(countries[i],12,true),new byte[]{58,27,67,48},affinity<100?Hex("1b4332"):new byte[0],Number(Math.Abs(affinity-100),3))));
            }
            return list.ToArray();
        }
    }
}
