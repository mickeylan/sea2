$ErrorActionPreference='Stop'
$source=Get-Content Assets/Scripts/GameViewport.cs -Raw
$oracle=@'
namespace Sea2.Prototype {
 public static class ViewportCheck {
  public static int Run() {
   int checks=0;
   int[,] sizes={{640,480},{1280,960},{1920,1080},{2560,1440},{3840,2160},{3440,1440},{320,240},{480,640},{800,600},{1366,768}};
   int[,] logical={{640,480},{1280,960},{640,400}};
   for(int i=0;i<sizes.GetLength(0);i++)for(int j=0;j<logical.GetLength(0);j++)for(int policy=0;policy<2;policy++) {
    var v=new GameViewport(sizes[i,0],sizes[i,1],logical[j,0],logical[j,1],policy!=0);
    if(v.X<0||v.Y<0||v.Width>sizes[i,0]||v.Height>sizes[i,1])throw new Exception("viewport overflow");checks++;
    if(Math.Abs(v.Width/v.Height-(double)logical[j,0]/logical[j,1])>1e-12)throw new Exception("aspect stretch");checks++;
    for(int x=0;x<logical[j,0];x+=7)for(int y=0;y<logical[j,1];y+=11) {
     double lx,ly;if(!v.TryToLogical(v.ScreenX(x),v.ScreenY(y),out lx,out ly)||Math.Abs(lx-x)>1e-9||Math.Abs(ly-y)>1e-9)throw new Exception("input inverse");checks++;
    }
    double a,b;
    foreach(double[] p in new[]{new[]{v.X-0.001,v.Y},new[]{v.X,v.Y-0.001},new[]{v.X+v.Width,v.Y},new[]{v.X,v.Y+v.Height},new[]{double.NaN,0.0},new[]{double.PositiveInfinity,0.0}}) {
     if(v.TryToLogical(p[0],p[1],out a,out b))throw new Exception("letterbox/edge input accepted");checks++;
    }
   }
   foreach(double n in new[]{0.0,-1.0,double.NaN,double.PositiveInfinity}) {
    bool refused=false;try{new GameViewport(n,480,640,480,false);}catch(ArgumentOutOfRangeException){refused=true;}
    if(!refused)throw new Exception("invalid dimensions accepted");checks++;
   }
   return checks;
  }
 }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$oracle)
$count=[Sea2.Prototype.ViewportCheck]::Run()
# 20 screen/policy pairs * (92*44 + 183*88 + 92*37 + 3*8) + 4 invalid dimensions.
if($count-ne471604){throw "Viewport assertion count $count"}
Write-Output "PASS GameViewport $count assertions; 10screen sizes through4K/3logical canvases/integer+fractional/aspect preservation/input inverse/letterbox+exclusive edges/invalid refusal; presentation transform NOT HD replacement art"
