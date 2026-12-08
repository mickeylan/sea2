$ErrorActionPreference='Stop'
$prefix=([IO.File]::ReadAllText('tools/Test-JohnNativePortTrainingVisit.ps1') -split '\$source\+=@',2)[0]
Invoke-Expression $prefix
$source+=@'
public static class TrainingPointerOracle {
 static int checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static void Run(){Func<string,byte[]> load=s=>File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+s);var resources=new Sea2.Prototype.JohnNativePortResources(load("john-native-port.bytes"));resources.LoadPrefix(load("john-native-port-prefix.bytes"));Func<byte,byte[]> font=b=>new byte[8];
 foreach(int animation in new[]{0,1})foreach(int route in new[]{0,1,2,3}){
 byte[] ds=new byte[65536],c=new byte[307200];for(int i=0;i<30;i++)ds[0x2e1b+i]=255;int p=0x12b6+50*69;ds[p+43]=29;ds[p+46]=3;ds[0x2e1b]=69;ds[0x2e39]=3;ds[0xca4]=(byte)animation;byte[] input=(byte[])ds.Clone();
 var bounds=new List<int>();var clock=new Sea2.Prototype.JohnDriverIrqClock();var choice=new Sea2.Prototype.JohnPriceChoice(load("john-price-choice.bytes"));
 var v=new Sea2.Prototype.JohnNativePortTrainingVisit(ds,load("john-dialogue-ui.bytes"),resources,font,a=>new byte[5120],b=>{bounds.Add(b);return 0;},clock,()=>new Sea2.Prototype.JohnCrewHireDialogue(load,font,resources.Glyph),choice,new[]{69},new Sea2.Prototype.JohnGeneratedPortraits(load("john-generated-portraits.bytes")));
 int samples=0;v.PointerPosition=()=>{samples++;return new[]{141,132};};v.Begin(ds,c);long now=0;v.Poll(c,13,now);int guard=0;while(v.Restoring&&guard++<100){now+=20000;v.Poll(c,0,now);}C(v.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Choice&&choice.X==101&&choice.LogicalY==100&&samples==1,"live placement sampled at actual popup opening");
 int draws=bounds.Count;C(!v.Pointer(c,181,122,false,false,false,now)&&v.Selection==0&&bounds.Count==draws,"no free hover");
 if(route==3){v.Pointer(c,-1,-1,false,true,false,now);C(bounds.Count==draws+1&&!v.PointerCaptured,"outside right refusal");}
 else {
 v.Pointer(c,117,122,true,false,true,now);C(v.PointerCaptured&&bounds.Count==draws+1,"single outer100 on left activity");
 for(int i=0;i<5;i++){C(!v.Poll(c,13,now)&&bounds.Count==draws+1,"held blocks keys and idle RNG");v.Pointer(c,181,122,false,false,true,now);C(v.PointerCaptured&&v.Selection==1&&bounds.Count==draws+1,"held drag to No without RNG");}
 if(route==2){v.Pointer(c,0,0,false,false,false,now);C(!v.PointerCaptured&&v.Stage==Sea2.Prototype.JohnNativePortTrainingVisit.Phase.Choice&&bounds.Count==draws+1,"outside release does not confirm old selection");v.Pointer(c,117,122,true,false,true,now);draws++;}
 v.Pointer(c,route==1?181:117,122,false,false,false,now);C(!v.PointerCaptured&&v.Restoring,"release samples final hit before commit");C(bounds.Count==draws+1,"release no RNG");}
 C(v.State()[0x2e39]==3&&v.State()[p+43]==29,"no business commit before restoration");
 guard=0;while(!v.Finished&&guard++<300){if(v.Restoring){now+=20000;v.Poll(c,0,now);}else{C(v.Message==0x321,"second confirm after first Yes");C(samples==2,"second popup fresh pointer sample");v.Pointer(c,117,122,true,false,false,now);}}
 C(v.Finished&&guard<300&&!clock.Busy,"pointer route finished");bool success=route==0||route==2;byte[] expected=(byte[])input.Clone();if(success){expected[p+43]=30;expected[0x2e39]=4;}else{expected[0x2e1b]=255;expected[0x2e39]=0;expected[p+44]=255;expected[p+46]=0;}
 byte[] actual=v.State();for(int i=0;i<65536;i++)C(actual[i]==expected[i]&&ds[i]==input[i],"full independent DS/input");for(int i=0;i<c.Length;i++)C(c[i]==0,"full popup lower restored");
 C(v.RestoreWaits==(animation==1?(success?38:24):0),"pointer keeps original restoration waits");
 }
 Console.WriteLine("PASS training pointer8 synthetic routes/live placement/no-hover/held-drag-final-release/outside-release-reentry/right-refusal/exact100/fullDS-canvas/delayedcommit/"+checks+" assertions; NOT host hookup or actual Player");}
}
'@
Add-Type -TypeDefinition $source
[TrainingPointerOracle]::Run()
