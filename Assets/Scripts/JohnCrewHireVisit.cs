using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // Connected source5B8F:56F5 ->57D8 ->5A46 ->5BB6. Bounded measured
    // player0/rank0/type5/captain0 domain. No eligibility or RNG forcing.
    // This owner keeps ONE authoritative DS; palette helpers never overwrite it.
    public sealed class JohnCrewHireVisit
    {
        public enum Phase { Wait, Choice, Restore, Quantity, Table, Palette, Finished }
        public Phase Stage {get;private set;}
        public bool Busy {get{return Stage==Phase.Restore||Stage==Phase.Palette;}}
        public int Message {get;private set;}
        public int Value {get{return number==null?0:number.Value;}}
        public int Maximum {get{return number==null?0:number.Maximum;}}
        public int Remaining {get{return pool;}}
        public int Purchased {get;private set;}
        public byte[] State(){return (byte[])state.Clone();}
        readonly byte[] state,ui,target;readonly Func<byte,byte[]> font;readonly Func<int,int> random;
        readonly JohnDriverIrqClock clock;readonly JohnCrewResources resources;readonly JohnCrewHireDialogue dialogue;
        readonly JohnCrewHireProjection projection;readonly JohnCrewTableScreen table;readonly JohnQuantityScreen keypad;readonly JohnPriceChoice choice;
        readonly Dictionary<int,byte[]> glyphs=new Dictionary<int,byte[]>();readonly List<int> slots=new List<int>();readonly ushort[] entry=new ushort[10];readonly byte[] entryStatus=new byte[10];
        byte[] name,numberBefore;int free,supply,unit,pool,slot,pendingRow,amount;bool buying,yes;
        JohnQuantityInput number;JohnWaitIndicator indicator;JohnWindowRestore restore;JohnPaletteTransition palette;
        Action<byte[]> afterWait,afterRestore,afterPalette,afterChoice;
        int W(int a){return state[a]|state[a+1]<<8;} void Put(int a,int v){state[a]=(byte)v;state[a+1]=(byte)(v>>8);}
        uint Money {get{return (uint)W(0x12ae)|((uint)W(0x12b0)<<16);}}
        void Cash(uint m){Put(0x12ae,(int)m);Put(0x12b0,(int)(m>>16));}
        int Ship(int i){return W(0xc2d4)+43+9*i;}
        byte[] Glyph(int code){byte[] g;if(!glyphs.TryGetValue(code,out g))throw new NotSupportedException("Crew ship glyph not recovered");return (byte[])g.Clone();}
        byte[] Format(int id,params object[] args)
        {
            byte[] raw=resources.Message(id);var b=new List<byte>();int arg=0;
            for(int i=0;i<raw.Length;i++){if(raw[i]!=37){b.Add(raw[i]);continue;}if(++i>=raw.Length||arg==args.Length)throw new InvalidDataException("Crew message arguments");if(raw[i]==115)b.AddRange((byte[])args[arg++]);else if(raw[i]==100)b.AddRange(Encoding.ASCII.GetBytes(Convert.ToInt32(args[arg++],CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)));else throw new NotSupportedException("Crew source conversion");}
            if(arg!=args.Length)throw new InvalidDataException("Crew unused argument");return b.ToArray();
        }
        public JohnCrewHireVisit(byte[] ds,byte[] canvas,Func<string,byte[]> load,Func<byte,byte[]> ascii,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom)
        {
            if(ds==null||ds.Length!=65536||canvas==null||canvas.Length!=307200||load==null||ascii==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Crew hire owners");
            state=(byte[])ds.Clone();font=ascii;clock=sharedClock;random=sharedRandom;
            if(state[0x12b5]!=0||state[0x1267]!=0||state[0x12e2]!=0||W(0xc2d4)!=0x2e76||W(0xa14e)!=0||W(0xa150)!=0||(state[0xcb0]&1)!=0)throw new NotSupportedException("Crew measured protagonist/fleet/menu domain only");
            int port=state[0xcae];if(port>=130||W(0xc2dc)!=0x6a80+37*port)throw new NotSupportedException("Crew real port pointer required");
            resources=new JohnCrewResources(load("john-crew-resources.bytes"));ui=load("john-dialogue-ui.bytes");dialogue=new JohnCrewHireDialogue(load,font);projection=new JohnCrewHireProjection(load,font);table=new JohnCrewTableScreen(ui,resources);keypad=new JohnQuantityScreen(load("john-quantity-screen.bytes"));choice=new JohnPriceChoice(load("john-price-choice.bytes"));target=new JohnPortPaletteState(load("john-port-palettes.bytes")).StorageTarget();
            byte[] names=load("john-shiptable-text.bytes");using(var r=new BinaryReader(new MemoryStream(names,false))){r.ReadBytes(8);int t=r.ReadUInt16(),n=r.ReadUInt16();r.ReadBytes(t);name=r.ReadBytes(n);n=r.ReadUInt16();for(int i=0;i<n;i++)glyphs.Add(r.ReadUInt16(),r.ReadBytes(28));}
            bool space=false;for(int i=0;i<10;i++){int at=Ship(i);if((state[at+8]&0x30)!=0x10)continue;int descriptor=0x5892+22*state[at+7],crew=W(at),cap=W(descriptor+18);if(crew>32767||cap>32767)throw new NotSupportedException("Crew signed numeric domain");int diff=unchecked((ushort)(cap-crew));space|=diff!=0;free=unchecked((ushort)(free+diff));entry[i]=(ushort)crew;entryStatus[i]=state[0x52d4+30*i+28];slots.Add(i);
                // Preflight all future measured ship projections before source scratch/UI.
                projection.Draw((byte[])canvas.Clone(),state,i,24);
            }
            unit=JohnCrewArithmetic.UnitCost((ushort)W(W(0xc2dc)));supply=JohnCrewArithmetic.Supply(state[0xaee8],(ushort)W(W(0xc2dc)),state[0x1267]);if(supply>32767||Money>600000000)throw new NotSupportedException("Crew signed supply/payment domain");
            if(PurchaseMaximum()<0)throw new NotSupportedException("Crew signed purchase maximum");
            // Conservative implementation domain, not an original eligibility gate:
            // every selectable quantity must avoid signed LOW16 cost overflow.
            // Refuse before even admission UI rather than after closing paid input.
            if((long)unit*PurchaseMaximum()>32767)throw new NotSupportedException("Crew signed payment range not recovered");
            for(int i=0;i<48;i++)if(state[0xbcd6+i]>15)throw new NotSupportedException("Crew initialized nibble palette required");
            if(slots.Count>0){byte[][] nn=new byte[slots.Count][];ushort[] cc=new ushort[slots.Count],cp=new ushort[slots.Count];for(int i=0;i<slots.Count;i++){int a=Ship(slots[i]),d=0x5892+22*state[a+7];for(int k=0;k<name.Length;k++)if(state[d+k]!=name[k])throw new NotSupportedException("Crew TABLE descriptor name not recovered");if(state[d+name.Length]!=0)throw new NotSupportedException("Crew TABLE descriptor terminator");nn[i]=name;cc[i]=(ushort)W(a);cp[i]=(ushort)W(d+18);}table.Open((byte[])canvas.Clone(),nn,cc,cp,W(0xa162),state[0x8a25],Glyph,font);table.CompleteRestore();}
            // Full future dialogue glyph/domain preflight, with no clock/RNG publication.
            byte[] check=(byte[])canvas.Clone();dialogue.Open(check,state,true,Format(0x21,PlayerName(),projection.RankTitle()));dialogue.Replace(check,Format(0x22));dialogue.CompleteRestore();
            foreach(int msg in new[]{0x1d,0x1e,0x1f,0x20,0x7b,0x23}){dialogue.Open(check,state,false,Format(msg));dialogue.CompleteRestore();}
            dialogue.Open(check,state,false,Format(supply>=20?0x79:0x7a,supply));dialogue.Replace(check,Prompt());dialogue.CompleteRestore();
            if(slots.Count==0){Stage=Phase.Finished;return;}
            for(int i=0;i<slots.Count;i++)Put(0x538+2*i,slots[i]); // real2DEA ordered active ships
            if(!space){OpenWait(canvas,false,0x1d,null,delegate(byte[] c){RestorePanel(c,Finish);});return;}
            if(unchecked((int)Money)<10){OpenWait(canvas,false,0x1e,null,delegate(byte[] c){RestorePanel(c,Finish);});return;}
            if(state[0xaee8]<30){OpenWait(canvas,false,0x1f,null,delegate(byte[] c){dialogue.Replace(c,Format(0x20));OpenChoice(c,delegate(byte[] next){RestorePanel(next,yes?(Action<byte[]>)StartPurchase:Finish);});});return;}
            StartPurchase(canvas);
        }
        byte[] PlayerName(){int at=W(0xc2ce);if(at!=0x12b6)throw new NotSupportedException("Crew real player-name pointer required");var n=new List<byte>();for(int i=0;i<32&&state[at+i]!=0;i++)n.Add(state[at+i]);return n.ToArray();}
        int PurchaseMaximum(){return unchecked((short)JohnCrewArithmetic.Maximum(state[0xaee8],(ushort)W(W(0xc2dc)),state[0x1267],Money,(ushort)free));}
        byte[] Prompt(){var b=new List<byte>(Format(0x22));b.AddRange(Format(0x7c,unit));b.AddRange(Format(0x7d,PurchaseMaximum()));return b.ToArray();}
        void Finish(byte[] c){Stage=Phase.Finished;}
        void StartPurchase(byte[] c){OpenWait(c,true,0x21,new object[]{PlayerName(),projection.RankTitle()},delegate(byte[] next){RestorePanel(next,Supply);});}
        void Supply(byte[] c){OpenWait(c,false,supply==0?0x7b:supply>=20?0x79:0x7a,supply==0?null:new object[]{supply},delegate(byte[] next){if(supply==0){RestorePanel(next,Finish);return;}dialogue.Replace(next,Prompt());buying=true;Quantity(next,PurchaseMaximum());});}
        void OpenWait(byte[] c,bool player,int id,object[] args,Action<byte[]> done){dialogue.Open(c,state,player,Format(id,args??new object[0]));Message=id;Wait(c,dialogue.Cursor,done,31,56);}
        void Wait(byte[] c,JohnPostedQuoteCursor cursor,Action<byte[]> done,int left,int right){indicator=new JohnWaitIndicator(ui,c,left,right,cursor.XByte,cursor.Y,clock);afterWait=done;Stage=Phase.Wait;}
        void Restore(byte[] c,byte[] to,int x,int y,int width,int height,Action<byte[]> done){afterRestore=done;restore=new JohnWindowRestore(to,x,y,width,height,(state[0xca4]&1)!=0,clock);Stage=Phase.Restore;if(restore.Finished){for(int i=0;i<height;i++)Array.Copy(to,(y+i)*640+x,c,(y+i)*640+x,width);EndRestore(c);}}
        void EndRestore(byte[] c){restore=null;Action<byte[]> next=afterRestore;afterRestore=null;next(c);}
        void RestorePanel(byte[] c,Action<byte[]> done){Restore(c,dialogue.RestoredTarget(c),160,232,312,144,delegate(byte[] next){dialogue.CompleteRestore();done(next);});}
        void OpenChoice(byte[] c,Action<byte[]> done){afterChoice=done;var cursor=dialogue.Cursor;choice.Open(c,639,399,31,56,cursor.XByte,cursor.Y);Stage=Phase.Choice;}
        void Quantity(byte[] c,int max){number=new JohnQuantityInput(max,true);numberBefore=(byte[])c.Clone();keypad.Draw(c,number,delegate(int k){return font((byte)k);});Stage=Phase.Quantity;}
        void PurchasedReturn(byte[] c)
        {
            if(amount==0){Finish(c);return;}int cost=JohnCrewArithmetic.CostWord((ushort)W(W(0xc2dc)),(ushort)amount);if(cost<0||Money<(uint)cost)throw new NotSupportedException("Crew ignored-charge failure domain");Cash(Money-(uint)cost);Purchased=pool=amount;OpenTable(c);
        }
        void OpenTable(byte[] c){byte[][] n=new byte[slots.Count][];ushort[] crews=new ushort[slots.Count],caps=new ushort[slots.Count];for(int i=0;i<slots.Count;i++){n[i]=name;crews[i]=(ushort)W(Ship(slots[i]));caps[i]=(ushort)W(0x5892+22*state[Ship(slots[i])+7]+18);}table.Open(c,n,crews,caps,W(0xa162),state[0x8a25],Glyph,font);Stage=Phase.Table;}
        void Selected(byte[] c)
        {
            table.CompleteRestore();if(pendingRow==65535){if(pool==0){FinishAllocation(c);return;}dialogue.Open(c,state,false,Format(0x23));Message=0x23;OpenChoice(c,delegate(byte[] end){RestorePanel(end,yes?(Action<byte[]>)FinishAllocation:OpenTable);});return;}
            slot=slots[pendingRow];Palette(c,delegate(byte[] next){pool=unchecked((ushort)(pool+W(Ship(slot))));buying=false;Quantity(next,Math.Min(pool,W(0x5892+22*state[Ship(slot)+7]+18)));});
        }
        void Palette(byte[] c,Action<byte[]> done){Array.Copy(target,0,state,0x8c36,48);palette=new JohnPaletteTransition(state,target,clock);afterPalette=done;Stage=Phase.Palette;if(palette.Finished)EndPalette(c);}
        void EndPalette(byte[] c){palette=null;projection.Draw(c,state,slot,24);Action<byte[]> done=afterPalette;afterPalette=null;done(c);}
        void Allocated(byte[] c){Put(Ship(slot),amount);pool=unchecked((ushort)(pool-amount));Palette(c,delegate(byte[] next){Wait(next,projection.Cursor,OpenTable,34,53);});}
        void FinishAllocation(byte[] c)
        {
            Cash(JohnCrewArithmetic.Refund(Money,(ushort)Purchased,(ushort)pool,(ushort)W(W(0xc2dc))));foreach(int i in slots)state[0x52d4+30*i+28]=JohnCrewArithmetic.StateAfterHiring(entryStatus[i],entry[i],(ushort)W(Ship(i)));state[0xcb0]|=1;Finish(c);
        }
        public bool Poll(byte[] c,long now)
        {
            if(Stage==Phase.Restore){bool changed=restore.Poll(c,now);if(restore.Finished){EndRestore(c);return true;}return changed;}
            if(Stage==Phase.Palette){bool changed=palette.Poll(now);byte[] p=palette.State();Array.Copy(p,0xbcd6,state,0xbcd6,48);if(palette.Finished){EndPalette(c);return true;}return changed;}
            return indicator!=null&&indicator.Poll(c,now);
        }
        public bool Key(byte[] c,int key)
        {
            if(Busy||Stage==Phase.Finished)return false;
            if(Stage==Phase.Wait){if(key!=13&&key!=27&&key!=48)return false;indicator.Complete(c);indicator=null;Action<byte[]> done=afterWait;afterWait=null;done(c);return true;}
            if(Stage==Phase.Quantity){if(!number.Key(key))return false;keypad.Draw(c,number,delegate(int k){return font((byte)k);});if(number.Confirmed){amount=number.Value;Restore(c,numberBefore,504,288,136,152,buying?(Action<byte[]>)(delegate(byte[] next){RestorePanel(next,PurchasedReturn);}):Allocated);}return true;}
            if(Stage==Phase.Table){random(100);int row;bool used=table.Key(c,key,out row);if(row>=0){pendingRow=row;Restore(c,table.RestoredTarget(c),400,152,240,200,Selected);}return used;}
            if(Stage==Phase.Choice){random(100);byte[] visible=(byte[])c.Clone();if(!choice.Key(c,key))return false;if(choice.Outcome!=JohnPriceChoice.Result.Waiting){yes=choice.Outcome==JohnPriceChoice.Result.PostedPriceYes;byte[] to=(byte[])c.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)visible[y*640+x]^=7;Array.Copy(visible,c,c.Length);Restore(c,to,choice.X/8*8,choice.LogicalY+40,144,56,delegate(byte[] next){Action<byte[]> done=afterChoice;afterChoice=null;done(next);});}return true;}
            return false;
        }
    }
}
