using System;
namespace Sea2.Prototype
{
    // MENU0F row2 6186: original13(no ACK),592A, numeric796D, payment,6009.
    public sealed class JohnDrinkVisit
    {
        public enum Phase { Quantity,Restore,Event,Finished }
        public Phase Stage {get;private set;}
        public bool Busy {get{return Stage==Phase.Restore||(events!=null&&events.Busy);}}
        public int Value {get{return number.Value;}}
        public int Maximum {get{return number.Maximum;}}
        public int Purchased {get;private set;}
        public JohnWindowRestore NumericRestore {get;private set;}
        public JohnDrinkEventVisit EventOwner {get{return events;}}
        readonly byte[] state,ui;readonly byte price;readonly ushort portScale;
        readonly JohnQuantityScreen keypad;readonly JohnQuantityInput number;readonly Func<byte,byte[]> font;
        readonly JohnDrinkDialogue dialogue;readonly JohnDrinkPages pages;readonly JohnDriverIrqClock clock;readonly Func<int,int> random;
        byte[] quantityBefore;JohnDrinkEventVisit events;
        int W(int at){return state[at]|state[at+1]<<8;}
        void Put(int at,int v){state[at]=(byte)v;state[at+1]=(byte)(v>>8);}
        public byte[] State(){byte[] s=(byte[])state.Clone();if(events!=null)s[0xd62]=events.State()[0xd62];return s;}
        public JohnDrinkVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,Func<byte,byte[]> ascii,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom,Func<int,byte[]> additionalPat=null)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||ascii==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Drink visit owners");
            state=(byte[])ds.Clone();font=ascii;clock=sharedClock;random=sharedRandom;ui=load("john-dialogue-ui.bytes");
            var text=new JohnDrinkResources(load("john-drink-resources.bytes"));var dynamicPat=new JohnDrinkDynamicPat(load("john-drink-dynamic-pat.bytes"));var goods=new JohnDrinkGoodsNames(load("john-drink-goods-names.bytes"));
            Func<int,byte[]> glyph=delegate(int code){try{return text.Glyph(code);}catch(NotSupportedException){try{return dynamicPat.Glyph(code);}catch(NotSupportedException){try{return goods.Glyph(code);}catch(NotSupportedException){if(additionalPat==null)throw;return additionalPat(code);}}}};
            pages=new JohnDrinkPages(text,goods.Name);dialogue=new JohnDrinkDialogue(ui,new JohnGeneratedPortraits(load("john-generated-portraits.bytes")),text,font,glyph);
            JohnDrinkEventVisit.Preflight(state,canvas,dialogue,pages);
            int details=W(0xc2dc);if(details!=0x6a80||state[details+36]!=0)throw new NotSupportedException("Drink actual port0/region0 pointer required");
            byte[] pp=text.SourceData(0x7be);if(pp.Length!=1)throw new ArgumentException("Drink price source");price=pp[0];portScale=(ushort)W(details);
            if(portScale==0)throw new NotSupportedException("Drink scale DIV zero before UI");
            int money=unchecked((int)((uint)W(0x12ae)|((uint)W(0x12b0)<<16)));int max=JohnFacility1Quantity.Maximum(money,price);
            if(money<0||(long)max*price>money)throw new NotSupportedException("Drink abnormal signed-payment domain before UI");
            keypad=new JohnQuantityScreen(load("john-quantity-screen.bytes"));number=new JohnQuantityInput(max,true);
            // Original8F03 ordinary upper frame, no490B before numeric.
            byte[] ptr=text.SourceData(0x7a2);int name=ptr[0]|ptr[1]<<8;byte[] prompt=pages.Format(0x13,text.SourceString(name),(int)price);
            byte[] c=(byte[])canvas.Clone();var upper=new JohnPostedQuoteScreen(ui);upper.DrawPortText(c,prompt,glyph,24,font);
            quantityBefore=(byte[])c.Clone();keypad.Draw(c,number,delegate(int k){return font((byte)k);});Stage=Phase.Quantity;Array.Copy(c,canvas,c.Length);
        }
        void Returned(byte[] c)
        {
            if(number.Value==0){Stage=Phase.Finished;return;}
            Purchased=number.Value;ushort scale=JohnFacility1Quantity.Scale((ushort)Purchased,portScale);
            state[0xaee8]=JohnFacility1Quantity.EntryFactor(state[0xaee8],scale,state[W(0xc2ce)+34]);
            short cost=JohnFacility1Quantity.Cost((ushort)Purchased,price);uint money=(uint)W(0x12ae)|((uint)W(0x12b0)<<16);money=unchecked(money-(uint)(int)cost);Put(0x12ae,(int)money);Put(0x12b0,(int)(money>>16));
            events=new JohnDrinkEventVisit(state,c,scale,ui,dialogue,pages,clock,random);Stage=Phase.Event;
        }
        public bool Key(byte[] canvas,int key)
        {
            if(Stage==Phase.Event){bool used=events.Key(canvas,key);if(events.Stage==JohnDrinkEventVisit.Phase.Finished)Stage=Phase.Finished;return used;}
            if(Stage!=Phase.Quantity||!number.Key(key))return false;
            keypad.Draw(canvas,number,delegate(int k){return font((byte)k);});if(number.Confirmed){NumericRestore=new JohnWindowRestore(quantityBefore,504,288,136,152,(state[0xca4]&1)!=0,clock);Stage=Phase.Restore;}return true;
        }
        public bool Poll(byte[] canvas,long now)
        {
            if(Stage==Phase.Event){bool changed=events.Poll(canvas,now);if(events.Stage==JohnDrinkEventVisit.Phase.Finished)Stage=Phase.Finished;return changed;}
            if(Stage!=Phase.Restore)return false;bool update=NumericRestore.Poll(canvas,now);if(NumericRestore.Finished){Returned(canvas);return true;}return update;
        }
        public bool Click(byte[] canvas,int x,int y){if(Stage!=Phase.Quantity)return false;int key=JohnQuantityScreen.Hit(x,y);return key>=0&&Key(canvas,key);}
    }
}
