$ErrorActionPreference='Stop'
$source=(Get-Content -Raw 'Assets/Scripts/JohnPortChatResources.cs')+((Get-Content -Raw 'Assets/Scripts/JohnPortChatTableScreen.cs') -replace '(?m)^using [^\r\n]+','')
$harness=@'
namespace Sea2.ChatTests {
using System;
using Sea2.Prototype;
public static class ChatTableOracle {
 static long n;
 static void Check(bool b,string m){if(!b)throw new Exception(m);n++;}
 // Independent absolute-physical renderer: original four interleaved plane bytes per8 pixels.
 static void Stamp(byte[] c,byte[] atlas,int at,int left,int top,int w,int h){
  for(int row=0;row<h;row++)for(int column=0;column<w;column++)for(int bit=0;bit<8;bit++){
   int v=0;for(int plane=3;plane>=0;plane--)v=2*v+((atlas[at+4*(w*row+column)+plane]>>(7-bit))&1);
   c[(top+row)*640+left+8*column+bit]=(byte)v;
  }
 }
 static void Text(byte[] c,JohnPortChatResources r,byte[] raw,int left,int top){
  int i=0;while(i<raw.Length){if(raw[i]==32){i++;continue;}int x=left+8*i;byte[] g=r.Glyph((raw[i]<<8)|raw[i+1]);i+=2;
   for(int y=0;y<14;y++)for(int b=0;b<2;b++)for(int k=0;k<8;k++)c[(top+y)*640+x+8*b+k]=(byte)((g[2*y+b]&(128>>k))!=0?0:7);
  }
 }
 static byte[] Expected(byte[] before,byte[] a,JohnPortChatResources r,int[] actors,int selection){
  byte[] c=(byte[])before.Clone();for(int y=72;y<272;y++)Array.Clear(c,y*640+400,240);
  for(int y=72;y<272;y++)for(int x=400;x<640;x++)c[y*640+x]=7;
  Stamp(c,a,0x39a0,400,72,1,8);Stamp(c,a,0x39e0,632,72,1,8);
  for(int x=408;x<632;x+=8){Stamp(c,a,0x39c0,x,72,1,8);Stamp(c,a,0x3a60,x,88,1,8);}
  for(int y=80;y<264;y+=8)Stamp(c,a,0x3a00,400,y,1,8);
  Stamp(c,a,0x3a20,632,80,1,8);Stamp(c,a,0x3a40,400,88,1,8);Stamp(c,a,0x3a80,632,88,1,8);
  Stamp(c,a,0x3aa0,400,96,1,8);Stamp(c,a,0x3ae0,616,96,1,8);
  for(int x=408;x<616;x+=8)Stamp(c,a,0x3ac0,x,96,1,8);
  for(int y=104;y<264;y+=8)Stamp(c,a,0x3b00,616,y,1,8);
  Stamp(c,a,0x3b20,400,264,1,8);Stamp(c,a,0x3b40,616,264,1,8);
  for(int x=408;x<616;x+=8)Stamp(c,a,0x3a60,x,264,1,8);
  for(int y=112;y<256;y+=8){Stamp(c,a,0x3b60,624,y,1,8);Stamp(c,a,0x3b80,632,y,1,8);}
  Stamp(c,a,0x3ba0,624,96,2,16);Stamp(c,a,0x3c20,624,256,2,16);
  for(int y=113;y<=254;y++)for(int x=629;x<=634;x++)c[y*640+x]=7;
  Text(c,r,r.TableTitle(),480,76);for(int i=0;i<actors.Length;i++)Text(c,r,r.TableRow(actors[i]),408,104+16*i);
  for(int y=104+16*selection;y<120+16*selection;y++)for(int x=408;x<616;x++)c[y*640+x]=(byte)(c[y*640+x]^7);
  return c;
 }
 static void Same(byte[] a,byte[] b,string label){for(int i=0;i<a.Length;i++)Check(a[i]==b[i],label+" pixel="+i);}
 public static string Run(byte[] atlas,byte[] bank){
  var r=new JohnPortChatResources(bank);int[][] lists={new[]{85,96},new[]{96,85},new[]{85}};
  for(int test=0;test<lists.Length;test++){
   var s=new JohnPortChatTableScreen(atlas,r);byte[] c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)((i*7+i/640+test)%16);byte[] before=(byte[])c.Clone();
   s.Open(c,lists[test],0,0);Same(c,Expected(before,atlas,r,lists[test],0),"initial/sourceframe-title-rows-highlight");
   int result;Check(s.Key(c,30,out result)&&s.Selection==0&&result==-1,"upper clamp");
   Check(s.Key(c,31,out result)&&s.Selection==lists[test].Length-1,"down");Same(c,Expected(before,atlas,r,lists[test],lists[test].Length-1),"down/sourcehighlight");
   byte[] bottom=(byte[])c.Clone();Check(s.Key(c,50,out result),"down2");Same(c,bottom,"lower clamp no wrap");
   // Independent aligned5AEB..5B19: atmaxoffset0 Right/6->Down,Left/4->Up.
   // Earlier all-four-no-op oracle was wrong, not a source behaviour to preserve.
   int selected=lists[test].Length-1;
   foreach(int key in new[]{28,29,52,54,29,28}){
    selected=(key==29||key==52)?Math.Max(0,selected-1):Math.Min(lists[test].Length-1,selected+1);
    Check(s.Key(c,key,out result)&&s.Selection==selected,"5AEB-5B19 directional remapping");Same(c,Expected(before,atlas,r,lists[test],selected),"source-remapped fullcanvas");
   }
   Check(!s.Key(c,65,out result)&&!s.Key(c,32,out result),"letters/Space raw rejected; caller ownsSpaceadapter");
   Check(s.Key(c,13,out result)&&result==lists[test].Length-1&&s.IsOpen,"rowindex callback deferred until796D");
   Same(s.RestoredTarget(c),before,"fulltarget");Same(c,bottom,"target generation does not paint early");s.CompleteRestore();Check(!s.IsOpen,"release");
   foreach(int mode in new[]{1,16}){bool refused=false;try{s.Open(c,lists[test],mode==1?1:0,mode==16?16:0);}catch(NotSupportedException){refused=true;}Check(refused&&!s.IsOpen,"unsupported mode atomic");Same(c,bottom,"mode refusal preserves canvas");}
   bool unknown=false;try{s.Open(c,new[]{84},0,0);}catch(NotSupportedException){unknown=true;}Check(unknown&&!s.IsOpen,"unknown actor refused");Same(c,bottom,"unknown actor atomic");
  }
  return "PASS TABLE6 sourceframe240x200/threeordered-rosters/titlePAT+spaces/literal8135/"+n+" assertions includingfullcanvaspixels/pure0107highlight/no-wrap-boundaries/rowindex-before796D/atomic-mode-and-actor-refusal; screen prerequisite NOT connectedconversation";
 }
}
}
'@
Add-Type -TypeDefinition ($source+$harness)
[Sea2.ChatTests.ChatTableOracle]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-port-chat.bytes'))
