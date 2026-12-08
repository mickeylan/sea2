using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // MAIN image 27755/272F9/27408 -> FEA:B5CE -> image14364/1387A.
    // Keyboard slice only; caller owns outer poll RNG and callback dispatch.
    public sealed class JohnFacility1MenuScreen
    {
        readonly byte[] ui;
        readonly Func<int,byte[][]> menuRows;
        readonly Func<int,byte[]> glyph;
        byte[] saved;
        byte[][] rows;
        int longest,width,height,frameTop,frameLeft=480;
        public int RestoreLeft {get{return frameLeft;}}
        bool deferClose;
        public bool Closing {get;private set;}
        public int RestoreWidth {get{return width+8;}}
        public int RestoreHeight {get{return height+4;}}
        public int RestoreTop {get{return frameTop;}}
        public bool KeyDeferred(byte[] c,int key,out int result){deferClose=true;try{return Key(c,key,out result);}finally{deferClose=false;}}
        public bool ClickDeferred(byte[] c,int x,int y,out int result){deferClose=true;try{return Click(c,x,y,out result);}finally{deferClose=false;}}
        public byte[] RestoreTarget(byte[] c){Canvas(c);if(!Closing)throw new InvalidOperationException("No deferred menu close");byte[] target=(byte[])c.Clone();for(int y=0;y<height+4;y++)Array.Copy(saved,y*(width+8),target,(frameTop+y)*640+frameLeft,width+8);return target;}
        public void CompleteDeferredClose(byte[] c){if(!Closing)throw new InvalidOperationException("No deferred menu close");Close(c);}
        public int Selection { get; private set; }
        public int DisabledMask { get; private set; }
        public bool IsOpen { get { return saved!=null; } }
        public int RowCount { get { return rows==null?0:rows.Length; } }
        public JohnFacility1MenuScreen(byte[] primitives,JohnFacility1Resources source)
        {
            if(primitives==null || source==null)throw new ArgumentNullException();
            using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(primitives)).Replace("-", "").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Facility frame identity");
            ui=(byte[])primitives.Clone();menuRows=source.MenuRows;glyph=source.Glyph;
        }
        public JohnFacility1MenuScreen(byte[] primitives,Func<int,byte[][]> rowsSource,Func<int,byte[]> glyphSource)
        {
            if(primitives==null||rowsSource==null||glyphSource==null)throw new ArgumentNullException();
            using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(primitives)).Replace("-","").ToLowerInvariant()!="ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef")throw new InvalidDataException("Facility frame identity");
            ui=(byte[])primitives.Clone();menuRows=rowsSource;glyph=glyphSource;
        }
        static void Canvas(byte[] c) { if(c==null || c.Length!=307200)throw new ArgumentException("Canvas640x480"); }
        void Tile(byte[] c,int at,int x,int y,int w,int h)
        {
            for(int dy=0;dy<h;dy++)for(int dx=0;dx<8*w;dx++)
            {int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(dy%8)+p]>>(7-dx%8))&1)<<p;c[(y+dy)*640+x+dx]=(byte)color;}
        }
        public void Open(byte[] canvas,int menuId,bool compressedServices,int disabledMask)
        {
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            if(menuId!=15 && menuId!=14 && menuId!=13 && menuId!=9 && menuId!=8 && menuId!=4 && menuId!=1 && menuId!=3)throw new NotSupportedException("Unverified facility menu caller");
            if(compressedServices && menuId!=14)throw new ArgumentException("Only MENU0E compresses");
            if(disabledMask<0 || disabledMask>65535)throw new ArgumentOutOfRangeException("disabledMask");
            byte[][] source=menuRows(menuId);
            if(compressedServices)source=new byte[][] {source[2],source[3]};
            // 1FD9:8E42 (MENU3) explicitly passes BL2. FEA:44D2 consumes
            // saved BL as A158; resource header3 is not the selectable-row
            // count. Raw row2 is not admitted to callback dispatch.
            if(menuId==3){if(source.Length!=3)throw new InvalidDataException("Chat MENU3 source record");source=new byte[][] {source[0],source[1]};}
            // MENU8 1FD9:8799 passes AX3C/DX40 to44C4: physical104.
            // MENU9 and MENU0D/0E/0F pass DX68: physical144.
            // Both pass through7358->MAIN0164's single +40 mapping.
            OpenRows(canvas,source,disabledMask,menuId==8?104:144);
        }
        // 1FD9:9561..9569 passes MENU0's four rows through B5CE at3C/68.
        // Separate API avoids reinterpreting existing host menuId0 sentinel.
        public void OpenSlot8Rows(byte[] canvas,byte[][] source)
        {
            if(source==null||source.Length!=4)throw new ArgumentException("Four source MENU0 rows required");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            var copy=new byte[4][];for(int i=0;i<4;i++){if(source[i]==null)throw new ArgumentException("Null MENU0 row");copy[i]=(byte[])source[i].Clone();}
            OpenRows(canvas,copy,0,144);
        }
        // D321 passes DS08DE six string pointers directly to the same B5CE
        // one-column selector at AX3C/DX68. It is not an actor/ship TABLE.
        public void OpenCountryRows(byte[] canvas,byte[][] source)
        {
            if(source==null||source.Length!=6)throw new ArgumentException("Six source country strings required");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            var rowsCopy=new byte[6][];for(int i=0;i<6;i++){if(source[i]==null)throw new ArgumentException("Null country string");rowsCopy[i]=(byte[])source[i].Clone();}
            OpenRows(canvas,rowsCopy,0,144);
        }
        // 1FD9:6E4C country7 and detail3 both call B5CE at3C/68;
        // unlike D321's six-country caller, appointment includes category6.
        public void OpenAppointmentRows(byte[] canvas,byte[][] source)
        {
            if(source==null||(source.Length!=7&&source.Length!=3))throw new ArgumentException("Appointment source needs seven countries or three details");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            var copy=new byte[source.Length][];
            for(int i=0;i<copy.Length;i++){if(source[i]==null)throw new ArgumentException("Null appointment row");copy[i]=(byte[])source[i].Clone();}
            OpenRows(canvas,copy,0,144);
        }
        // 1FD9:7701 direct AF72/AF7B pointers, BL2, AX3C/DX68.
        public void OpenRow5Rows(byte[] canvas,byte[][] source)
        {
            if(source==null||source.Length!=2)throw new ArgumentException("Two authenticated row5 labels required");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            var copy=new byte[2][];for(int i=0;i<2;i++){if(source[i]==null)throw new ArgumentException("Null row5 label");copy[i]=(byte[])source[i].Clone();}
            OpenRows(canvas,copy,0,144);
        }
        // 1FD9:6A9C MENU0C retains four source strings but passes BL3.
        // AF46 callbacks are65AB/6710/6A94, never a fabricated fourth option.
        public void OpenRow3Rows(byte[] canvas,byte[][] source){
            if(source==null||source.Length!=4)throw new ArgumentException("Four retained MENU0C strings required");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            var copy=new byte[3][];for(int i=0;i<3;i++){if(source[i]==null)throw new ArgumentException("Null MENU0C row");copy[i]=(byte[])source[i].Clone();}
            OpenRows(canvas,copy,0,144);
        }
        // 2E09:0731 direct44C4 at AX41/DX30, BL2; distinct original origin.
        public void OpenBlackjackRows(byte[] canvas,byte[][] source){
            if(source==null||source.Length!=2)throw new ArgumentException("Two blackjack rows");
            Canvas(canvas);if(IsOpen)throw new InvalidOperationException("Menu underlay already owned");
            OpenRows(canvas,source,0,88,520);
        }
        void OpenRows(byte[] canvas,byte[][] source,int disabledMask,int t,int left=480)
        {
            frameLeft=left;int max=0;
            foreach(byte[] row in source)
            {
                max=Math.Max(max,row.Length);
                for(int i=0;i<row.Length;i++)
                {if(row[i]==32)continue;if(row[i]<129 || i+1>=row.Length)throw new NotSupportedException("Unclosed menu ASCII/control");glyph(row[i]*256+row[++i]);}
            }
            int w=(max+4)*8,h=24*(source.Length+1);
            if(frameLeft+w+8>640 || t+h+4>440)throw new NotSupportedException("Source menu outside viewport");
            var before=new byte[(w+8)*(h+4)];for(int y=0;y<h+4;y++)Array.Copy(canvas,(t+y)*640+frameLeft,before,y*(w+8),w+8);
            byte[] c=(byte[])canvas.Clone();
            Tile(c,0x2c20,frameLeft,t,1,8);Tile(c,0x2ca0,frameLeft+8,t,max+2,8);Tile(c,0x2c40,frameLeft+w-8,t,1,8);
            Tile(c,0x2cc0,frameLeft,t+8,1,h-16);Tile(c,0x2ce0,frameLeft+w-8,t+8,1,h-16);
            for(int y=t+8;y<t+h-8;y++)for(int x=frameLeft+8;x<frameLeft+w-8;x++)c[y*640+x]=7;
            Tile(c,0x2c60,frameLeft,t+h-8,1,8);Tile(c,0x2d00,frameLeft+8,t+h-8,max+2,8);Tile(c,0x2c80,frameLeft+w-8,t+h-8,1,8);
            for(int y=t+4;y<t+h+4;y++)for(int x=frameLeft+w;x<frameLeft+w+8;x++)c[y*640+x]=(byte)((((y%2==0?0xaf:0x5f)>>(7-x%8))&1)*15);
            for(int y=t+h;y<t+h+4;y++)for(int x=frameLeft;x<frameLeft+w;x++)c[y*640+x]=(byte)((((x<frameLeft+8?(y%2==0?0xfa:0xf5):(y%2==0?0xaa:0x55))>>(7-x%8))&1)*15);
            for(int j=0;j<source.Length;j++)
            {
                byte[] row=source[j];int textLeft=frameLeft+16+8*((max-row.Length)/2),top=t+16+24*j;
                for(int i=0;i<row.Length;i++)
                {
                    if(row[i]==32)continue;int offset=i;byte[] g=glyph(row[i]*256+row[++i]);
                    for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(top+y)*640+textLeft+offset*8+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)==0?7:0);
                }
                // 6A67 -> 063E/0572 AH04 becomes mode00: low planes OR mask,
                // high plane AND ~mask. Set mask pixels to7, NOT XOR/checker text.
                if((disabledMask&(1<<j))!=0)for(int y=0;y<16;y++)for(int x=0;x<8*max;x++)
                    if(((ui[0x280+y]>>(7-x%8))&1)!=0)c[(top+y)*640+frameLeft+16+x]=7;
            }
            frameTop=t;rows=source;longest=max;width=w;height=h;DisabledMask=disabledMask;Selection=0;saved=before;
            Xor(c,0);Array.Copy(c,canvas,c.Length);
        }
        void Xor(byte[] c,int row)
        {for(int y=frameTop+16+24*row;y<frameTop+32+24*row;y++)for(int x=frameLeft+8;x<frameLeft+8+8*(longest+2);x++)c[y*640+x]^=7;}
        public bool Key(byte[] c,int key,out int result)
        {
            Canvas(c);result=-1;if(!IsOpen||Closing)return false;
            if(key==27 || key==48){Close(c);result=255;return true;}
            if(key==13){if((DisabledMask&(1<<Selection))!=0)return false;result=Selection;Close(c);return true;}
            int next=Selection;
            if(key==30 || key==56)next=(Selection+rows.Length-1)%rows.Length;
            else if(key==31 || key==50)next=(Selection+1)%rows.Length;
            else if(key!=28 && key!=29 && key!=52 && key!=54)return false;
            Xor(c,Selection);Selection=next;Xor(c,Selection);return true;
        }
        // Modern pointer adapter over the existing original selection rectangles.
        // Not a claim about the DOS mouse driver or input-poll timing.
        public bool Click(byte[] c,int x,int y,out int result)
        {
            Canvas(c);result=-1;
            if(!IsOpen || Closing || x<frameLeft+8 || x>=frameLeft+8+8*(longest+2) || y<frameTop+16)return false;
            int row=(y-frameTop-16)/24;
            if(row>=rows.Length || (y-frameTop-16)%24>=16)return false;
            if(row!=Selection){Xor(c,Selection);Selection=row;Xor(c,Selection);}
            // A disabled row may be selected, but must never submit its callback.
            if((DisabledMask&(1<<row))!=0)return true;
            result=row;Close(c);return true;
        }
        public void Close(byte[] c)
        {
            Canvas(c);if(!IsOpen)throw new InvalidOperationException("No menu underlay");
            // 442D removes its selection before44C4 invokes796D. Retain
            // the actual snapshot until caller completes the final F1 wait.
            if(deferClose){Xor(c,Selection);Closing=true;return;}
            for(int y=0;y<height+4;y++)Array.Copy(saved,y*(width+8),c,(frameTop+y)*640+frameLeft,width+8);
            saved=null;Selection=0;DisabledMask=0;Closing=false;
        }
    }
}
