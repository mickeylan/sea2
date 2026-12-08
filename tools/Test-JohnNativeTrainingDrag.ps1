$ErrorActionPreference='Stop'
$prefix=([IO.File]::ReadAllText('tools/Test-JohnNativePortTrainingVisit.ps1') -split '\$source\+=@',2)[0]
Invoke-Expression $prefix
$source+=@'
public static class TrainingDragOracle {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static void Run(){Func<string,byte[]> load=s=>File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+s);var resources=new Sea2.Prototype.JohnNativePortResources(load("john-native-port.bytes"));resources.LoadPrefix(load("john-native-port-prefix.bytes"));Func<byte,byte[]> font=b=>new byte[8];
 foreach(int animation in new[]{0,1})foreach(int[] release in new[]{new[]{20,5},new[]{40,8},new[]{207,166},new[]{1000,900},new[]{-1,-1}}){
 byte[] ds=new byte[65536],c=new byte[307200];for(int i=0;i<30;i++)ds[0x2e1b+i]=255;int p=0x12b6+50*69;ds[p+43]=29;ds[p+46]=3;ds[0x2e1b]=69;ds[0x2e39]=3;ds[0xca4]=(byte)animation;byte[] input=(byte[])ds.Clone();
 var bounds=new List<int>();var clock=new Sea2.Prototype.JohnDriverIrqClock();var choice=new Sea2.Prototype.JohnPriceChoice(load("john-price-choice.bytes"));
 var v=new Sea2.Prototype.JohnNativePortTrainingVisit(ds,load("john-dialogue-ui.bytes"),resources,font,a=>new byte[5120],b=>{bounds.Add(b);return 0;},clock,()=>new Sea2.Prototype.JohnCrewHireDialogue(load,font,resources.Glyph),choice,new[]{69},new Sea2.Prototype.JohnGeneratedPortraits(load("john-generated-portraits.bytes")));
 v.PointerPosition=()=>new[]{141,132};v.Begin(ds,c);long now=0;v.Poll(c,13,now);int guard=0;while(v.Restoring&&guard++<100){now+=20000;v.Poll(c,0,now);}
 v.Poll(c,29,now);C(choice.Selection==1,"preserve predrag No selection");byte[] background=choice.RelocationTarget(c);int before=bounds.Count,waits=v.RestoreWaits;
 C(v.Pointer(c,141,108,true,false,true,now)&&v.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.DragRestore&&v.PointerCaptured,"title starts restore before outline");C(bounds.Count==before+1,"only drag outer100");
 guard=0;while(v.Restoring&&guard++<100){int draws=bounds.Count;now+=20000;v.Poll(c,13,now);C(bounds.Count==draws,"drag restore no RNG or input");}
 C(v.Dragging&&!clock.Busy&&v.PointerCaptured,"exclusive outline starts only after restore");C(v.RestoreWaits-waits==(animation==1?4:0),"drag original four796D waits");for(int i=0;i<c.Length;i++)C(c[i]==background[i],"restored complete canvas before first outline");
 foreach(int[] point in new[]{new[]{250,180},new[]{20,5},new[]{1000,900}}){
 C(v.Pointer(c,point[0],point[1],false,false,true,now),"held outline draw");int x=point[0]>40?Math.Min(point[0]-40,496):0,y=point[1]>8?Math.Min(point[1]-8,344):0;x=x/8*8;
 for(int i=0;i<c.Length;i++){int px=i%640,py=i/640;bool edge=(px>x&&px<x+143&&(py==y+40||py==y+95))||(py>y+40&&py<y+95&&(px==x||px==x+143));C(c[i]==(byte)(background[i]^(edge?7:0)),"four inclusive raw lines corner-cancel fullcanvas");}
 C(bounds.Count==before+1&&!v.Poll(c,13,now),"held outline no RNG or key");}
 v.Pointer(c,release[0],release[1],false,false,false,now);
 int fx=release[0]>40?release[0]-40:release[0],fy=release[1]>8?release[1]-8:release[1];fx=Math.Min((int)unchecked((ushort)fx),496);fy=Math.Min((int)unchecked((ushort)fy),344);
 C(v.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Choice&&!v.PointerCaptured&&choice.X==fx&&choice.LogicalY==fy&&choice.Selection==1,"final raw-if-below-offset unsignedmin unaligned position");
 byte[] expected=(byte[])background.Clone();var oracle=new Sea2.Prototype.JohnPriceChoice(load("john-price-choice.bytes")); // independent original GRAPH bytes below, not OpenAt
 int aligned=fx/8*8;byte[] bank=load("john-price-choice.bytes");for(int yy=0;yy<56;yy++)Array.Copy(bank,16+1621+144*yy,expected,(fy+40+yy)*640+aligned,144);
 for(int yy=fy+62;yy<fy+82;yy++)for(int xx=fx+80;xx<fx+128;xx++)expected[yy*640+xx]^=7;
 for(int i=0;i<c.Length;i++)C(c[i]==expected[i],"reopen raw GRAPH then selected highlight no outline residue");C(bounds.Count==before+1,"final release no RNG");
 byte[] actual=v.State();for(int i=0;i<65536;i++)C(actual[i]==input[i]&&ds[i]==input[i],"drag no business state writes");
 v.Poll(c,13,now);guard=0;while(!v.Finished&&guard++<100){now+=20000;v.Poll(c,0,now);}C(v.Finished&&v.State()[0x2e1b]==255,"relocated No still source dismissal after restoration");for(int i=0;i<c.Length;i++)C(c[i]==0,"final lower restores all drag positions");
 }
 Console.WriteLine("PASS training title-drag10 synthetic routes/restore4-before-outline/four-inclusive-XOR7-lines-corner-cancel/held-align8-final-unaligned-raw-low-coordinate/selection-preserved/fullDS-fullcanvas/no-innerRNG/"+checks+" assertions; NOT actual Player drag or original heap/BIOS");}
}
'@
Add-Type -TypeDefinition $source
[TrainingDragOracle]::Run()
