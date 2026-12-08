$ErrorActionPreference='Stop'
$s="using System;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`n"
foreach($name in @('JohnFacility1Resources','JohnFacility1MenuScreen')){$s += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$s+=@'
namespace Sea2.Tests {public static class Row3MenuOracle {
 public static void Run(){string root="Assets/StreamingAssets/";var text=new Sea2.Prototype.JohnFacility1Resources(File.ReadAllBytes(root+"Facility1Resources/facility1-resources.bytes"));byte[] ui=File.ReadAllBytes(root+"OriginalCity/john-dialogue-ui.bytes");byte[][] raw=text.MenuRows(12);if(raw.Length!=4)throw new Exception("source MENU0C fourstrings");long count=0;
 for(int route=0;route<5;route++){byte[] canvas=new byte[307200];for(int i=0;i<canvas.Length;i++)canvas[i]=(byte)((i*13+i/640)%16);byte[] before=(byte[])canvas.Clone();var menu=new Sea2.Prototype.JohnFacility1MenuScreen(ui,text);menu.OpenRow3Rows(canvas,raw);if(menu.RowCount!=3||menu.RestoreLeft!=480||menu.RestoreTop!=144||menu.RestoreHeight!=100)throw new Exception("source BL3/geometries");int result;
 menu.Key(canvas,30,out result);if(menu.Selection!=2)throw new Exception("wrap0to2 not fourthrow");menu.Key(canvas,31,out result);if(menu.Selection!=0)throw new Exception("wrap2to0");for(int i=0;i<route%3;i++)menu.Key(canvas,31,out result);int key=route<3?13:route==3?27:48;menu.KeyDeferred(canvas,key,out result);if(result!=(route<3?route:255)||!menu.Closing)throw new Exception("callbackindex/cancel");byte[] target=menu.RestoreTarget(canvas);for(int i=0;i<target.Length;i++){if(target[i]!=before[i])throw new Exception("fullcanvas restoretarget");count++;}menu.CompleteDeferredClose(canvas);for(int i=0;i<canvas.Length;i++){if(canvas[i]!=before[i])throw new Exception("fullcanvas close");count++;}
 }
 byte[] bad=new byte[307200];bool refused=false;try{new Sea2.Prototype.JohnFacility1MenuScreen(ui,text).OpenRow3Rows(bad,new byte[3][]);}catch(ArgumentException){refused=true;}if(!refused)throw new Exception("mustretainfourrawstrings");Console.WriteLine("PASS MENU0C retained4strings BL3/threecallbacks/allcancel/wrap/deferred-close/fullcanvas "+count+" pixelassertions; NOTconnectedbusiness orPlayer");
 }
}}
'@
Add-Type -TypeDefinition $s
[Sea2.Tests.Row3MenuOracle]::Run()
