using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // 1FD9:95B0 item52 categoryA: B6BC GRAPH22, header/icon and ITEM.MES text.
    // No implicit frame, ACK, restore or choice; caller owns all of those.
    public sealed class JohnInventoryGiftDetailScreen
    {
        readonly byte[] grid;readonly JohnInventoryGiftResources source;readonly Func<byte,byte[]> ascii;
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnInventoryGiftDetailScreen(byte[] bank,JohnInventoryGiftResources resources,Func<byte,byte[]> font)
        {
            if(bank==null||resources==null||font==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50")throw new InvalidDataException("Inventory B6BC GRAPH22 identity");
            grid=new byte[368*152];Array.Copy(bank,8,grid,0,grid.Length);source=resources;ascii=font;
        }
        void Text(byte[] canvas,JohnPostedQuoteCursor cursor)
        {
            foreach(var cell in cursor.Cells){
                byte[] g=cell.WidthBytes==2?source.Glyph(cell.Code):ascii((byte)cell.Code);
                if(g==null||g.Length!=(cell.WidthBytes==2?28:8)||cell.Y+56>480||8*(cell.XByte+cell.WidthBytes)>640)throw new NotSupportedException("Inventory detail glyph/rectangle");
                for(int y=0;y<(cell.WidthBytes==2?14:16);y++)for(int x=0;x<8*cell.WidthBytes;x++)canvas[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((g[cell.WidthBytes==2?2*y+x/8:y/2]>>(7-x%8))&1)!=0?0:7);
            }
        }
        public void Draw(byte[] canvas,byte[] ds,int item)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");source.ValidateItem(ds,item);
            var header=new List<byte>(source.Text(1));header.AddRange(new byte[]{32,40});header.AddRange(source.Text(3));header.AddRange(new byte[]{41,32});
            var title=new JohnPostedQuoteCursor(header.ToArray(),24,14,58,16,144);
            var description=new JohnPostedQuoteCursor(source.Text(2),16,30,53,30,176);
            byte[] c=(byte[])canvas.Clone();for(int y=0;y<152;y++)Array.Copy(grid,368*y,c,(176+y)*640+104,368);
            Text(c,title);byte[] icon=source.Icon();for(int y=0;y<48;y++)Array.Copy(icon,48*y,c,(232+y)*640+128,48);
            Text(c,description);Array.Copy(c,canvas,c.Length);Cursor=description;
        }
    }
}
