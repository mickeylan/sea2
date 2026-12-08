using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Ordinary8F03 MESSAGE96 frame, not SNR: originalChinesePAT plus caller's
    // verified8byteROM provider. Missing ROM refuses before touching any canvas.
    public sealed class JohnPostedQuoteScreen
    {
        readonly byte[] ui;
        readonly int bankY;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();
        readonly JohnPostedQuote quote;
        public JohnPostedQuoteCursor LastPortCursor { get; private set; }
        byte[] quantityPrompt;
        byte[] hagglingPrompt;
        public void LoadHagglingPrompt(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="e6e6d45122d5bac0a60823d52758802c683b442e3079ad195888c2b1f83f5107")throw new InvalidDataException("MESSAGE6 identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {r.ReadBytes(8);hagglingPrompt=r.ReadBytes(r.ReadUInt16());int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);}
        }
        public void DrawHagglingPrompt(byte[] canvas,int inheritedLineStep)
        {
            if(hagglingPrompt==null)throw new InvalidOperationException("Load original MESSAGE6 first");
            DrawText(canvas,hagglingPrompt,inheritedLineStep,null);
        }
        // Ordinary8F03 callers may supply their own authenticated text/PAT bank;
        // they must not load an unrelated commodity catalog just to draw a frame.
        public JohnPostedQuoteScreen(byte[] primitives)
        {
            if(primitives==null)throw new ArgumentNullException("primitives");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Quote frame identity");
            ui=(byte[])primitives.Clone();bankY=40;
        }
        public JohnPostedQuoteScreen(byte[] primitives,byte[] catalog)
        {
            if(primitives==null)throw new ArgumentNullException("primitives");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Quote frame identity");
            quote=new JohnPostedQuote(catalog);ui=(byte[])primitives.Clone();bankY=40;
            using(var r=new BinaryReader(new MemoryStream(catalog,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JQTC24")throw new InvalidDataException("Quote requires full catalog");
                r.ReadBytes(r.ReadUInt16());int count=r.ReadUInt16();
                for(int i=0;i<count;i++){r.ReadUInt16();r.ReadBytes(r.ReadUInt16());}
                int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));
            }
        }
        public void LoadQuantityPrompt(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="0ee6fd9522a995d0e33beb13cb875e9978e301ddf428455aebe6410c9fe79366")throw new InvalidDataException("MESSAGE9 identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {r.ReadBytes(8);quantityPrompt=r.ReadBytes(r.ReadUInt16());int n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs[r.ReadUInt16()]=r.ReadBytes(28);}
        }
        public void DrawQuantityPrompt(byte[] canvas,int inheritedLineStep)
        {
            if(quantityPrompt==null)throw new InvalidOperationException("Load original MESSAGE9 first");
            DrawText(canvas,quantityPrompt,inheritedLineStep,null);
        }
        public void DrawPortText(byte[] canvas,byte[] text,Func<int,byte[]> patGlyph,int inheritedLineStep,Func<byte,byte[]> ascii)
        {
            if(patGlyph==null)throw new ArgumentNullException("patGlyph");
            var layout=new JohnPostedQuoteCursor(text,inheritedLineStep);
            foreach(var cell in layout.Cells)if(cell.WidthBytes==2)
            {
                byte[] g=patGlyph(cell.Code);
                if(g==null)throw new NotSupportedException("Missing port PAT glyph");
                glyphs[cell.Code]=g;
            }
            LastPortCursor=DrawText(canvas,text,inheritedLineStep,ascii);
        }
        // Ordinary56EE append: preserve the completed49BD cursor and all
        // existing frame/pixels. Supported normal PAT/ASCII/LF streams only.
        public void AppendPortText(byte[] canvas,byte[] text,Func<int,byte[]> patGlyph,int inheritedLineStep,Func<byte,byte[]> ascii)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(patGlyph==null)throw new ArgumentNullException("patGlyph");
            if(LastPortCursor==null)throw new InvalidOperationException("Begin ordinary8F03 text before56EE append");
            var layout=new JohnPostedQuoteCursor(text,inheritedLineStep,32,56,LastPortCursor.XByte,LastPortCursor.Y);
            var cells=layout.Cells;var resolved=new byte[cells.Length][];
            for(int i=0;i<cells.Length;i++)
            {
                var cell=cells[i];byte[] g=cell.WidthBytes==2?patGlyph(cell.Code):ascii==null?null:ascii((byte)cell.Code);
                if(g==null||g.Length!=(cell.WidthBytes==2?28:8))throw new NotSupportedException("Missing append glyph");
                if(bankY+cell.Y+16>480||cell.XByte*8+8*cell.WidthBytes>640)throw new NotSupportedException("Append outside canvas");
                resolved[i]=(byte[])g.Clone();
            }
            byte[] c=(byte[])canvas.Clone();
            for(int i=0;i<cells.Length;i++)
            {
                var cell=cells[i];byte[] g=resolved[i];int width=cell.WidthBytes*8,height=cell.WidthBytes==2?14:16;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){int at=cell.WidthBytes==2?2*y+x/8:y/2;c[(bankY+cell.Y+y)*640+cell.XByte*8+x]=(byte)(((g[at]>>(7-x%8))&1)!=0?0:7);}
            }
            Array.Copy(c,canvas,c.Length);LastPortCursor=layout;
        }
        void Tile(byte[] c,int at,int x,int y,int w,int height)
        {
            for(int row=0;row<height;row++)for(int col=0;col<w*8;col++)
            {int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(row%8)+p]>>(7-col%8))&1)<<p;c[(bankY+y+row)*640+x+col]=(byte)color;}
        }
        public JohnPostedQuoteCursor Draw(byte[] canvas,int good,ushort price,int inheritedLineStep,Func<byte,byte[]> verifiedRomGlyph)
        {
            if(verifiedRomGlyph==null)throw new ArgumentNullException("verifiedRomGlyph");
            return DrawText(canvas,quote.FormatGoodWord(good,price),inheritedLineStep,verifiedRomGlyph);
        }
        JohnPostedQuoteCursor DrawText(byte[] canvas,byte[] text,int inheritedLineStep,Func<byte,byte[]> verifiedRomGlyph)
        {
            if(canvas==null||canvas.Length!=307200)throw new ArgumentException("Canvas640x480");
            var layout=new JohnPostedQuoteCursor(text,inheritedLineStep);
            var cells=layout.Cells;var resolved=new byte[cells.Length][];
            for(int i=0;i<cells.Length;i++)
            {
                var cell=cells[i];byte[] g;
                if(cell.WidthBytes==1)
                {
                    g=verifiedRomGlyph((byte)cell.Code);
                    if(g==null||g.Length!=8)throw new ArgumentException("Expected verified original ROM8bytes");
                }
                else if(!glyphs.TryGetValue(cell.Code,out g))throw new NotSupportedException("Unverified quoteChinese glyph");
                resolved[i]=(byte[])g.Clone();
                if(bankY+cell.Y+16>480||cell.XByte<0||cell.XByte*8+8*cell.WidthBytes>640)throw new NotSupportedException("Quote outside canvas");
            }
            var c=(byte[])canvas.Clone();
            // Both constructors use ordinary8F03 logical coordinates. MAIN0164
            // applies the same planar bank+40 to frame and text, including
            // catalog MESSAGE96 and quantity/haggling prompts.
            Tile(c,0x2c20,240,8,1,8);Tile(c,0x2ca0,248,8,28,8);Tile(c,0x2c40,472,8,1,8);
            Tile(c,0x2cc0,240,16,1,112);Tile(c,0x2ce0,472,16,1,112);
            for(int y=16;y<128;y++)for(int x=248;x<472;x++)c[(bankY+y)*640+x]=7;
            Tile(c,0x2c60,240,128,1,8);Tile(c,0x2d00,248,128,28,8);Tile(c,0x2c80,472,128,1,8);
            for(int i=0;i<cells.Length;i++)
            {
                var cell=cells[i];byte[] g=resolved[i];int width=8*cell.WidthBytes,height=cell.WidthBytes==1?16:14;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {int at=cell.WidthBytes==1?y/2:2*y+x/8;c[(bankY+cell.Y+y)*640+cell.XByte*8+x]=(byte)(((g[at]>>(7-x%8))&1)!=0?0:7);}
            }
            Array.Copy(c,canvas,c.Length);return layout;
        }
    }
}
