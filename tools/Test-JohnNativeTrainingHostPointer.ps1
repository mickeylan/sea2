$ErrorActionPreference='Stop'
$hostSource=[IO.File]::ReadAllText('Assets/Scripts/OriginalJohnCityPlayer.cs')
$m=[regex]::Match($hostSource,'(?s)public bool TrainingPointer\(int x,int y,bool down,bool right,bool held\)\s*\{.*?if\(changed\)Upload\(currentIndices\);return changed;\s*\}')
if(!$m.Success){throw 'Missing exact host pointer method'}
if(!$hostSource.Contains('Application.isFocused?point[0]:-1,Application.isFocused?point[1]+40:-1')){throw 'Focus loss must abandon outside both buttons'}
if(!$hostSource.Contains('if(TrainingPointerCaptured&&!nativePort.TrainingRestoring)')){throw 'Title restore must bypass capture and reach exclusive restoration polling'}
if(!$hostSource.Contains('if(nativePort!=null&&nativePort.TrainingRestoring)')){throw 'Missing exclusive training restore branch'}
$source=@'
using System;
public static class Time {public static int frameCount;}
public sealed class NativePointerSpy {
 public bool TrainingChoice=true,TrainingPointerCaptured=true,TrainingRestoring;public int Calls,X,Y;public bool Finish,Changed;
 public bool PointerTraining(byte[] c,int x,int y,bool down,bool right,bool held,long now){Calls++;X=x;Y=y;if(!held){TrainingPointerCaptured=false;TrainingRestoring=Finish;}return Changed;}
 public byte[] State(){return new byte[65536];}
}
public sealed class HostPointerOracle {
 NativePointerSpy nativePort=new NativePointerSpy();byte[] currentIndices=new byte[307200],ordinaryState;bool SystemMenuOpen,ParentMenuInputBlocked;int parentMenuCompletionFrame=-1,uploads;
 public bool TrainingPointerCaptured {get{return nativePort.TrainingPointerCaptured;}}
 long DriverMicroseconds(){return 0;}void Upload(byte[] c){uploads++;}
'@
$source+=$m.Value
$source+=@'
 static int checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static void Run(){var h=new HostPointerOracle();Time.frameCount=10;
 C(!h.TrainingPointer(100,200,false,true,false)&&h.nativePort.Calls==0&&h.TrainingPointerCaptured,"right does not release left capture");
 C(!h.TrainingPointer(-1,-1,false,false,false)&&h.nativePort.Calls==1&&!h.TrainingPointerCaptured,"outside release published even without raster change");C(h.nativePort.X==-1&&h.nativePort.Y==-41,"source logical coordinate conversion");C(h.parentMenuCompletionFrame==10&&h.ordinaryState.Length==65536,"outside-release completion-frame exclusion and state publication");
 h.ParentMenuInputBlocked=true;C(!h.TrainingPointer(0,0,true,false,true)&&h.nativePort.Calls==1,"same-frame blocked");h.ParentMenuInputBlocked=false;
 h.nativePort.TrainingPointerCaptured=true;h.nativePort.Finish=true;h.nativePort.Changed=true;Time.frameCount=11;C(h.TrainingPointer(117,162,false,false,false)&&h.nativePort.Y==122&&h.uploads==1&&h.parentMenuCompletionFrame==11,"inside release raster and restoration publication");
 h.SystemMenuOpen=true;C(!h.TrainingPointer(0,0,true,false,true)&&h.nativePort.Calls==2,"system overlay exclusion");
 Console.WriteLine("PASS exact extracted training host pointer/right-during-left-ignore/outside-release-completionguard/logicalY/state-upload/"+checks+" assertions plus focus-loss outside-routing seal; shim NOT actual Player positive training");}
}
'@
Add-Type -TypeDefinition $source
[HostPointerOracle]::Run()
