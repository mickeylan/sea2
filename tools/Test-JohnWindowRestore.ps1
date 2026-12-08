$ErrorActionPreference='Stop'
$source="using System;`n"
foreach($name in @('JohnWindowRestore','JohnDriverIrqClock','OriginalSeaWaitCounter')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class WindowRestoreOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static long At(long irq){return (irq*4096000000L+1193181)/1193182;}
 public static void Run(){long pixels=0;int routes=0;
 foreach(int h in new[]{8,16,17,100,140})foreach(bool animation in new[]{false,true}){
  int x=480,y=104,w=88;byte[] target=new byte[307200],canvas=new byte[307200];for(int i=0;i<canvas.Length;i++){target[i]=(byte)((i*3+i/640)&15);canvas[i]=(byte)((i*7+i/640+5)&15);}byte[] original=(byte[])canvas.Clone(),want=(byte[])canvas.Clone(),source=(byte[])target.Clone();var clock=new JohnDriverIrqClock();var view=new JohnWindowRestore(target,x,y,w,h,animation,clock);target[y*640+x]^=15;
  if(!animation||h<=16){for(int yy=y;yy<y+h;yy++)for(int xx=x;xx<x+w;xx++)want[yy*640+xx]=source[yy*640+xx];Check(view.Poll(canvas,0)&&view.Finished&&view.Waits==0&&!clock.Busy,"sourceinstant onlyfornonanimated-or-small");}
  else{
   for(int pair=0;pair<=h/16;pair++){
    Check(view.Poll(canvas,At(pair*5))&&!view.Finished,"796D pair precedeswait includinglast");
    foreach(int first in new[]{y+8*pair,y+h-8-8*pair})for(int row=first;row<first+8;row++)for(int col=x;col<x+w;col++)want[row*640+col]=source[row*640+col];
    for(int i=0;i<307200;i++){Check(canvas[i]==want[i],"independent796D stripsequence "+h+"/"+pair+"/"+i);pixels++;}
    Check(!view.Poll(canvas,At(pair*5+4))&&!view.Finished,"fourIRQ mustnotrestore nextpair");
   }
   Check(!view.Poll(canvas,At((h/16+1)*5))&&view.Finished&&view.Waits==h/16+1&&!clock.Busy,"finalpairwait mandatory ownerreleased");
  }
  for(int i=0;i<307200;i++){bool inside=i%640>=x&&i%640<x+w&&i/640>=y&&i/640<y+h;Check(canvas[i]==(inside?source[i]:original[i]),"wholecanvasfinalendpoint "+i);pixels++;}Check(!view.Poll(canvas,At(1000)),"duplicatefinished noextraheap-pop");routes++;
 }
 Check(routes==10&&pixels==8601600,"coverage");Console.WriteLine("PASS generic796D 10height-animation routes/8601600 independent fullcanvaspixels/sourceMENU8-100height-sevenpairs/17edge-ninepanelpairs/finalwait/inputclone/fullrestore/outsideunchanged; indexed projection NOT sourceheap536 identity");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.WindowRestoreOracle]::Run()
