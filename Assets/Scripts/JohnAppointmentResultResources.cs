using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
namespace Sea2.Prototype
{
    // Required6F24 message/PAT delta and immutable AF52..55 source ranges.
    // Names are always read from current DS; this bank never overwrites them.
    public sealed class JohnAppointmentResultResources
    {
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        readonly byte[] ranges;
        readonly Func<int,byte[]> goodsName,goodsGlyph;
        static BinaryReader Open(byte[] bytes,string hash,string magic)
        {
            using(var sha=SHA256.Create())if(bytes==null||BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()!=hash)throw new InvalidDataException("Appointment result identity");
            var r=new BinaryReader(new MemoryStream(bytes,false));if(Encoding.ASCII.GetString(r.ReadBytes(8))!=magic)throw new InvalidDataException("Appointment result magic");return r;
        }
        void Glyphs(BinaryReader r){int n=r.ReadUInt16();for(int i=0;i<n;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new InvalidDataException("Result PAT length");if(!glyphs.ContainsKey(code))glyphs.Add(code,g);else for(int j=0;j<28;j++)if(glyphs[code][j]!=g[j])throw new InvalidDataException("Result PAT conflict");}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Result trailing bytes");}
        public JohnAppointmentResultResources(byte[] result,byte[] names,Func<int,byte[]> currentGoodsName=null,Func<int,byte[]> currentGoodsGlyph=null,byte[] statuses=null)
        {
            using(var r=Open(result,"afb2b5a5ab5fba38ad04b51e41ba46f7cc01abe9b34c12ddc2009115529f1a1c","S2APRS01")){ranges=r.ReadBytes(4);int n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16(),length=r.ReadUInt16();messages.Add(id,r.ReadBytes(length));}Glyphs(r);}
            using(var r=Open(names,"36405e70bea8780a4a7dbf67d781fad73df625e8a945fe54aa2885033492802c","S2APNM01")){int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();int length=r.ReadUInt16();r.ReadBytes(length);}Glyphs(r);}
            goodsName=currentGoodsName;goodsGlyph=currentGoodsGlyph;
            if(statuses!=null)using(var r=Open(statuses,"40da48920701fab4c268b4ce36a4b7afec4b54c59ee841e9e07f2ba0aec954db","S2APST01")){int n=r.ReadUInt16();if(n!=5)throw new InvalidDataException("Result status count");for(int i=0;i<n;i++){int id=r.ReadUInt16(),length=r.ReadUInt16();messages.Add(id,r.ReadBytes(length));}Glyphs(r);}
        }
        public int Start(int detail){if(detail<0||detail>2)throw new ArgumentOutOfRangeException("detail");return ranges[detail];}
        public int End(int detail){if(detail<0||detail>2)throw new ArgumentOutOfRangeException("detail");return ranges[detail+1];}
        public byte[] GoodsName(int id){if(goodsName==null)throw new NotSupportedException("Result goods names not loaded");return (byte[])goodsName(id).Clone();}
        public byte[] Glyph(int code){byte[] b;if(!glyphs.TryGetValue(code,out b)){if(goodsGlyph!=null)return (byte[])goodsGlyph(code).Clone();throw new NotSupportedException("Result PAT "+code.ToString("X4"));}return (byte[])b.Clone();}
        public byte[] Format(int id,object arg=null)
        {
            byte[] raw;if(!messages.TryGetValue(id,out raw))throw new NotSupportedException("Result message "+id.ToString("X"));var b=new List<byte>();int used=0;
            for(int i=0;i<raw.Length;i++){
                byte c=raw[i];if(c>=0x81&&c<=0xd8){if(i+1==raw.Length)throw new InvalidDataException("Result PAT pair");b.Add(c);b.Add(raw[++i]);}
                else if(c!=37)b.Add(c);
                else {if(++i==raw.Length||used++!=0)throw new NotSupportedException("Result format arguments");if(raw[i]==115&&arg is byte[])b.AddRange((byte[])arg);else if(raw[i]==100&&arg is int)b.AddRange(Encoding.ASCII.GetBytes(((int)arg).ToString(CultureInfo.InvariantCulture)));else throw new NotSupportedException("Result format conversion");}
            }
            if(used!=(arg==null?0:1))throw new NotSupportedException("Result unused argument");return b.ToArray();
        }
    }
}
