$ErrorActionPreference='Stop'
$prefix=([IO.File]::ReadAllText('tools/Test-JohnNativePortVisit.ps1') -split '\$source\+=@',2)[0]
Invoke-Expression $prefix
$source+=[regex]::Replace([IO.File]::ReadAllText('Assets/Scripts/JohnInformationAsciiFallback.cs'),'(?m)^using [^;]+;\r?\n','')+"`n"
$source+=@'
public static class NativeTrainingConnectedOracle {
 static int checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static void Run(){string root="Assets/StreamingAssets/OriginalCity/";Func<string,byte[]> load=s=>File.ReadAllBytes(root+s);
 var source=new Sea2.Prototype.JohnNativePortResources(load("john-native-port.bytes"));source.LoadPrefix(load("john-native-port-prefix.bytes"));
 var font=new Sea2.Prototype.JohnInformationAsciiFallback(load("windows-information-ascii.bytes"),true);byte[] ui=load("john-dialogue-ui.bytes");
 foreach(bool pointer in new[]{false,true})foreach(int animation in new[]{0,1})foreach(int actor in new[]{69,119,120,254}){
 byte[] ds=new byte[65536],c=new byte[307200];ds[0xca4]=(byte)animation;ds[0xde6]=1;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0xc2d4]=0x76;ds[0xc2d5]=0x2e;
 for(int i=0;i<30;i++)ds[0x2e1b+i]=255;int p=0x12b6+50*actor;ds[0x2e1b]=(byte)actor;ds[0x2e39]=3;ds[p+26]=31;ds[p+43]=29;ds[p+46]=6;
 byte[] input=(byte[])ds.Clone();var bounds=new List<int>();Func<int,int> rng=b=>{bounds.Add(b);return 0;};var clock=new Sea2.Prototype.JohnDriverIrqClock();
 var visit=new Sea2.Prototype.JohnNativePortVisit(ds,c,ui,source,rng,clock,(state,actors)=>{var training=Sea2.Prototype.JohnNativePortTrainingVisit.Create(state,actors,load,b=>font.Glyph(b),source,rng,clock);if(pointer)training.PointerPosition=()=>new[]{141,132};return training;});
 C(visit.TrainingOpen&&visit.RosterCount==1&&!visit.WaitingHint,"real roster and training before MENU9");C(bounds.Count==(actor<120?2:4)&&bounds[0]==3&&bounds[1]==4,"night RNG precedes training RNG then optional fresh face");
 int guard=0,row;long now=0;while(visit.TrainingOpen&&guard++<1000){if(visit.TrainingRestoring){C(!visit.Key(c,13,out row,now),"blocked nested restore input");now+=20000;visit.PollTraining(c,0,now);}else if(pointer&&visit.TrainingChoice){int before=bounds.Count;visit.PointerTraining(c,117,122,true,false,true,now);C(visit.TrainingPointerCaptured&&bounds.Count==before+1,"parent captures exactly one outer100");C(!visit.Key(c,13,out row,now)&&bounds.Count==before+1,"captured parent key no RNG");visit.PointerTraining(c,117,122,false,false,false,now);C(!visit.TrainingPointerCaptured&&visit.TrainingRestoring&&bounds.Count==before+1,"parent release enters original restore without RNG");}else visit.Key(c,13,out row,now);}
 C(!visit.TrainingOpen&&guard<1000&&!clock.Busy,"restores finish into real MENU9");int[] wanted=actor<120?new[]{3,4,100,100}:new[]{3,4,0x3fff,7,0x3fff,7,100,0x3fff,7,100};C(bounds.Count==wanted.Length,"exact composed draw count");for(int i=0;i<wanted.Length;i++)C(bounds[i]==wanted[i],"exact ordered shared draws");
 byte[] expected=(byte[])input.Clone();expected[p+43]=30;expected[0x2e39]=4;expected[0x538]=(byte)actor;expected[0xa14c]=3;byte[] got=visit.State();for(int i=0;i<65536;i++)C(got[i]==expected[i]&&ds[i]==input[i],"composed full DS source projection "+i);
 byte[] baseline=new byte[307200];var reference=new Sea2.Prototype.JohnNativePortVisit(expected,baseline,ui,source,b=>0,new Sea2.Prototype.JohnDriverIrqClock());for(int i=0;i<c.Length;i++)C(c[i]==baseline[i],"MENU9 canvas no residual training panels");
 C(visit.Key(c,27,out row,now)&&row==255&&visit.Finished,"genuine parent cancellation");
 }
 Console.WriteLine("PASS native8993 training16 composed synthetic keyboard-pointer routes/actual-resource-factory-readable-digits/actor69-119-120-254/real2F43-night3-before-training4/fresh-high-actor3FFF-7/two100choices/full65536DS-input-immutable/full307200-MENU9/exclusive-nested-restores/"+checks+" assertions; NOT natural positive training or actual Player");
 }
}
'@
Add-Type -TypeDefinition $source
[NativeTrainingConnectedOracle]::Run()
