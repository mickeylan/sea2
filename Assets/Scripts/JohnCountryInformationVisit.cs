using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // MENU1 row1 / MAIN1FD9:D321. Real modal drawing and retained payment.
    // The city host owns publication, persistent money refresh and outer polls.
    public sealed class JohnCountryInformationVisit
    {
        public enum Phase { Countries, Confirmation, RefusalWait, InformationWait, LocationWait, Finished, SelectorRestore, ConfirmationRestore }
        readonly JohnCountryInformationResources source;
        readonly JohnPostedQuoteScreen text;
        readonly JohnCountryInformationScreen information;
        readonly JohnFacility1MenuScreen menu;
        readonly JohnPriceChoice choice;
        readonly Func<byte,byte[]> ascii;
        readonly JohnDriverIrqClock driverClock;
        readonly byte[] primitives;
        JohnWaitIndicator waitIndicator;
        public int WaitToggles {get{return waitIndicator==null?0:waitIndicator.Toggles;}}
        JohnWindowRestore selectorRestore,confirmationRestore;
        JohnPriceChoice.Result pendingApproval;
        public int ConfirmationRestoreWaits {get{return confirmationRestore==null?0:confirmationRestore.Waits;}}
        int pendingCountry,selectorWidth;
        public int SelectorRestoreWaits {get{return selectorRestore==null?0:selectorRestore.Waits;}}
        public bool PollWait(byte[] c,long now)
        {
            if(Stage==Phase.SelectorRestore)
            {
                bool changed=selectorRestore.Poll(c,now);
                if(selectorRestore.Finished){Choose(c,pendingCountry);return true;}
                return changed;
            }
            if(Stage==Phase.ConfirmationRestore)
            {
                bool changed=confirmationRestore.Poll(c,now);
                if(confirmationRestore.Finished){CompleteConfirmation(c,pendingApproval);return true;}
                return changed;
            }
            return waitIndicator!=null&&waitIndicator.Poll(c,now);
        }
        readonly byte[] state,before,picture;
        byte[] location;int selected;
        public Phase Stage { get; private set; }
        public int Message { get; private set; }
        public bool Paid { get; private set; }
        public int Selection { get { return Stage==Phase.Countries?menu.Selection:choice.Selection; } }
        public byte[] State(){return (byte[])state.Clone();}
        public JohnCountryInformationVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,Func<byte,byte[]> asciiProvider,JohnDriverIrqClock sharedClock)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||asciiProvider==null)throw new ArgumentException("Country service owners");
            if(sharedClock==null||sharedClock.Busy)throw new InvalidOperationException("Country490B requires available shared driver F1");driverClock=sharedClock;
            state=(byte[])ds.Clone();before=(byte[])canvas.Clone();ascii=asciiProvider;
            source=new JohnCountryInformationResources(load("john-country-information.bytes"));source.LoadInformationPorts(load("john-country-information-ports.bytes"));
            byte[] ui=load("john-dialogue-ui.bytes");primitives=(byte[])ui.Clone();text=new JohnPostedQuoteScreen(ui);information=new JohnCountryInformationScreen(source);
            menu=new JohnFacility1MenuScreen(ui,delegate(int id){throw new InvalidOperationException("Country pointers, not MENU.DAT");},source.Glyph);
            choice=new JohnPriceChoice(load("john-price-choice.bytes"));
            byte[] grid=load("john-goods-grid.bytes");using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(grid)).Replace("-","").ToLowerInvariant()!="34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50")throw new InvalidDataException("B6BC GRAPH22 identity");
            using(var r=new BinaryReader(new MemoryStream(grid,false))){r.ReadBytes(8);picture=r.ReadBytes(368*152);}
            // B5CE->8894->869F supplies inherited line step24 before this callback.
            byte[][] countryRows=source.CountryRows();int longest=0;foreach(byte[] row in countryRows)longest=Math.Max(longest,row.Length);
            selectorWidth=(longest+4)*8+8;
            Print(canvas,0xa2,source.Message(0xa2));menu.OpenCountryRows(canvas,countryRows);Stage=Phase.Countries;
        }
        void Print(byte[] c,int message,byte[] raw){text.DrawPortText(c,raw,source.Glyph,24,ascii);Message=message;}
        void BeginWait(byte[] c){var cursor=text.LastPortCursor;waitIndicator=new JohnWaitIndicator(primitives,c,32,56,cursor.XByte,cursor.Y,driverClock);}
        void Finish(byte[] c)
        {
            // D40E returns to D471:B6E0->B5F6, not796D/full-canvas rollback.
            // Retain latest8F03 upper message; repaint only physical lower map.
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){
                int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;
                c[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);
            }
            Stage=Phase.Finished;
        }
        void AbortBeforePayment(byte[] c){Array.Copy(before,c,c.Length);Stage=Phase.Finished;}
        bool CloseSelector(byte[] c,byte[] visible,int row)
        {
            if(row<0)return true;
            // FEA44C4 calls796D BEFORE returning the selected row to D321.
            // 7849 snapshot includes the eight-pixel shadow and four bottom rows:
            // six rows =>24*(6+1)+4=172, physically x480/y144.
            if((state[0xca4]&1)==0)return Choose(c,row);
            selectorRestore=new JohnWindowRestore(c,480,144,selectorWidth,172,true,driverClock);
            pendingCountry=row;Array.Copy(visible,c,c.Length);Stage=Phase.SelectorRestore;return true;
        }
        bool Choose(byte[] c,int row)
        {
            if(row<0)return true;if(row==255){Finish(c);return true;}
            selected=row;int at=0x117a+32*row;state[0xbb3a]=(byte)at;state[0xbb3b]=(byte)(at>>8);
            Print(c,0x56,source.Message(0x56));var cursor=text.LastPortCursor;
            choice.Open(c,639,399,32,56,cursor.XByte,cursor.Y);Stage=Phase.Confirmation;return true;
        }
        void Approve(byte[] c)
        {
            int high=unchecked((short)(state[0x12b0]|state[0x12b1]<<8)),low=state[0x12ae]|state[0x12af]<<8;
            if(high<0||(high==0&&low<100)){Print(c,0xa3,source.Message(0xa3));BeginWait(c);Stage=Phase.RefusalWait;return;}
            int at=0x117a+32*selected,leader=state[at+2],message=leader<7?0x58:0x355;
            // Validate all future text/glyphs before the SUB/SBB publication.
            // Country+4 is a location port, NOT the different +10 capital gate.
            location=source.FormatMessage(0x59,source.InformationPort(state[at+4]));
            byte[] report=leader<7?source.FormatMessage(message,source.Country(selected),source.ReportCountry(leader)):source.FormatMessage(message,source.Country(selected));
            byte[] next=(byte[])c.Clone();for(int y=0;y<152;y++)Array.Copy(picture,368*y,next,(176+y)*640+104,368);
            information.Draw(next,state,selected,ascii);Print(next,message,report);var reportCursor=text.LastPortCursor;
            byte[] check=(byte[])next.Clone();text.DrawPortText(check,location,source.Glyph,24,ascii);
            waitIndicator=new JohnWaitIndicator(primitives,next,32,56,reportCursor.XByte,reportCursor.Y,driverClock);
            uint money=(uint)(ushort)low|((uint)(ushort)high<<16);money=unchecked(money-100);
            for(int i=0;i<4;i++)state[0x12ae+i]=(byte)(money>>(8*i));
            Paid=true;Array.Copy(next,c,c.Length);Stage=Phase.InformationWait;
        }
        void CompleteConfirmation(byte[] c,JohnPriceChoice.Result outcome)
        {
            if(outcome==JohnPriceChoice.Result.PostedPriceYes){try{Approve(c);}catch{if(!Paid)AbortBeforePayment(c);throw;}}
            else if(outcome==JohnPriceChoice.Result.HagglingPending){Print(c,0x57,source.Message(0x57));BeginWait(c);Stage=Phase.RefusalWait;}
        }
        public bool Key(byte[] c,int key)
        {
            if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");
            if(Stage==Phase.Finished)return false;
            if(Stage==Phase.SelectorRestore||Stage==Phase.ConfirmationRestore)return false;
            if(Stage==Phase.Countries){byte[] visible=(byte[])c.Clone();int row;if(!menu.Key(c,key,out row))return false;return CloseSelector(c,visible,row);}
            if(Stage==Phase.Confirmation)
            {
                byte[] visible=(byte[])c.Clone();if(!choice.Key(c,key))return false;
                if(choice.Outcome==JohnPriceChoice.Result.Waiting)return true;
                if((state[0xca4]&1)==0){CompleteConfirmation(c,choice.Outcome);return true;}
                // FEA48F3 restores the GRAPH0 snapshot BEFORE returning approval.
                confirmationRestore=new JohnWindowRestore(c,(choice.X/8)*8,choice.LogicalY+40,144,56,true,driverClock);
                pendingApproval=choice.Outcome;Array.Copy(visible,c,c.Length);Stage=Phase.ConfirmationRestore;
                return true;
            }
            // 490B ->5A1B(4)->59D7 filters Enter/Esc/0; AX!=0 at
            // the outer wait is NOT permission to accept every raw key.
            // Space is the user's explicit Enter compatibility adapter.
            if(key!=13&&key!=27&&key!=48&&key!=32)return false;
            waitIndicator.Complete(c);waitIndicator=null;
            if(Stage==Phase.InformationWait){Print(c,0x59,location);BeginWait(c);Stage=Phase.LocationWait;}
            else Finish(c);
            return true;
        }
        public bool Click(byte[] c,int x,int y)
        {
            // Modern country pointer adapter only. Never forward a click through
            // a confirmation or wait to the underlying facility MENU1.
            if(Stage!=Phase.Countries)return false;byte[] visible=(byte[])c.Clone();int row;if(!menu.Click(c,x,y,out row))return false;return CloseSelector(c,visible,row);
        }
    }
}
