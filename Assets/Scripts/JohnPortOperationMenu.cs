using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Static source operation popup: MENU1A/1B/1C/1D/2E, owner20B0C.
    // Callback business remains caller-owned; selecting a row never mutates DS here.
    public sealed class JohnPortOperationMenu
    {
        readonly Dictionary<int,byte[][]> menus=new Dictionary<int,byte[][]>();
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly byte[] ui;byte[] saved;byte[][] rows;
        int longest,width,height,left,top;
        public bool IsOpen {get{return saved!=null;}}
        public int Selection {get;private set;}
        public int MenuId {get;private set;}
        public int DisabledMask {get;private set;}
        public int RowCount {get{return rows==null?0:rows.Length;}}
        static void Identity(byte[] b,string expected){using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Port operation resource identity");}
        public JohnPortOperationMenu(byte[] bank,byte[] primitives)
        {
            Identity(bank,"d9473ca46b1ffffa34ec2ada42d313cb5796bc369a51d2d71c8abaac9712b055");
            Identity(primitives,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");ui=(byte[])primitives.Clone();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2PORTOP"||r.ReadUInt32()!=1)throw new InvalidDataException("Port bank format");
                int count=r.ReadUInt16();if(count!=6)throw new InvalidDataException("Port menu count");
                for(int i=0;i<count;i++)
                {
                    int id=r.ReadUInt16();byte[] raw=r.ReadBytes(r.ReadUInt16());var list=new List<byte[]>();int start=2;
                    for(int at=2;at<raw.Length;at++)if(raw[at]==0){var row=new byte[at-start];Array.Copy(raw,start,row,0,row.Length);list.Add(row);start=at+1;}
                    if(start!=raw.Length||list.Count!=raw[1])throw new InvalidDataException("Port menu rows");menus.Add(id,list.ToArray());
                }
                count=r.ReadUInt16();for(int i=0;i<count;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
                if(r.BaseStream.Position!=bank.Length)throw new InvalidDataException("Port bank tail");
            }
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {for(int dy=0;dy<h;dy++)for(int dx=0;dx<w*8;dx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(dy%8)+p]>>(7-dx%8))&1)<<p;c[(y+dy)*640+x+dx]=(byte)color;}}
        public void Open(byte[] canvas,int id,int mask)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Port popup owns underlay");
            if(id!=0x1a&&id!=0x1b&&id!=0x1c&&id!=0x1d&&id!=0x2e&&id!=0x14)throw new NotSupportedException("Unverified operation caller");
            rows=menus[id];longest=0;foreach(var row in rows)longest=Math.Max(longest,row.Length);
            width=8*(longest+4);height=24*(rows.Length+1);left=624-width;top=id==0x1a?48:id==0x1b?136:id==0x14?248:224;
            saved=new byte[(width+8)*(height+4)];for(int y=0;y<height+4;y++)Array.Copy(canvas,(top+y)*640+left,saved,y*(width+8),width+8);
            Tile(canvas,0x2c20,left,top,1,8);Tile(canvas,0x2ca0,left+8,top,longest+2,8);Tile(canvas,0x2c40,left+width-8,top,1,8);
            Tile(canvas,0x2cc0,left,top+8,1,height-16);Tile(canvas,0x2ce0,left+width-8,top+8,1,height-16);
            for(int y=top+8;y<top+height-8;y++)for(int x=left+8;x<left+width-8;x++)canvas[y*640+x]=7;
            Tile(canvas,0x2c60,left,top+height-8,1,8);Tile(canvas,0x2d00,left+8,top+height-8,longest+2,8);Tile(canvas,0x2c80,left+width-8,top+height-8,1,8);
            for(int y=top+4;y<top+height+4;y++)for(int x=left+width;x<left+width+8;x++)canvas[y*640+x]=(byte)((((y%2==0?0xaf:0x5f)>>(7-x%8))&1)*15);
            for(int y=top+height;y<top+height+4;y++)for(int x=left;x<left+width;x++)canvas[y*640+x]=(byte)((((x<left+8?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))>>(7-x%8))&1)*15);
            for(int j=0;j<rows.Length;j++)
            {
                byte[] row=rows[j];int x0=left+16+8*((longest-row.Length)/2),y0=top+16+24*j;
                for(int i=0;i<row.Length;i++){if(row[i]==32)continue;int offset=i;byte[] g=glyphs[row[i]*256+row[++i]];for(int y=0;y<14;y++)for(int x=0;x<16;x++)canvas[(y0+y)*640+x0+offset*8+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)==0?7:0);}
                if((mask&(1<<j))!=0)for(int y=0;y<16;y++)for(int x=0;x<longest*8;x++)if(((ui[0x280+y]>>(7-x%8))&1)!=0)canvas[(y0+y)*640+left+16+x]=7;
            }
            MenuId=id;DisabledMask=mask;Selection=0;Xor(canvas,0);
        }
        void Xor(byte[] c,int row){for(int y=top+16+24*row;y<top+32+24*row;y++)for(int x=left+8;x<left+width-8;x++)c[y*640+x]^=7;}
        public bool Key(byte[] c,int key,out int result)
        {
            Canvas(c);result=-1;if(!IsOpen)return false;
            if(key==27||key==48){Close(c);result=255;return true;}
            if(key==13){if((DisabledMask&(1<<Selection))!=0)return true;result=Selection;return true;}
            int next=Selection;if(key==30||key==56)next=(Selection+rows.Length-1)%rows.Length;else if(key==31||key==50)next=(Selection+1)%rows.Length;else return false;
            Xor(c,Selection);Selection=next;Xor(c,Selection);return true;
        }
        public bool Click(byte[] c,int x,int y,out int result)
        {
            result=-1;if(!IsOpen)return false;int row=(y-top-16)/24;
            if(x<left+8||x>=left+width-8||y<top+16||row>=rows.Length||y>=top+32+24*row)return false;
            Xor(c,Selection);Selection=row;Xor(c,Selection);return Key(c,13,out result);
        }
        public void Close(byte[] c){Canvas(c);if(!IsOpen)return;for(int y=0;y<height+4;y++)Array.Copy(saved,y*(width+8),c,(top+y)*640+left,width+8);saved=null;}
    }
}
