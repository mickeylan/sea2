using System;
using System.Collections.Generic;
namespace Sea2.Prototype
{
    public struct JohnQuoteCell
    {
        public readonly int XByte,Y,Code,WidthBytes;
        public JohnQuoteCell(int x,int y,int code,int width){XByte=x;Y=y;Code=code;WidthBytes=width;}
    }
    // Normal49BD state only (no pending ESC/lead), 8F03 left32/right56/start32,16.
    // Layout does NOT invent ROM pixels. Caller supplies inherited8A1E line step.
    public sealed class JohnPostedQuoteCursor
    {
        readonly JohnQuoteCell[] cells;
        readonly int left,right;
        public int XByte { get; private set; }
        public int Y { get; private set; }
        public JohnQuoteCell[] Cells { get { return (JohnQuoteCell[])cells.Clone(); } }
        public JohnPostedQuoteCursor(byte[] formatted,int inheritedLineStep):this(formatted,inheritedLineStep,32,56,32,16){}
        // A completed56EE call leaves8A1A/8A1C intact for the next call.
        // Caller supplies existing margins/cursor; no implicit frame or newline.
        public JohnPostedQuoteCursor(byte[] formatted,int inheritedLineStep,int leftByte,int rightByte,int currentX,int currentY)
        {
            if(formatted==null)throw new ArgumentNullException("formatted");
            if(inheritedLineStep<0||inheritedLineStep>400)throw new NotSupportedException("Unclosed inherited line step");
            if(leftByte<0||rightByte<leftByte||rightByte>79||currentX<leftByte||currentX>rightByte||currentY<0||currentY>400)throw new ArgumentOutOfRangeException("Source text cursor");
            left=leftByte;right=rightByte;XByte=currentX;Y=currentY;var list=new List<JohnQuoteCell>();
            for(int i=0;i<formatted.Length;i++)
            {
                int c=formatted[i];if(c==10){NewLine(inheritedLineStep);continue;}
                int width=1;
                if(c>=0x81&&c<=0xd8)
                {
                    if(i+1>=formatted.Length)throw new ArgumentException("Unfinished source lead");
                    c=c*256+formatted[++i];width=2;
                }
                else if(c<32||c>=0x81)throw new NotSupportedException("Only normal quote text controls covered");
                list.Add(new JohnQuoteCell(XByte,Y,c,width));XByte+=width;
                // 4A8E increment then4A9C JG. Equality is not an automatic newline.
                if(XByte>right)NewLine(inheritedLineStep);
            }
            cells=list.ToArray();
        }
        void NewLine(int step)
        {
            // 4965 no-op if cursor already at left. Candidate>400 keeps oldY.
            if(XByte==left)return;XByte=left;if(Y+step<=400)Y+=step;
        }
    }
}
