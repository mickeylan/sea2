using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Closed port0/culture0 MAIN87C6..883B slice. MESSAGE181 has exactly
    // three glyphs and no controls;8BD0 is empty;8BD8 is LF,%s,A0AA.
    // Newline4965 resets X to61 and adds16 before the single writer Y40.
    public sealed class JohnInformationPortName
    {
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        public JohnInformationPortName(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="79a0f9b72ee30fa8797040b509110c80302fed5747b6387ae50b196e79408e12")throw new InvalidDataException("Information PAT bank identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2IPORT1")throw new InvalidDataException("Information port bank header");
                for(int i=0;i<7;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Information PAT structure");
            }
        }
        public bool Draw(byte[] canvas,byte[] state)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(state==null||state.Length!=65536)throw new ArgumentException("DS64K");
            // Other ports/cultures need their own authenticated message/cursor path.
            if(state[0xcae]!=0||state[0x6aa1]!=0)return false;
            var codes=new List<int>();int p=0x5f58;
            while(state[p]!=0)
            {
                if(p>=0x5f6a||state[p]<129||state[p+1]==0)throw new NotSupportedException("Unclosed port name encoding");
                codes.Add(state[p]*256+state[p+1]);p+=2;
            }
            codes.Add(0xa0aa);
            int[] title={0x9444,0x936e,0x9549};
            foreach(int code in title)if(!glyphs.ContainsKey(code))throw new NotSupportedException("Missing title PAT");
            foreach(int code in codes)if(!glyphs.ContainsKey(code))throw new NotSupportedException("Missing port PAT");
            if(codes.Count>9)throw new NotSupportedException("Unclosed name wrapping");
            Paint(canvas,title,48);
            // 8809..881F ->0906 fills18 byte columns by16 rows, color7,
            // at logical(61,24), before the newline/name print.
            for(int y=64;y<80;y++)for(int x=488;x<632;x++)canvas[y*640+x]=7;
            Paint(canvas,codes.ToArray(),64);return true;
        }
        void Paint(byte[] c,int[] codes,int top)
        {
            for(int i=0;i<codes.Length;i++)for(int y=0;y<14;y++)for(int x=0;x<16;x++)
                c[(top+y)*640+488+16*i+x]=(byte)((glyphs[codes[i]][2*y+x/8]&(128>>(x%8)))==0?7:0);
        }
    }
}
