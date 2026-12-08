using System;
using System.IO;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    // 1FD9:5C3E ->5A46 mode0, bounded ordinary TABLE87 no-scroll/actor69 domain.
    public sealed class JohnCrewDistributionVisit
    {
        public enum Phase { Table, TableRestore, Quantity, QuantityRestore, Confirmation, ConfirmationRestore, PanelRestore, Finished }
        byte[] state;readonly byte[] ui;readonly Func<byte,byte[]> ascii;readonly Func<int,int> random;readonly JohnDriverIrqClock clock;
        readonly JohnCrewTableScreen table;readonly JohnCrewDistributionScreen panel;readonly JohnQuantityScreen keypad;readonly JohnPriceChoice choice;
        JohnCrewCareerSession session;JohnQuantityInput input;JohnWindowRestore restore;
        readonly List<int> slots=new List<int>();readonly Dictionary<int,byte[]> shipGlyphs=new Dictionary<int,byte[]>();readonly byte[] knownName;
        byte[] quantityBefore;int pendingRow,current,amount;bool reduction,approved;
        public Phase Stage {get;private set;}
        public bool Restoring {get{return Stage==Phase.TableRestore||Stage==Phase.QuantityRestore||Stage==Phase.ConfirmationRestore||Stage==Phase.PanelRestore;}}
        public int Selection {get{return table.Selection;}}
        public int Value {get{return input==null?0:input.Value;}}
        public int Maximum {get{return input==null?0:input.Maximum;}}
        public int RestoreWaits {get{return restore==null?0:restore.Waits;}}
        public byte[] State(){return (byte[])state.Clone();}
        int W(int a){return state[a]|state[a+1]<<8;}
        byte[] Glyph(int code){byte[] g;if(!shipGlyphs.TryGetValue(code,out g))throw new NotSupportedException("Crew dynamic name glyph not recovered");return (byte[])g.Clone();}
        public JohnCrewDistributionVisit(byte[] ds,byte[] c,Func<string,byte[]> load,Func<byte,byte[]> font,JohnDriverIrqClock sharedClock,Func<int,int> sharedRandom)
        {
            if(ds==null||ds.Length!=65536||c==null||c.Length!=307200||load==null||font==null||sharedClock==null||sharedClock.Busy||sharedRandom==null)throw new ArgumentException("Crew distribution owners");
            state=(byte[])ds.Clone();ascii=font;clock=sharedClock;random=sharedRandom;
            int fleet=0x2e76+133*state[0x12e2];if(state[0x12e2]>=70||W(0xc2d4)!=fleet||W(0xa14e)!=0||W(0xa150)!=0)throw new NotSupportedException("Crew fleet pointer/TABLE confirmation domain not covered");
            var resources=new JohnCrewResources(load("john-crew-resources.bytes"));ui=load("john-dialogue-ui.bytes");
            byte[] names=load("john-shiptable-text.bytes");using(var h=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(h.ComputeHash(names)).Replace("-","").ToLowerInvariant()!="b9e38d2a71f045212bc4326ffbbff7534c638dbd2f0d04d7c25deae2851297ae")throw new InvalidDataException("Crew local name bank identity");
            using(var r=new BinaryReader(new MemoryStream(names,false))){r.ReadBytes(8);int title=r.ReadUInt16(),n=r.ReadUInt16();r.ReadBytes(title);knownName=r.ReadBytes(n);int count=r.ReadUInt16();for(int i=0;i<count;i++)shipGlyphs.Add(r.ReadUInt16(),r.ReadBytes(28));if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Crew local name tail");}
            table=new JohnCrewTableScreen(ui,resources);panel=new JohnCrewDistributionScreen(ui,load("john-slot7-ui.bytes"),resources,Glyph,ascii);keypad=new JohnQuantityScreen(load("john-quantity-screen.bytes"));choice=new JohnPriceChoice(load("john-price-choice.bytes"));
            // Validate every actual row and future panel before publishing source2DEA scratch.
            var rowNames=new List<byte[]>();var crew=new List<ushort>();var caps=new List<ushort>();
            for(int i=0;i<10;i++){
                int at=fleet+43+9*i;if((state[at+8]&0x30)!=0x10)continue;
                int descriptor=0x5892+22*state[at+7];if(descriptor+20>=65536)throw new NotSupportedException("Crew descriptor domain");
                // Source sign-extends592A maximum; reject this unclosed domain
                // BEFORE any panel/snapshot publication, not after selecting a row.
                if(W(at)>32767||W(descriptor+18)>32767)throw new NotSupportedException("Crew signed numeric domain not covered");
                var name=new List<byte>();for(int k=0;k<20&&state[descriptor+k]!=0;k++)name.Add(state[descriptor+k]);
                if(name.Count!=knownName.Length)throw new NotSupportedException("Crew name not recovered");for(int k=0;k<name.Count;k++)if(name[k]!=knownName[k])throw new NotSupportedException("Crew name not recovered");
                byte[] check=(byte[])c.Clone();panel.Open(check,state,name.ToArray(),W(at),24);panel.Reduction(check,W(at),24);panel.CompleteRestore();
                slots.Add(i);rowNames.Add(name.ToArray());crew.Add((ushort)W(at));caps.Add((ushort)W(descriptor+18));
            }
            if(slots.Count==0)throw new NotSupportedException("Empty crew TABLE domain not covered");
            table.Open((byte[])c.Clone(),rowNames.ToArray(),crew.ToArray(),caps.ToArray(),W(0xa162),state[0x8a25],Glyph,ascii);table.CompleteRestore();
            for(int i=0;i<slots.Count;i++){state[0x538+2*i]=(byte)slots[i];state[0x539+2*i]=0;}
            session=JohnCrewCareerSession.BeginDistribution(state);OpenTable(c);
        }
        void OpenTable(byte[] c)
        {
            state=session.State();int fleet=0x2e76+133*state[0x12e2];byte[][] names=new byte[slots.Count][];ushort[] crew=new ushort[slots.Count],caps=new ushort[slots.Count];
            for(int i=0;i<slots.Count;i++){int at=fleet+43+9*slots[i];names[i]=(byte[])knownName.Clone();crew[i]=(ushort)W(at);caps[i]=(ushort)W(0x5892+22*state[at+7]+18);}
            table.Open(c,names,crew,caps,W(0xa162),state[0x8a25],Glyph,ascii);Stage=Phase.Table;
        }
        void StartRestore(byte[] c,byte[] target,int x,int y,int width,int height,Phase phase)
        {
            Stage=phase;restore=new JohnWindowRestore(target,x,y,width,height,(state[0xca4]&1)!=0,clock);
            if(restore.Finished){for(int k=0;k<height;k++)Array.Copy(target,(y+k)*640+x,c,(y+k)*640+x,width);CompleteRestore(c);}
        }
        void CompleteRestore(byte[] c)
        {
            Phase p=Stage;restore=null;
            if(p==Phase.TableRestore){table.CompleteRestore();if(pendingRow==65535){session.CompleteShipSelection(-1);state=session.State();Stage=Phase.Finished;return;}
                int slot=slots[pendingRow];session.CompleteShipSelection(slot);state=session.State();int at=0x2e76+133*state[0x12e2]+43+9*slot;current=W(at);
                panel.Open(c,state,knownName,current,24);quantityBefore=(byte[])c.Clone();input=new JohnQuantityInput(session.QuantityMaximum,true);keypad.Draw(c,input,delegate(int ch){return ascii((byte)ch);});Stage=Phase.Quantity;return;}
            if(p==Phase.QuantityRestore){reduction=amount!=current;if(reduction){if(!session.CompleteQuantity(amount))throw new InvalidOperationException("Crew quantity owner range");panel.Reduction(c,current-amount,24);var cursor=panel.Cursor;choice.Open(c,639,399,31,56,cursor.XByte,cursor.Y);Stage=Phase.Confirmation;}else{StartRestore(c,panel.RestoredTarget(c),160,232,312,144,Phase.PanelRestore);}return;}
            if(p==Phase.ConfirmationRestore){StartRestore(c,panel.RestoredTarget(c),160,232,312,144,Phase.PanelRestore);return;}
            if(p==Phase.PanelRestore){panel.CompleteRestore();if(reduction)session.CompleteYesNo(approved);else if(!session.CompleteQuantity(amount))throw new InvalidOperationException("Crew numeric result range");state=session.State();OpenTable(c);}
        }
        public bool Poll(byte[] c,long now){if(!Restoring)return false;bool changed=restore.Poll(c,now);if(restore.Finished){CompleteRestore(c);return true;}return changed;}
        public bool Key(byte[] c,int key)
        {
            if(Restoring||Stage==Phase.Finished)return false;
            if(Stage==Phase.Table){random(100);int row;bool used=table.Key(c,key,out row);if(row>=0){pendingRow=row;StartRestore(c,table.RestoredTarget(c),400,152,240,200,Phase.TableRestore);}return used;}
            if(Stage==Phase.Quantity){if(!input.Key(key))return false;keypad.Draw(c,input,delegate(int ch){return ascii((byte)ch);});if(input.Confirmed){amount=input.Value;StartRestore(c,quantityBefore,504,288,136,152,Phase.QuantityRestore);}return true;}
            if(Stage==Phase.Confirmation){random(100);byte[] visible=(byte[])c.Clone();if(!choice.Key(c,key))return false;if(choice.Outcome!=JohnPriceChoice.Result.Waiting){approved=choice.Outcome==JohnPriceChoice.Result.PostedPriceYes;byte[] target=(byte[])c.Clone();for(int y=choice.LogicalY+62;y<choice.LogicalY+82;y++)for(int x=choice.X+16+64*choice.Selection;x<choice.X+64+64*choice.Selection;x++)visible[y*640+x]^=7;Array.Copy(visible,c,c.Length);StartRestore(c,target,(choice.X/8)*8,choice.LogicalY+40,144,56,Phase.ConfirmationRestore);}return true;}
            return false;
        }
    }
}
