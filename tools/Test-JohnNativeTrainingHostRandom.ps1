$ErrorActionPreference='Stop'
$hostSource=[IO.File]::ReadAllText('Assets/Scripts/OriginalJohnCityPlayer.cs')
$m=[regex]::Match($hostSource,'(?s)private int nativeTrainingRandomFrame=-1;\s*private int NativeTrainingRandom\(int maximum\)\s*\{.*?return careerRandom.Next\(maximum\);\s*\}')
if(!$m.Success){throw 'Missing bounded host RNG method'}
if(!$hostSource.Contains('resources,NativeTrainingRandom,driverClock)')){throw 'Training factory does not consume bounded host RNG'}
$source=@'
using System;
using System.Collections.Generic;
public static class Time {public static int frameCount;}
public sealed class RandomSpy {public readonly List<int> Bounds=new List<int>();public int Next(int n){Bounds.Add(n);return n-1;}}
public sealed class HostRandomOracle {
 readonly RandomSpy careerRandom=new RandomSpy();
'@
$source+=$m.Value
$source+=@'
 public static void Run(){var h=new HostRandomOracle();int checks=0;
 for(int f=0;f<100;f++){Time.frameCount=f;int before=h.careerRandom.Bounds.Count;
 if(h.NativeTrainingRandom(100)!=99)throw new Exception("first selector draw");checks++;
 for(int i=0;i<5;i++){if(h.NativeTrainingRandom(100)!=0)throw new Exception("duplicate host poll not suppressed");checks++;}
 if(h.careerRandom.Bounds.Count!=before+1)throw new Exception("Update/key duplicates consume RNG");checks++;
 foreach(int bound in new[]{4,3,16383,7,1}){if(h.NativeTrainingRandom(bound)!=bound-1)throw new Exception("business/fallback draw changed");checks++;}
 if(h.careerRandom.Bounds.Count!=before+6)throw new Exception("nonselector draws suppressed");checks++;
 }
 if(h.careerRandom.Bounds.Count!=600)throw new Exception("ordered600 draw count");checks++;
 Console.WriteLine("PASS exact extracted production training host RNG/100frames/600ordered-draws/idle-key-dedup/nonselector4-3-3FFF-7-1-preserved/"+checks+" assertions; shim frame clock NOT actual Player input certification");}
}
'@
Add-Type -TypeDefinition $source
[HostRandomOracle]::Run()
