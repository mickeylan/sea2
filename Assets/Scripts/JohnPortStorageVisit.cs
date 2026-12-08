using System;
using System.Collections.Generic;
using System.Globalization;
namespace Sea2.Prototype
{
    // Bounded source871B visit: no active/stored S10 records anywhere. This is
    // an explicit implementation limit, NOT an invented original menu gate.
    // Snapshot storage projects indexed pixels; no DOS heap/536 parity claim.
    public sealed class JohnPortStorageVisit
    {
        public enum Phase { Palette, Menu, RefusalWait, RestoreMenu, RestorePanel, ReturnBlack, RedrawFacility, ReturnCity, Finished }
        public Phase Stage {get;private set;}
        byte[] state;
        readonly JohnPortPaletteState palettes;
        readonly JohnDriverIrqClock clock;
        readonly JohnPaletteTransition transition;
        JohnPaletteTransition returnTransition;
        JohnWindowRestore menuRestore;
        readonly byte[] primitives;
        JohnWaitIndicator waitIndicator;
        int pendingRow;
        public int MenuRestoreWaits {get;private set;}
        readonly JohnPortStorageScreen screen;
        readonly JohnPostedQuoteScreen text;
        readonly JohnFacility1MenuScreen menu;
        readonly JohnNativePortResources resources;
        readonly Func<byte,byte[]> ascii;
        int capacity;
        public int ChangedPasses {get{return transition.ChangedPasses;}}
        public int CompletedPaletteWaits {get{return transition.WaitsCompleted;}}
        public int RestoreWaits {get{return screen.RestoreWaits;}}
        public int Selection {get{return menu.Selection;}}
        static int W(byte[] s,int p){return s[p&65535]|s[(p+1)&65535]<<8;}
        static void P(byte[] s,int p,int n){s[p&65535]=(byte)n;s[(p+1)&65535]=(byte)(n>>8);}
        static int R(byte[] s,int i){return i<10?(W(s,0xc2d4)+0x2b+9*i)&65535:0x572a+9*i;}
        public JohnPortStorageVisit(byte[] retained,byte[] canvas,byte[] ui,JohnNativePortResources source,JohnPortPaletteState paletteSource,JohnDriverIrqClock sharedClock,Func<byte,byte[]> asciiSource)
        {
            if(retained==null||retained.Length!=65536||canvas==null||canvas.Length!=307200)throw new ArgumentException("Retained DS/canvas");
            if(source==null||paletteSource==null||sharedClock==null||asciiSource==null)throw new ArgumentNullException();
            if(retained[0xcae]!=0||retained[0xc2d6]!=0||retained[0x3ea]!=0)throw new NotSupportedException("Only normal native port0 storage entry");
            for(int i=0;i<40;i++)if((retained[(R(retained,i)+8)&65535]&0x30)==0x10)throw new NotSupportedException("Storage with active/stored ships requires original TABLE80/ship detail resource owner");
            resources=source;palettes=paletteSource;clock=sharedClock;ascii=asciiSource;primitives=(byte[])ui.Clone();
            screen=new JohnPortStorageScreen(ui,source);text=new JohnPostedQuoteScreen(ui);
            menu=new JohnFacility1MenuScreen(ui,delegate(int id){if(id!=8)throw new NotSupportedException("Storage MENU8 only");return resources.StorageMenuRows();},source.Glyph);
            // Prevalidate actually reached formatted text before palette/DS effects.
            var check=(byte[])canvas.Clone();text.DrawPortText(check,source.Message(0x115),source.Glyph,24,ascii);text.AppendPortText(check,Format(source.Message(0x116),5),source.Glyph,24,ascii);text.DrawPortText(check,source.Message(0x11b),source.Glyph,24,ascii);
            state=(byte[])retained.Clone();byte[] target=palettes.StorageTarget();Array.Copy(target,0,state,0x8c36,48);
            transition=new JohnPaletteTransition(state,target,clock);Stage=Phase.Palette;
        }
        static byte[] Format(byte[] raw,int value)
        {
            var b=new List<byte>();for(int i=0;i<raw.Length;i++)
            {
                if(raw[i]>=0x81){b.Add(raw[i]);b.Add(raw[++i]);}
                else if(raw[i]==37){if(raw[++i]!=100)throw new NotSupportedException("Only original storage %d");b.AddRange(System.Text.Encoding.ASCII.GetBytes(value.ToString(CultureInfo.InvariantCulture)));}
                else b.Add(raw[i]);
            }return b.ToArray();
        }
        void Enumerate()
        {
            P(state,0xb062,0);int crew=1;P(state,0x538,state[0x12b5]);for(int i=0;i<30;i++)if(state[0x2e1b+i]!=255){P(state,0x538+2*crew,state[0x2e1b+i]);crew++;}P(state,0xb064,Math.Min(crew,10));
            int n=0;for(int i=10;i<40;i++){int s=state[R(state,i)+8]&0x30;if(s!=0x10&&s!=0x20)P(state,0x538+2*n++,i);}
            for(int i=0;i<10;i++){int s=state[(R(state,i)+8)&65535]&0x30;if(s!=0x10&&s!=0x20)P(state,0x538+2*n++,i);}
            for(int i=0;i<5;i++)state[0xb06a+i]=255;
            P(state,0xb066,0);capacity=0;
            for(int i=10;i<40&&capacity<5;i++){int s=state[R(state,i)+8]&0x30;if(s!=0x10&&s!=0x20)state[0xb06a+capacity++]=(byte)i;}
            P(state,0xb068,capacity);
        }
        void ShowMenu(byte[] c)
        {
            Enumerate();text.DrawPortText(c,resources.Message(0x115),resources.Glyph,24,ascii);text.AppendPortText(c,Format(resources.Message(0x116),capacity),resources.Glyph,24,ascii);
            menu.Open(c,8,false,0);Stage=Phase.Menu;
        }
        public byte[] State(){return (byte[])state.Clone();}
        public bool Poll(byte[] c,long now)
        {
            if(Stage==Phase.Palette)
            {
                bool changed=transition.Poll(now);state=transition.State();
                if(transition.Finished){screen.OpenEmpty(c);ShowMenu(c);return true;}return changed;
            }
            if(Stage==Phase.RestorePanel)
            {
                bool changed=screen.PollRestore(c,now);
                if(!screen.Restoring){byte[] target=palettes.CityTarget(state[0x535]);Array.Copy(target,0,state,0x8c36,48);returnTransition=new JohnPaletteTransition(state,new byte[48],clock);Stage=Phase.ReturnBlack;return true;}return changed;
            }
            if(Stage==Phase.RestoreMenu){bool changed=menuRestore.Poll(c,now);if(menuRestore.Finished){MenuRestoreWaits+=menuRestore.Waits;menuRestore=null;Dispatch(c,pendingRow);return true;}return changed;}
            if(Stage==Phase.ReturnBlack||Stage==Phase.ReturnCity){bool changed=returnTransition.Poll(now);state=returnTransition.State();if(returnTransition.Finished){Stage=Stage==Phase.ReturnBlack?Phase.RedrawFacility:Phase.Finished;return true;}return changed;}
            if(Stage==Phase.RefusalWait)return waitIndicator.Poll(c,now);
            return false;
        }
        public void CompleteFacilityRedraw(){if(Stage!=Phase.RedrawFacility)throw new InvalidOperationException("Original8EBC redraw ordering");byte[] goal=new byte[48];Array.Copy(state,0x8c36,goal,0,48);returnTransition=new JohnPaletteTransition(state,goal,clock);Stage=Phase.ReturnCity;}
        bool RestoreSelectedMenu(byte[] c,byte[] before,int row)
        {
            pendingRow=row;menuRestore=new JohnWindowRestore(c,480,104,88,100,(state[0xca4]&1)!=0,clock);Array.Copy(before,c,c.Length);Stage=Phase.RestoreMenu;return true;
        }
        public bool Key(byte[] c,int key)
        {
            if(Stage==Phase.RefusalWait)
            {
                // 490B calls5A1B(4)->59D7: only Enter/Esc/0 acknowledge.
                // Space is the explicitly requested Enter compatibility adapter.
                if(key!=13&&key!=27&&key!=48&&key!=32)return false;
                waitIndicator.Complete(c);waitIndicator=null;
                // No796D is called by847D's11B path; caller refreshes/list loop.
                screen.RefreshFacilityBackground(c);ShowMenu(c);return true;
            }
            if(Stage!=Phase.Menu)return false;
            byte[] before=(byte[])c.Clone();int row;if(!menu.Key(c,key,out row))return false;if(row<0)return true;
            return RestoreSelectedMenu(c,before,row);
        }
        public bool Click(byte[] c,int x,int y)
        {
            if(Stage!=Phase.Menu)return false;byte[] before=(byte[])c.Clone();int row;if(!menu.Click(c,x,y,out row))return false;return row<0||RestoreSelectedMenu(c,before,row);
        }
        bool Dispatch(byte[] c,int row)
        {
            P(state,0xa14c,0);
            if(row==1){text.DrawPortText(c,resources.Message(0x11b),resources.Glyph,24,ascii);waitIndicator=new JohnWaitIndicator(primitives,c,32,56,text.LastPortCursor.XByte,text.LastPortCursor.Y,clock);Stage=Phase.RefusalWait;return true;}
            // B6E0 background then06D8. With no S10 records in either area,
            // the ORIGINAL compaction loops perform no swaps, not a cancel reset.
            screen.RefreshFacilityBackground(c);
            if(row==255)
            {
                // 8F03 uses7358 without an extra snapshot. Only the871B
                // rightpanel7849 frame is popped here; caller later prints38.
                screen.BeginRestore(c,(state[0xca4]&1)!=0,clock);Stage=Phase.RestorePanel;return true;
            }
            ShowMenu(c);return true;
        }
    }
}
