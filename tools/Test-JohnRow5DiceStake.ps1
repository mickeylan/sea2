$ErrorActionPreference='Stop'
$source='using System;using System.Collections.Generic;'+[regex]::Replace([IO.File]::ReadAllText('Assets/Scripts/JohnRow5DiceStake.cs'),'(?m)^using [^;]+;\r?\n','')+@'
public static class DiceStakeCheck {
 public static string Run(){long checks=0;
 for(int initial=10;initial<=500;initial++)foreach(int maximum in new[]{initial,500})for(int first=0;first<4;first++)for(int factor=0;factor<(initial<100?10:5);factor++)for(int choice=0;choice<2;choice++)for(int refusal=0;refusal<3;refusal++)for(int coercion=0;coercion<2;coercion++){
 var bounds=new Queue<int>();var draws=new Queue<int>();bool pending=initial<200&&first!=0;int proposal=pending?initial+initial*(factor+1)/10:0;int selected=0x3e1,alternate=0x3e2,final=initial;
 if(initial<200){bounds.Enqueue(4);draws.Enqueue(first);}if(pending){bounds.Enqueue(initial<100?10:5);draws.Enqueue(factor);if(choice==1){final=proposal;selected=0x3da;alternate=0x3db;}else{bounds.Enqueue(3);draws.Enqueue(refusal);if(refusal==0){selected=0x3df;alternate=0x3e0;}else{bounds.Enqueue(2);draws.Enqueue(coercion);final=coercion==0?(proposal+initial)/2:proposal;selected=final==proposal?0x3dc:0x3dd;alternate=final==proposal?0x3db:0x3de;}}}
 var o=new Sea2.Prototype.JohnRow5DiceStake(initial,maximum,n=>{checks++;if(bounds.Count==0||bounds.Dequeue()!=n)throw new Exception("source15F8 exact conditional bounds/order");return draws.Dequeue();});checks++;if(o.ChoicePending!=pending||o.Proposal!=proposal||o.Stake!=initial||pending&&o.AlternateMessage!=0x3d9)throw new Exception("proposal without debit");if(pending)o.Resolve(choice==1);checks++;if(o.ChoicePending||o.MessageStake!=final||o.Stake!=Math.Min(final,maximum)||o.SelectedMessage!=selected||o.AlternateMessage!=alternate||bounds.Count!=0||draws.Count!=0||o.Resolve(true))throw new Exception("15F8 source decisions/messages-before-clamp/no-replay initial="+initial);
 }
 return "PASS source15F8 all491 stakes/two maxdomains/4-10or5-3-2conditionaldraws/allYesNo-proposal-coercion/clampAFTERmessage/no-replay/"+checks+" assertions; pure economics NOT47FC-3359-input-boundary or dice round/Player";
 }
}
'@
Add-Type -TypeDefinition $source
[DiceStakeCheck]::Run()
