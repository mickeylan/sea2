$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Security.Cryptography;using System.Collections.Generic;'
foreach($n in @('JohnRow5DiceScreen','JohnFacility1Row5Resources','JohnRow5DiceResources','JohnRow5DiceHand','JohnPostedQuoteCursor')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
public static class DiceScreenCheck {
 public static string Run(){long checks=0;var r=new Sea2.Prototype.JohnFacility1Row5Resources(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-row5-resources.bytes"));var screen=new Sea2.Prototype.JohnRow5DiceScreen(r);byte[] raw=File.ReadAllBytes("Builds/PortEntryEvidence/Facility1Row5Data/entry9.bin");
 foreach(int face in new[]{0,1,2,3,4,5})foreach(int xb in new[]{0,14,34,43,63,77})foreach(int y in new[]{0,64,192,336,416}){
 byte[] canvas=new byte[307200];for(int p=0;p<canvas.Length;p++)canvas[p]=(byte)(p%16);screen.Die(canvas,xb,y,face);
 for(int p=0;p<canvas.Length;p++){int x=p%640,yy=p/640;byte expected=(byte)(p%16);if(x>=xb*8&&x<xb*8+24&&yy>=y+40&&yy<y+64){int localX=x-xb*8,localY=yy-y-40;int sourceAt=0xf00+face*288+(localY*3+localX/8)*4;int mask=128>>(localX%8);expected=0;for(int plane=0;plane<4;plane++)if((raw[sourceAt+plane]&mask)!=0)expected+=(byte)(1<<plane);}checks++;if(canvas[p]!=expected)throw new Exception("source0BEA fourplane fullcanvas face="+face+" p="+p);}
 }
 byte[] unchanged=new byte[307200];for(int i=0;i<unchanged.Length;i++)unchanged[i]=9;foreach(int face in new[]{-1,6}){bool refused=false;try{screen.Die(unchanged,14,64,face);}catch(ArgumentException){refused=true;}if(!refused)throw new Exception("invalidface refusal");for(int p=0;p<unchanged.Length;p++){checks++;if(unchanged[p]!=9)throw new Exception("atomic invalidface");}}
 return "PASS source0BEA six exact DATA1entry9 die faces/30positions/perface/fullcanvas/Four opaque planes/atomic invalidface/"+checks+" assertions; NOT dice RNG/rules/round or Player";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceScreenCheck]::Run()
