using System;
namespace Sea2.Prototype {
 // Bounded keyboard projection of FEA4684 BL81 ->442D/3F50, A162 special highlight.
 public sealed class JohnRow5DiceSelection {
  public enum Phase {InitialRelease,Choice,FinalRelease,Finished}
  public Phase Stage {get;private set;}public int Selection {get;private set;}public int Result {get;private set;}
  readonly Func<int,int> pollRandom;readonly int clipLeft,clipTop,clipRight,clipBottom;byte[] saved;
  public JohnRow5DiceSelection(Func<int,int> selectorRandom,int left=0,int top=0,int right=639,int bottom=399){if(selectorRandom==null)throw new ArgumentNullException("selectorRandom");pollRandom=selectorRandom;clipLeft=left;clipTop=top;clipRight=right;clipBottom=bottom;Result=-1;}
  void Pixel(byte[] c,int x,int y){if(x>=clipLeft&&x<=clipRight&&y-40>=clipTop&&y-40<=clipBottom)c[y*640+x]=4;}
  static void Validate(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Dice selector canvas");}
  void Show(byte[] c){int x=104+40*Selection;saved=new byte[40*41];for(int y=0;y<41;y++)Array.Copy(c,(370+y)*640+x,saved,y*40,40);
   //33D8 ->1F9D ->1DD3 inclusive axis lines ->0000:0AD1 opaque color4.
   for(int j=0;j<4;j++){int l=110+40*Selection-j,r=138+40*Selection+j,t=374-j,b=402+j;for(int xx=l;xx<=r;xx++){Pixel(c,xx,t);Pixel(c,xx,b);}for(int yy=t;yy<=b;yy++){Pixel(c,l,yy);Pixel(c,r,yy);}}}
  void Restore(byte[] c){int x=104+40*Selection;for(int y=0;y<41;y++)Array.Copy(saved,y*40,c,(370+y)*640+x,40);saved=null;}
  public bool ReleaseInput(byte[] canvas,bool released){Validate(canvas);if(!released)return false;if(Stage==Phase.InitialRelease){Show(canvas);Stage=Phase.Choice;return true;}if(Stage==Phase.FinalRelease){Stage=Phase.Finished;return true;}return false;}
  public bool Poll(){if(Stage!=Phase.Choice)return false;pollRandom(100);return false;}
  public bool Key(byte[] canvas,int key){Validate(canvas);if(Stage!=Phase.Choice)return false;pollRandom(100);int next=Selection;
   if(key==0x1c||key==54)next=(next+1)%5;else if(key==0x1d||key==52)next=(next+4)%5;
   else if(key==0x1e||key==0x1f||key==56||key==50){}else if(key==13||key==27||key==48){Result=key==13?Selection:255;Restore(canvas);Stage=Phase.FinalRelease;return true;}else return false;
   Restore(canvas);Selection=next;Show(canvas);return true;
  }
 }
}
