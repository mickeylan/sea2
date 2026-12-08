$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnRow5DiceSelection.cs')+@'
public static class DiceSelectionCheck {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new System.Exception(m);}
 public static string Run(){int[] keys={0x1c,54,0x1d,52,0x1e,0x1f,56,50,65,0};
 for(int start=0;start<5;start++)foreach(int key in keys){int draws=0;byte[] c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=(byte)(i%16);byte[] original=(byte[])c.Clone();var s=new Sea2.Prototype.JohnRow5DiceSelection(n=>{C(n==100,"rand100 bound");draws++;return 0;});C(!s.Key(c,13)&&draws==0,"initial release captures input");C(!s.ReleaseInput(c,false),"held release refusal");C(s.ReleaseInput(c,true),"initial release");for(int j=0;j<start;j++)s.Key(c,0x1c);s.Key(c,key);int expect=key==0x1c||key==54?(start+1)%5:key==0x1d||key==52?(start+4)%5:start;C(s.Selection==expect,"source horizontal wrap/no vertical move");
 for(int y=0;y<480;y++)for(int x=0;x<640;x++){int dx=x-(110+40*expect),dy=y-374;bool border=false;for(int j=0;j<4;j++)if((dx>=-j&&dx<=28+j&&(dy==-j||dy==28+j))||(dy>=-j&&dy<=28+j&&(dx==-j||dx==28+j)))border=true;C(c[y*640+x]==(border?4:original[y*640+x]),"exact four inclusive frame pixels/outside unchanged");}
 int endKey=start%3==0?13:start%3==1?27:48;C(s.Key(c,endKey),"select/cancel");C(s.Result==(endKey==13?expect:255),"source result");C(s.Stage==Sea2.Prototype.JohnRow5DiceSelection.Phase.FinalRelease,"post selection release");for(int i=0;i<c.Length;i++)C(c[i]==original[i],"7A8E snapshot exact restoration");C(!s.ReleaseInput(c,false),"no finish while held");C(s.ReleaseInput(c,true)&&s.Stage==Sea2.Prototype.JohnRow5DiceSelection.Phase.Finished,"release completes");int before=draws;C(!s.Key(c,13)&&!s.Poll()&&draws==before,"finished no RNG/replay");}
 return "PASS dice4684BL81 50 keyboard routes/initial-final release/selection-reset0/horizontal wrap/vertical refresh/four original color4 inclusive frames/7A8E fullcanvas restoration/"+checks+" assertions; NOT actual Player or mouse";}
}
'@
Add-Type -TypeDefinition $source
[DiceSelectionCheck]::Run()
