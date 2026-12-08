using System;
using System.IO;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    //47FC/1469C original GRAPH0 popup. Generic outer-poll rand100 is caller-owned.
    // No/Esc/0 lead to haggling, NEVER an untransacted purchase cancellation.
    public sealed class JohnPriceChoice
    {
        public enum Result { Waiting, PostedPriceYes, HagglingPending }
        readonly byte[] picture;byte[] saved;
        public int X { get; private set; }
        public int LogicalY { get; private set; }
        public int Selection { get; private set; }
        public Result Outcome { get; private set; }
        int alignedX;
        public JohnPriceChoice(byte[] bank)
        {
            if(bank==null)throw new ArgumentNullException("bank");
            using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bank)).Replace("-","").ToLowerInvariant()!="d1dd5280639e3dcd0c75f927cea0d27e7565fa0f10571053b596a298dc6da440")throw new InvalidDataException("GRAPH0 source22 identity");
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                if(System.Text.Encoding.ASCII.GetString(r.ReadBytes(8))!="S2JYES22"||r.ReadUInt32()!=1421||r.ReadUInt32()!=1621)throw new InvalidDataException("GRAPH0 spans");
                r.ReadBytes(1621);picture=r.ReadBytes(8064);
            }
        }
        void Xor(byte[] c,int index)
        {for(int y=LogicalY+62;y<LogicalY+82;y++)for(int x=X+16+64*index;x<X+64+64*index;x++)c[y*640+x]^=7;}
        public void Open(byte[] c,int mouseX,int mouseLogicalY,int textLeft,int textRight,int currentTextLeft,int currentTextY)
        {
            if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");if(saved!=null)throw new InvalidOperationException("Choice already open");
            int x=mouseX,y=mouseLogicalY;
            if(x==639&&y==399){x=4*(textLeft+textRight-10);y=currentTextY+(textLeft==currentTextLeft?0:24);}
            else{if(x>40)x-=40;if(y>32)y-=32;}
            //1469C unsigned min via4D7C, including word-wrapped negative inputs.
            x=Math.Min((int)unchecked((ushort)x),496);y=Math.Min((int)unchecked((ushort)y),344);
            OpenAt(c,x,y,0);
        }
        public void OpenAt(byte[] c,int x,int y,int selection)
        {
            if(c==null||c.Length!=307200||x<0||x>496||y<0||y>344||selection<0||selection>1)throw new ArgumentException("Choice relocated bounds");
            if(saved!=null)throw new InvalidOperationException("Choice already open");
            X=x;LogicalY=y;alignedX=(x/8)*8;Selection=selection;Outcome=Result.Waiting;
            saved=new byte[144*56];for(int j=0;j<56;j++)Array.Copy(c,(y+40+j)*640+alignedX,saved,j*144,144);
            for(int j=0;j<56;j++)Array.Copy(picture,j*144,c,(y+40+j)*640+alignedX,144);
            Xor(c,selection);
        }
        public bool PointerTitle(int x,int y)
        {
            x=unchecked((short)x);y=unchecked((short)y);
            return saved!=null&&x>=X&&x<X+144&&y>=LogicalY&&y<LogicalY+16;
        }
        public byte[] RelocationTarget(byte[] c)
        {
            if(saved==null||c==null||c.Length!=307200)throw new InvalidOperationException("Choice relocation snapshot");
            var target=(byte[])c.Clone();for(int j=0;j<56;j++)Array.Copy(saved,j*144,target,(LogicalY+40+j)*640+alignedX,144);return target;
        }
        public void DetachForRelocation(){if(saved==null)throw new InvalidOperationException("Choice relocation owner");saved=null;}
        // FEA3BA7 publishes BDCC rectangles; FEA34D4 uses signed half-open
        // comparisons. Y here is the original logical coordinate, not host+40.
        public int PointerSelection(int mouseX,int mouseLogicalY)
        {
            if(saved==null)return -1;
            int x=unchecked((short)mouseX),y=unchecked((short)mouseLogicalY);
            if(y<LogicalY+22||y>=LogicalY+42)return -1;
            for(int i=0;i<2;i++)if(x>=X+16+64*i&&x<X+64+64*i)return i;
            return -1;
        }
        public bool SelectPointer(byte[] c,int mouseX,int mouseLogicalY)
        {
            int selected=PointerSelection(mouseX,mouseLogicalY);
            if(selected<0||selected==Selection)return false;
            Xor(c,Selection);Selection=selected;Xor(c,Selection);return true;
        }
        public bool Key(byte[] c,int ascii)
        {
            if(saved==null)return false;
            if(ascii==0x1c||ascii==0x1d||ascii==54||ascii==52)
            {Xor(c,Selection);Selection^=1;Xor(c,Selection);return true;}
            if(ascii==0x1e||ascii==0x1f||ascii==56||ascii==50)return true;
            if(ascii!=13&&ascii!=27&&ascii!=48)return false;
            Outcome=ascii==13&&Selection==0?Result.PostedPriceYes:Result.HagglingPending;
            for(int j=0;j<56;j++)Array.Copy(saved,j*144,c,(LogicalY+40+j)*640+alignedX,144);saved=null;
            return true;
        }
    }
}
