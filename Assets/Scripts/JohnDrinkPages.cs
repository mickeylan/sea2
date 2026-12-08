using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // Source6009/5C8A/5D87 page construction. Caller owns waits/state/RNG.
    public sealed class JohnDrinkPages
    {
        readonly JohnDrinkResources source;readonly JohnDrinkCoordinates coordinates;readonly Func<int,byte[]> extraGoods;
        // MENU0A literal rows, local bank SHA40ad6069; NOT DS0728 goods names.
        static readonly byte[][] ScoreCategories={new byte[]{0x9d,0x4e,0x92,0xa8},new byte[]{0x9b,0xbf,0xa0,0xf8},new byte[]{0x98,0xa2,0xa9,0xf1,0x9b,0x34}};
        public JohnDrinkPages(JohnDrinkResources resources,Func<int,byte[]> additionalGoods=null){if(resources==null)throw new ArgumentNullException("resources");source=resources;coordinates=new JohnDrinkCoordinates(source);extraGoods=additionalGoods;}
        public byte[] Format(int message,params object[] arguments)
        {
            byte[] raw=source.Message(message);var b=new List<byte>();int arg=0;
            for(int i=0;i<raw.Length;i++)
            {
                byte a=raw[i];
                if(a>=0x81&&a<=0xd8){if(i+1>=raw.Length)throw new InvalidDataException("Drink format PAT trail");b.Add(a);b.Add(raw[++i]);continue;}
                if(a!=37){b.Add(a);continue;}
                if(++i>=raw.Length)throw new InvalidDataException("Drink format tail");
                if(raw[i]==37){b.Add(37);continue;}
                if(arg>=arguments.Length)throw new InvalidDataException("Drink missing argument");
                if(raw[i]==115){byte[] s=arguments[arg++] as byte[];if(s==null||Array.IndexOf(s,(byte)0)>=0)throw new InvalidDataException("Drink bounded string argument");b.AddRange(s);}
                else if(raw[i]==100)b.AddRange(Encoding.ASCII.GetBytes(Convert.ToInt32(arguments[arg++],CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)));
                else throw new NotSupportedException("Drink conversion not recovered");
            }
            if(arg!=arguments.Length)throw new InvalidDataException("Drink unused arguments");return b.ToArray();
        }
        static int Word(byte[] s,int at){return s[at]|s[at+1]<<8;}
        static void State(byte[] s){if(s==null||s.Length!=65536)throw new ArgumentException("DS64K");}
        public static byte[] String(byte[] s,int at)
        {
            State(s);if(at<0||at>=65536)throw new ArgumentOutOfRangeException("at");var b=new List<byte>();
            for(int i=at;i<Math.Min(65536,at+256);i++){if(s[i]==0)return b.ToArray();b.Add(s[i]);}throw new NotSupportedException("Drink bounded DS string");
        }
        byte[] Category(int id){byte[] pointers=source.SourceData(0x728);if(id<0||2*id+1>=pointers.Length){if(extraGoods!=null)return extraGoods(id);throw new NotSupportedException("Drink category pointer not recovered");}return source.SourceString(Word(pointers,2*id));}
        public byte[] Intro(int message,int leading,byte[] ds)
        {
            State(ds);int at=Word(ds,0xc2ce);
            if(message==0x24)return Format(message);
            if(message==0x84){if(leading<0||leading>2)throw new ArgumentOutOfRangeException("leading");return Format(message,ScoreCategories[leading],String(ds,at),String(ds,at+13));}
            if(message==0x85)return Format(message,String(ds,at),String(ds,at+13));
            throw new ArgumentException("Drink intro message");
        }
        public byte[] ItemHint(int index)
        {
            byte[] p=source.SourceData(0x8de);if(index<0||2*index+1>=p.Length)throw new NotSupportedException("Drink item pointer not recovered");
            var b=new List<byte>(Format(0x25));b.AddRange(Format(0x28,source.SourceString(Word(p,2*index))));return b.ToArray();
        }
        public byte[][] PortHint(byte[] ds,int port)
        {
            State(ds);if(port<0||port>99)throw new ArgumentOutOfRangeException("port");int at=0x5f54+22*port,details=0x6a80+37*port;
            var b=new List<byte>(Format(0x25));b.AddRange(coordinates.Format((ushort)Word(ds,at),(ushort)Word(ds,at+2)));b.AddRange(Format(0x82,String(ds,at+4)));
            byte[] second=ds[details+26]==255?Format(0x2e6):Format(0x83,Category(ds[details+26]));return new[]{b.ToArray(),second};
        }
        public byte[] CategoryHint(int category,int candidate)
        {
            if(candidate<0||candidate>=8)throw new ArgumentOutOfRangeException("candidate");var b=new List<byte>(Format(0x34e,Category(category)));b.AddRange(Format(0x181+candidate));b.AddRange(Format(0x34f));return b.ToArray();
        }
        // 5E71: failed gates return AX0 and bypass request5FC6 in the caller.
        // No random or DS writes. Strings remain bounded/authentic, never substitutions.
        public byte[][] Special(byte[] ds)
        {
            State(ds);int ev=Word(ds,0xd74),actorWord=Word(ds,0xd8a);
            if(ev==11&&actorWord!=255)
                for(int i=0;i<20;i++)if(unchecked((byte)(ds[0x2e57+i]-ds[0xd8c]))==0xf6||ds[0x2e57+i]==ds[0xd8c])return new byte[0][];
            if(!((ev==11&&actorWord!=255)||ev==5)||ds[0xcae]%3!=unchecked((short)actorWord)%3)return new byte[0][];
            int actor=0x12b6+50*(actorWord&255),port=ds[actor+45];
            byte[] name=String(ds,actor),surname=String(ds,actor+13);
            if(port!=255)
            {
                int at=0x5f54+22*port;byte[] location=String(ds,at+4);
                var second=new List<byte>(Format(0x258,location));second.AddRange(coordinates.Format((ushort)Word(ds,at),(ushort)Word(ds,at+2)));second.AddRange(Format(0x259));
                return new[]{Format(0x257,name,surname,location),second.ToArray()};
            }
            int packed=ds[actor+44],item=packed/10,remainder=packed%10,fragment=remainder==0?0:remainder/5+1;
            byte[] pointers=source.SourceData(0x8de);
            if(2*item+1>=pointers.Length)throw new NotSupportedException("Drink special item pointer not yet recovered");
            // Literal MENU0B rows in existing canonical facility bank40ad6069.
            byte[][] fragments={new byte[]{0xad,0xaf,0xa1,0xe8},new byte[]{0x9d,0x4e,0x9e,0xf2,0xa1,0xe8},new byte[]{0xa8,0xdc,0xad,0xaf,0xa1,0xe8}};
            return new[]{Format(0x25a,name,surname,source.SourceString(Word(pointers,2*item)),fragments[fragment]),Format(0x25b)};
        }
        public byte[] Request(byte[] ds)
        {
            State(ds);int at=Word(ds,0xc2ce);var b=new List<byte>(Format(0x199));b.AddRange(Format(0x19a+(ds[at+49]&15)));b.AddRange(Format(0x1a0));return b.ToArray();
        }
    }
}
