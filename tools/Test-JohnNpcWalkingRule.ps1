$ErrorActionPreference='Stop'
$fixture=@'
public static class NpcRuleCheck {
 static int calls;static int[] values,bounds;
 static int Next(int bound){if(calls>=values.Length||bound!=bounds[calls])throw new System.Exception("RNG call order");return values[calls++];}
 static bool Allow(int index,int x,int y){return true;}
 static bool Block(int index,int x,int y){return false;}
 public static void Run(){
  int[] dx={0,1,0,-1},dy={-1,0,1,0};
  for(int d=0;d<4;d++){
   int x=79,y=64,dir=d;calls=0;values=new[]{1,0};bounds=new[]{10,3};
   if(!Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Allow)||x!=79+dx[d]||y!=64+dy[d]||calls!=2)throw new System.Exception("Direction/accepted candidate");
  }
  for(int d=0;d<4;d++)for(int turn=0;turn<3;turn++){
   int x=79,y=64,dir=d;calls=0;values=new[]{1,0,turn};bounds=new[]{10,3,3};
   if(Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Block)||x!=79||y!=64||dir!=((d+turn-1)&3)||calls!=3)throw new System.Exception("Collision must retain position / adjust state");
  }
  {int x=79,y=64,dir=2;calls=0;values=new[]{0,1,0};bounds=new[]{10,4,3};if(!Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Allow)||x!=80||y!=64||dir!=1||calls!=3)throw new System.Exception("Random direction");}
  {int x=79,y=64,dir=2;calls=0;values=new[]{1,2};bounds=new[]{10,3};if(Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Allow)||x!=79||y!=64||calls!=2)throw new System.Exception("No attempt branch");}
  {int x=93,y=64,dir=1;calls=0;values=new[]{1,0,1};bounds=new[]{10,3,3};if(Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Allow)||x!=93||calls!=3)throw new System.Exception("Upper boundary");}
  // Static original6372->63B1: no attempted step still commits candidate facing.
  {int x=79,y=64,dir=2;calls=0;values=new[]{0,1,2};bounds=new[]{10,4,3};if(Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Allow)||dir!=1||x!=79||y!=64||calls!=3)throw new System.Exception("No attempt must commit facing");}
  {int x=79,y=64,dir=2;calls=0;values=new[]{0,1,2,0};bounds=new[]{10,4,3,3};if(Sea2.Prototype.JohnNpcWalkingRule.TryCandidate(2,ref x,ref y,ref dir,Next,Block)||dir!=0||x!=79||y!=64||calls!=4)throw new System.Exception("No attempt blocked must turn");}
 }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText('Assets/Scripts/JohnNpcWalkingRule.cs')+"`n"+$fixture)
[NpcRuleCheck]::Run()
Write-Output 'PASS 4directions/12blocked+turncases/rand10->conditionalrand4->rand3/skipattempt/boundary;synthetic ordered draws ONLY;not original seed or full6269 evidence'
