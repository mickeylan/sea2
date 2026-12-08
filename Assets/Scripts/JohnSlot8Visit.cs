using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // Original MENU0 /1FD9:9511 and four authenticated DS:B0D4 callbacks.
    // Direct numeric-key compatibility slice; no calculator operators/drag.
    public sealed class JohnSlot8Visit
    {
        public enum Phase { Menu, MenuRestore, Wait, Quantity, QuantityRestore, PanelRestore, Finished }
        readonly byte[] state,ui,face31;
        readonly Dictionary<int,byte[]> messages=new Dictionary<int,byte[]>(),glyphs=new Dictionary<int,byte[]>();
        readonly byte[][] rows;
        readonly JohnFacility1MenuScreen menu;
        readonly JohnPostedQuoteScreen text;
        readonly JohnQuantityScreen keypad;
        readonly Func<byte,byte[]> ascii;
        readonly JohnDriverIrqClock clock;
        readonly Func<int,int> random;
        readonly Queue<Action<byte[]>> steps=new Queue<Action<byte[]>>();
        JohnWindowRestore restore;JohnWaitIndicator indicator;JohnQuantityInput input;
        byte[] quantityBefore,panelBefore;int operation,pendingRow,amount,maximum;
        int sliderX=-1,sliderY=-1;
        public bool PointerCaptured {get;private set;}
        public Phase Stage {get;private set;}
        public int Message {get;private set;}
        public int Selection {get{return Stage==Phase.Menu?menu.Selection:-1;}}
        public int Value {get{return input==null?0:input.Value;}}
        public int Maximum {get{return maximum;}}
        public int RestoreWaits {get{return restore==null?0:restore.Waits;}}
        public bool Restoring {get{return Stage==Phase.MenuRestore||Stage==Phase.QuantityRestore||Stage==Phase.PanelRestore;}}
        public byte[] State(){return (byte[])state.Clone();}
        public JohnSlot8Visit(byte[] ds,byte[] canvas,Func<string,byte[]> load,Func<byte,byte[]> font,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||font==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Slot8 owners");
            if((ds[0xde6]|ds[0xde7])==0)throw new NotSupportedException("Slot8 DE6=0 greeting names not packed");
            state=(byte[])ds.Clone();ascii=font;clock=sharedClock;random=sharedRandom;
            byte[] bank=load("john-slot8-resources.bytes");Hash(bank,"65c3ead432e3cb46f63ff6dd6fa37225c1c7f9ab6151b1c2857829cbbf06e031");
            byte[] menuRaw=null;
            using(var r=new BinaryReader(new MemoryStream(bank,false))){if(Encoding.ASCII.GetString(r.ReadBytes(8))!="S2SLT8R1"||r.ReadUInt16()!=24)throw new InvalidDataException("Slot8 resource header");for(int i=0;i<24;i++){int kind=r.ReadByte(),id=r.ReadUInt16(),n=r.ReadUInt16();byte[] raw=r.ReadBytes(n);if(raw.Length!=n||n==0||n>=256)throw new InvalidDataException("Slot8 text bounds");if(kind==0)messages.Add(id,raw);else if(kind==1&&id==0)menuRaw=raw;else throw new InvalidDataException("Slot8 record kind");}if(r.ReadUInt16()!=69)throw new InvalidDataException("Slot8 PAT count");for(int i=0;i<69;i++){int code=r.ReadUInt16();byte[] g=r.ReadBytes(28);if(g.Length!=28)throw new EndOfStreamException();glyphs.Add(code,g);}if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Slot8 resource tail");}
            if(menuRaw==null||menuRaw[0]!=6||menuRaw[1]!=4)throw new InvalidDataException("Original MENU0 header");
            var list=new List<byte[]>();int start=2;for(int i=2;i<menuRaw.Length;i++)if(menuRaw[i]==0){var row=new byte[i-start];Array.Copy(menuRaw,start,row,0,row.Length);list.Add(row);start=i+1;}if(list.Count!=4||start!=menuRaw.Length)throw new InvalidDataException("Original MENU0 four rows");rows=list.ToArray();
            ui=load("john-dialogue-ui.bytes");text=new JohnPostedQuoteScreen(ui);menu=new JohnFacility1MenuScreen(ui,delegate(int id){return rows;},Glyph);keypad=new JohnQuantityScreen(load("john-quantity-screen.bytes"));
            // Existing local source portrait31, not a new KAO extraction or substitute.
            byte[] local=load("john-slot7-ui.bytes");Hash(local,"f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9");face31=new byte[5120];Array.Copy(local,56+136*112+2*5120,face31,0,5120);
            // Preflight all referenced nonnumeric glyphs and ASCII used by %ld/%%.
            foreach(var p in messages)Format(p.Key,0);foreach(byte ch in Encoding.ASCII.GetBytes("0123456789-%")){byte[] g=ascii(ch);if(g==null||g.Length!=8)throw new NotSupportedException("Slot8 ASCII "+ch);}
            //9511 first selector precedes any callback-return B6E0 repaint.
            menu.OpenSlot8Rows(canvas,rows);Stage=Phase.Menu;
        }
        static void Hash(byte[] b,string expected){using(var h=SHA256.Create())if(b==null||BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Slot8 resource identity");}
        byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Slot8 missing PAT");return (byte[])g.Clone();}
        byte[] Format(int message,int number)
        {
            var result=new List<byte>();byte[] raw=messages[message];
            for(int i=0;i<raw.Length;i++){byte b=raw[i];if(b>=128){if(i+1==raw.Length)throw new InvalidDataException("Slot8 PAT pair");Glyph(b*256+raw[i+1]);result.Add(b);result.Add(raw[++i]);}else if(b==37){if(i+1<raw.Length&&raw[i+1]==37){result.Add(37);i++;}else if(i+2<raw.Length&&raw[i+1]==108&&raw[i+2]==100){result.AddRange(Encoding.ASCII.GetBytes(number.ToString(System.Globalization.CultureInfo.InvariantCulture)));i+=2;}else throw new NotSupportedException("Slot8 printf format");}else result.Add(b);}
            return result.ToArray();
        }
        int Word(int at){return state[at]|state[at+1]<<8;}
        int Money {get{return unchecked((int)((uint)Word(0x12ae)|((uint)Word(0x12b0)<<16)));}}
        int Balance {get{return unchecked((short)Word(0x12b2)*100+state[0x12b4]);}}
        void PutWord(int at,int n){state[at]=(byte)n;state[at+1]=(byte)(n>>8);}
        void PutMoney(int n){PutWord(0x12ae,n);PutWord(0x12b0,n>>16);}
        void PutBalance(int n,int mode)
        {
            int q=n/100;
            //93DD negative-balance adjustment;94CB subtracts1 for any remaining
            // debt, including exact multiples100. Preserve source asymmetry.
            if(mode==2&&n<0)q--;if(mode==3&&n!=0)q--;
            PutWord(0x12b2,q);state[0x12b4]=unchecked((byte)(n-100*q));
        }
        void Lower(byte[] c){for(int y=0;y<256;y++)for(int x=0;x<384;x++){int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;c[(176+y)*640+96+x]=(byte)((ui[at]>>(7-x%8))&1);}}
        void OpenMenu(byte[] c){Lower(c);menu.OpenSlot8Rows(c,rows);Stage=Phase.Menu;}
        void PrintWait(byte[] c,int message,int number)
        {text.DrawPortText(c,Format(message,number),Glyph,24,ascii);Message=message;var cursor=text.LastPortCursor;indicator=new JohnWaitIndicator(ui,c,32,56,cursor.XByte,cursor.Y,clock);Stage=Phase.Wait;}
        void QueueWait(int message,int number){steps.Enqueue(delegate(byte[] c){PrintWait(c,message,number);});}
        void Next(byte[] c){if(steps.Count!=0)steps.Dequeue()(c);else OpenMenu(c);}
        void Quantity(byte[] c,int max)
        {
            if(max<0||max>99999999)throw new NotSupportedException("Slot8 direct numeric range above99999999 not covered");maximum=max;input=new JohnQuantityInput(max,true);quantityBefore=(byte[])c.Clone();keypad.Draw(c,input,delegate(int ch){return ascii((byte)ch);});Stage=Phase.Quantity;
        }
        void QueueQuantity(int prompt,int max){steps.Enqueue(delegate(byte[] c){text.DrawPortText(c,Format(prompt,max),Glyph,24,ascii);Message=prompt;Quantity(c,max);});}
        void Dispatch(byte[] c,int row)
        {
            if(row==255){steps.Enqueue(delegate(byte[] next){Lower(next);PrintWait(next,0xa4,0);});steps.Enqueue(delegate(byte[] next){Stage=Phase.Finished;});Next(c);return;}
            operation=row;int b=Balance,m=Money;
            if(row==0)
            {
                if(m<=1000){RefusalPanel(c);return;}
                if(unchecked((short)Word(0x12b2))>=10000){QueueWait(0x65,0);Next(c);return;}
                if(unchecked((short)Word(0x12b2))<0){QueueWait(0x66,0);Next(c);return;}
                QueueWait(b!=0?0x67:0x68,b);QueueQuantity(0x69,Math.Min(1000000-b,m));Next(c);return;
            }
            if(row==1)
            {
                if(b<=0){QueueWait(0x68,0);Next(c);return;}
                if(m>599999900){QueueWait(0x6b,0);Next(c);return;}
                QueueWait(0x67,b);QueueQuantity(0x6c,b);Next(c);return;
            }
            if(row==2)
            {
                if(b>0){QueueWait(0x6f,0);Next(c);return;}
                int actor=state[0x12b5];if(actor>=120)throw new NotSupportedException("Slot8 player record");int rank=state[0x125a+14*actor+13];
                short threshold=unchecked((short)(-100*rank*rank-10));
                if(threshold>=unchecked((short)Word(0x12b2))){QueueWait(0x71,0);Next(c);return;}
                if(m>=1000000)QueueWait(0x70,0); // source continues after this wait
                int limit=unchecked(rank*rank*10000+b+1000);QueueWait(0x72,limit);QueueQuantity(0x73,limit);Next(c);return;
            }
            if(b>=0){QueueWait(0x76,0);Next(c);return;}
            QueueWait(0x95,-b);QueueQuantity(0x77,Math.Min(-b,m));Next(c);
        }
        void FinishAmount(byte[] c)
        {
            if(amount==0){OpenMenu(c);return;}
            int b=Balance,m=Money;
            if(operation==1&&unchecked(m+amount)>600000000){QueueWait(0x6d,0);Next(c);return;}
            if(operation==0){QueueWait(0x6a,amount);QueueWait(0x67,unchecked(b+amount));}
            else if(operation==1){QueueWait(0x6e,amount);QueueWait(0x67,unchecked(b-amount));}
            else {QueueWait(operation==2?0x74:0x78,amount);QueueWait(0x75,0);}
            steps.Enqueue(delegate(byte[] next){int delta=operation==0||operation==3?amount:-amount;PutMoney(unchecked(m-delta));PutBalance(unchecked(b+delta),operation);OpenMenu(next);});Next(c);
        }
        void Tile(byte[] c,int at,int x,int y,int w,int h){for(int yy=0;yy<h;yy++)for(int xx=0;xx<8*w;xx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;c[(y+yy)*640+x+xx]=(byte)color;}}
        void RefusalPanel(byte[] c)
        {
            //9010 scans the30crew slots in each job preference4,3,5,2,6;
            // selected fallback is last nonFF actor, not default actor69.
            int selected=255;bool found=false;foreach(int job in new[]{4,3,5,2,6}){for(int i=0;i<30;i++){int actor=state[0x2e1b+i];if(actor==255)continue;selected=actor;if(actor>=120)throw new NotSupportedException("Slot8 crew actor domain");if(state[0x12b6+50*actor+0x2e]==job){found=true;break;}}if(found)break;}
            if(selected!=69||Word(0x12b6+50*69+0x1a)!=31)throw new NotSupportedException("Slot8 refusal only existing local actor69/face31 recovered");
            panelBefore=(byte[])c.Clone();Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);for(int y=0;y<80;y++)Array.Copy(face31,64*y,c,(248+y)*640+176,64);
            var cursor=new JohnPostedQuoteCursor(Format(0x64,0),24,31,56,31,208);foreach(var cell in cursor.Cells){if(cell.WidthBytes!=2)throw new NotSupportedException("Slot8 refusal control");byte[] g=Glyph(cell.Code);for(int y=0;y<14;y++)for(int x=0;x<16;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((g[2*y+x/8]>>(7-x%8))&1)!=0?0:7);}
            Message=0x64;indicator=new JohnWaitIndicator(ui,c,31,56,cursor.XByte,cursor.Y,clock);Stage=Phase.Wait;steps.Enqueue(delegate(byte[] next){StartRestore(next,panelBefore,160,232,312,144,Phase.PanelRestore);});
        }
        void StartRestore(byte[] c,byte[] target,int x,int y,int w,int h,Phase phase)
        {restore=new JohnWindowRestore(target,x,y,w,h,(state[0xca4]&1)!=0,clock);Stage=phase;if(restore.Finished){for(int yy=0;yy<h;yy++)Array.Copy(target,(y+yy)*640+x,c,(y+yy)*640+x,w);CompleteRestore(c);} }
        void CompleteRestore(byte[] c){Phase p=Stage;restore=null;if(p==Phase.MenuRestore){menu.CompleteDeferredClose(c);Dispatch(c,pendingRow);}else if(p==Phase.QuantityRestore)FinishAmount(c);else OpenMenu(c);}
        public bool Poll(byte[] c,long now)
        {if(Restoring){bool changed=restore.Poll(c,now);if(restore.Finished){CompleteRestore(c);return true;}return changed;}return indicator!=null&&indicator.Poll(c,now);}
        public bool Key(byte[] c,int key)
        {
            if(Restoring||Stage==Phase.Finished||PointerCaptured)return false;
            if(Stage==Phase.Menu){random(100);int row;if(!menu.KeyDeferred(c,key,out row))return false;if(row>=0){pendingRow=row;StartRestore(c,menu.RestoreTarget(c),480,144,menu.RestoreWidth,menu.RestoreHeight,Phase.MenuRestore);}return true;}
            if(Stage==Phase.Quantity){if(!input.Key(key))return false;keypad.Draw(c,input,delegate(int ch){return ascii((byte)ch);});if(input.Confirmed){amount=input.Value;StartRestore(c,quantityBefore,504,288,136,152,Phase.QuantityRestore);}return true;}
            if(key!=13&&key!=27&&key!=48&&key!=32)return false;indicator.Complete(c);indicator=null;Next(c);return true;
        }
        //527A initial strip half-open;5597 held inner loop admits right
        // endpoint and ignores Y. Release exits before sampling coordinates.
        public bool Pointer(byte[] c,int x,int y,bool held)
        {
            if(!PointerCaptured||Stage!=Phase.Quantity)return false;
            if(!held){PointerCaptured=false;return true;}
            if(x<525||x>625||(x==sliderX&&y==sliderY))return true;
            sliderX=x;sliderY=y;input.SliderOffset(x-525);
            keypad.Draw(c,input,delegate(int ch){return ascii((byte)ch);});return true;
        }
        public bool Click(byte[] c,int x,int y)
        {if(PointerCaptured)return false;if(Stage==Phase.Quantity&&x>=525&&x<625&&y>=296&&y<304){PointerCaptured=true;sliderX=sliderY=-1;return Pointer(c,x,y,true);}if(Stage==Phase.Menu){random(100);int row;if(!menu.ClickDeferred(c,x,y,out row))return false;if(row>=0){pendingRow=row;StartRestore(c,menu.RestoreTarget(c),480,144,menu.RestoreWidth,menu.RestoreHeight,Phase.MenuRestore);}return true;}if(Stage==Phase.Quantity){int key=JohnQuantityScreen.Hit(x,y);return key>=0&&Key(c,key);}return false;}
    }
}
