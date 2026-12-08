using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Only 7F06/7DAC and 8CEB's ordinary FF-fleet MSG48 ->7F6E->MSG4B.
    // Caller owns the intervening490B, MENU3 and final796D. No business substitute.
    public sealed class JohnPortChatConversationScreen
    {
        readonly byte[] ui;readonly JohnPortChatResources text;readonly JohnPortChatPortraits portraits;
        byte[] saved;int lineStep;
        public bool IsOpen {get{return saved!=null;}}
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnPortChatConversationScreen(byte[] primitives,JohnPortChatResources source,JohnPortChatPortraits faces)
        {
            if(primitives==null||source==null||faces==null)throw new ArgumentNullException();
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(primitives)).Replace("-", "").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Conversation7358 primitives");
            ui=(byte[])primitives.Clone();text=source;portraits=faces;
        }
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {
            for(int row=0;row<h;row++)for(int col=0;col<8*w;col++){
                int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(row%8)+p]>>(7-col%8))&1)<<p;
                c[(y+row)*640+x+col]=(byte)color;
            }
        }
        JohnPostedQuoteCursor Print(byte[] c,int message,int step)
        {
            var cursor=new JohnPostedQuoteCursor(text.Message(message),step,31,56,31,208);
            // 7358's DS8B3B and7F6E's DS8B79 are both ESC C0/ESC B7.
            foreach(var cell in cursor.Cells){
                if(cell.WidthBytes!=2||cell.XByte<31||cell.XByte*8+16>464||cell.Y<208||cell.Y+14>320)throw new NotSupportedException("Unclosed conversation text/control");
                byte[] g=text.Glyph(cell.Code);
                for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)!=0?0:7);
            }
            return cursor;
        }
        public void Open(byte[] canvas,int actor,int inheritedLineStep){OpenMessage(canvas,actor,inheritedLineStep,0x48);}
        // Source8D3E sharedrand3 selects45..47 for samefleet after original7F06.
        public void OpenMessage(byte[] canvas,int actor,int inheritedLineStep,int message)
        {
            if(message<0x45||message>0x48)throw new NotSupportedException("Unclosed chat opening message");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Conversation snapshot owned");
            // Resolve both future strings/portrait privately before publication.
            byte[] face=portraits.Portrait(actor),c=(byte[])canvas.Clone();
            Print((byte[])c.Clone(),0x4b,inheritedLineStep);
            // 7DAC direct50C4 snapshot is39 bytes x144, NOT7849 shadow-expanded.
            // 7358 does not paint the menu's right/bottom shadows.
            Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);
            Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);
            for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;
            Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);
            // Original dimensions: width8 BYTES=64 pixels, height50h=80.
            for(int y=0;y<80;y++)Array.Copy(face,64*y,c,(248+y)*640+176,64);
            var cursor=Print(c,message,inheritedLineStep);
            byte[] before=new byte[312*144];for(int y=0;y<144;y++)Array.Copy(canvas,(232+y)*640+160,before,312*y,312);
            saved=before;lineStep=inheritedLineStep;Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        // Invoke only AFTER caller has acknowledged and restored490B's indicator.
        public void AfterGreeting(byte[] canvas)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Conversation not owned");
            byte[] c=(byte[])canvas.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)c[y*640+x]=7;
            var cursor=Print(c,0x4b,lineStep);Array.Copy(c,canvas,c.Length);Cursor=cursor;
        }
        // Target only. Caller drives7F06's distinct796D144-height/10pair owner.
        public byte[] RestoredTarget(byte[] canvas)
        {
            Canvas(canvas);if(!IsOpen)throw new InvalidOperationException("Conversation not owned");
            byte[] c=(byte[])canvas.Clone();for(int y=0;y<144;y++)Array.Copy(saved,312*y,c,(232+y)*640+160,312);return c;
        }
        public void CompleteRestore(){if(!IsOpen)throw new InvalidOperationException("Conversation not owned");saved=null;}
    }
}
