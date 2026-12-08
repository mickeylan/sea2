$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnPriceChoice.cs')
$source+=@'
public static class ChoicePointerOracle {
 static int checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static void Run(){byte[] bank=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-price-choice.bytes");
 foreach(int[] position in new[]{new[]{0,0},new[]{41,33},new[]{639,398},new[]{639,399}}){
 byte[] c=new byte[307200];var choice=new Sea2.Prototype.JohnPriceChoice(bank);choice.Open(c,position[0],position[1],31,56,31,208);
 int x=position[0],y=position[1];if(x==639&&y==399){x=308;y=208;}else{if(x>40)x-=40;if(y>32)y-=32;}x=Math.Min(x,496);y=Math.Min(y,344);
 byte[] original=(byte[])c.Clone();
 for(int py=-1;py<=480;py++)for(int px=-1;px<=640;px++){
 int expected=py>=y+22&&py<y+42?(px>=x+16&&px<x+64?0:px>=x+80&&px<x+128?1:-1):-1;
 C(choice.PointerSelection(px,py)==expected,"independent signed halfopen rects");}
 C(choice.PointerSelection(65536+x+80,65536+y+22)==1,"signed word wraps");C(choice.PointerSelection(65535,y+22)==-1,"negative signed x");
 C(choice.SelectPointer(c,x+80,y+22)&&choice.Selection==1,"pointer moves selection only");
 for(int i=0;i<c.Length;i++){int px=i%640,py=i/640;bool xor=py>=y+62&&py<y+82&&((px>=x+16&&px<x+64)||(px>=x+80&&px<x+128));C(c[i]==(byte)(original[i]^(xor?7:0)),"independent complete highlight raster");}
 C(!choice.SelectPointer(c,x+128,y+22)&&choice.Selection==1,"outside retains selection");C(choice.Outcome==Sea2.Prototype.JohnPriceChoice.Result.Waiting,"hit never commits");
 C(choice.Key(c,13)&&choice.Outcome==Sea2.Prototype.JohnPriceChoice.Result.HagglingPending,"existing key owns completion");C(choice.PointerSelection(x+80,y+22)==-1&&!choice.SelectPointer(c,x+16,y+22),"completed pointer excluded");
 for(int i=0;i<c.Length;i++)C(c[i]==0,"full saved canvas restored");}
 Console.WriteLine("PASS choice pointer four placements/all642x482 signed halfopen hits/wordwrap/fullcanvas XOR-restoration/"+checks+" assertions; NOT held-input owner or actual Player");}
}
'@
Add-Type -TypeDefinition $source
[ChoicePointerOracle]::Run()
