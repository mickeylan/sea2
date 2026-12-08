using System;
namespace Sea2.Prototype
{
    // Presentation transform, independent of source raster/resource resolution.
    // Gameplay, source menus and hit rectangles stay in logical coordinates.
    public sealed class GameViewport
    {
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Width { get; private set; }
        public double Height { get; private set; }
        public double Scale { get; private set; }
        public double LogicalWidth { get; private set; }
        public double LogicalHeight { get; private set; }
        static bool Positive(double n) { return !double.IsNaN(n) && !double.IsInfinity(n) && n>0; }
        public GameViewport(double screenWidth,double screenHeight,double logicalWidth,double logicalHeight,bool integerUpscale)
        {
            if(!Positive(screenWidth)||!Positive(screenHeight)||!Positive(logicalWidth)||!Positive(logicalHeight))
                throw new ArgumentOutOfRangeException("Viewport dimensions must be finite and positive");
            LogicalWidth=logicalWidth;LogicalHeight=logicalHeight;
            Scale=Math.Min(screenWidth/logicalWidth,screenHeight/logicalHeight);
            if(integerUpscale && Scale>=1)Scale=Math.Floor(Scale);
            Width=logicalWidth*Scale;Height=logicalHeight*Scale;
            X=(screenWidth-Width)/2;Y=(screenHeight-Height)/2;
        }
        public double ScreenX(double logicalX) { return X+logicalX*Scale; }
        public double ScreenY(double logicalY) { return Y+logicalY*Scale; }
        // Top-left screen coordinates, matching GUI. Letterbox clicks rejected.
        public bool TryToLogical(double screenX,double screenY,out double logicalX,out double logicalY)
        {
            logicalX=logicalY=0;
            if(double.IsNaN(screenX)||double.IsNaN(screenY)||screenX<X||screenY<Y||screenX>=X+Width||screenY>=Y+Height)return false;
            logicalX=(screenX-X)/Scale;logicalY=(screenY-Y)/Scale;return true;
        }
    }
}
