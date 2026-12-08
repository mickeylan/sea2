$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Security.Cryptography;`nusing System.Collections.Generic;`nusing System.Globalization;`n"
foreach($name in @('JohnPortStorageVisit','JohnWaitIndicator','JohnPortStorageScreen','JohnNativePortResources','JohnPortPaletteState','JohnPaletteTransition','JohnWindowRestore','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnPostedQuoteScreen','JohnPostedQuote','JohnPostedQuoteCursor','JohnFacility1MenuScreen','JohnFacility1Resources')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class StorageVisitOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static void P(byte[] s,int a,int n){s[a]=(byte)n;s[a+1]=(byte)(n>>8);}
 static int W(byte[] s,int a){return s[a]|s[a+1]<<8;}
 static void Pump(JohnPortStorageVisit v,byte[] c,ref long now){for(int i=0;i<256;i++){if(v.Stage==JohnPortStorageVisit.Phase.Menu||v.Stage==JohnPortStorageVisit.Phase.RefusalWait||v.Stage==JohnPortStorageVisit.Phase.Finished)return;if(v.Stage==JohnPortStorageVisit.Phase.RedrawFacility){byte[] black=v.State();for(int j=0;j<48;j++)Check(black[0xbcd6+j]==0,"8EBC redraw onlyafterblack");v.CompleteFacilityRedraw();}v.Poll(c,now);now+=18000;}throw new Exception("storageowner didnotyield");}
 public static void Run(){var r=new JohnNativePortResources(Load("john-native-port.bytes"));r.LoadStorage(Load("john-port-storage.bytes"));var p=new JohnPortPaletteState(Load("john-port-palettes.bytes"));byte[] ui=Load("john-dialogue-ui.bytes");Func<byte,byte[]> ascii=delegate(byte c){return new byte[]{c,c,c,c,c,c,c,c};};
 for(int anim=0;anim<2;anim++){
  byte[] s=new byte[65536],c=new byte[307200];P(s,0xc2d4,0x2e76);s[0x535]=24;s[0xca4]=(byte)anim;for(int i=0;i<30;i++)s[0x2e1b+i]=255;s=p.CompleteInitialCity(s);byte[] original=(byte[])s.Clone();var clock=new JohnDriverIrqClock();var v=new JohnPortStorageVisit(s,c,ui,r,p,clock,ascii);long now=0;
  Check(v.Stage==JohnPortStorageVisit.Phase.Palette&&!v.Key(c,13),"startup exclusive");
  while(v.Stage==JohnPortStorageVisit.Phase.Palette&&now<1000000){v.Poll(c,now);now+=18000;}
  Check(v.Stage==JohnPortStorageVisit.Phase.Menu&&v.ChangedPasses==v.CompletedPaletteWaits&&v.ChangedPasses>0,"paletteallwaits beforemenu");byte[] ds=v.State();Check(W(ds,0xb062)==0&&W(ds,0xb066)==0&&W(ds,0xb068)==5&&W(ds,0xb064)==1,"originalenumeration active0stored0capacity5crew1");for(int i=0;i<5;i++)Check(ds[0xb06a+i]==10+i,"firstfivefree notforcedship");
  Check(v.Key(c,13)&&v.Stage==JohnPortStorageVisit.Phase.RestoreMenu,"row0 originalnested796Dfirst");Pump(v,c,ref now);Check(v.Stage==JohnPortStorageVisit.Phase.Menu,"row0 noactive sourceearlyreturn");Check(v.Key(c,31)&&v.Key(c,13),"row1 chosen");Pump(v,c,ref now);Check(v.Stage==JohnPortStorageVisit.Phase.RefusalWait,"row1 source11Bafterselectorrestore");for(int key=0;key<256;key++)if(key!=13&&key!=27&&key!=48&&key!=32)Check(!v.Key(c,key)&&v.Stage==JohnPortStorageVisit.Phase.RefusalWait,"59D7 unaccepted raw key mustnotacknowledge "+key);Check(v.Key(c,32)&&v.Stage==JohnPortStorageVisit.Phase.Menu,"requestedSpaceEnteradapter");Check(v.Key(c,31)&&v.Key(c,31)&&v.Key(c,13),"row2 chosen");Pump(v,c,ref now);Check(v.Stage==JohnPortStorageVisit.Phase.Menu,"row2 noactive sourceearlyreturn");
  Check(v.Key(c,27)&&v.Stage==JohnPortStorageVisit.Phase.RestoreMenu,"Esc originalnestedmenurestore");Pump(v,c,ref now);Check(v.Stage==JohnPortStorageVisit.Phase.Finished&&!clock.Busy&&v.RestoreWaits==(anim==0?0:9),"sourcepanelrestorelastwait");Check(v.MenuRestoreWaits==(anim==0?0:28),"fourMENU8closes sevenpairwaits each");ds=v.State();byte[] city=p.CityTarget(24),storage=p.StorageTarget();for(int i=0;i<48;i++)Check(ds[0x8c36+i]==city[i]&&ds[0xbcd6+i]==city[i],"source8EBC black-redraw-99E8 complete citypalette");for(int i=0;i<65536;i++)Check(s[i]==original[i],"inputimmutable");
 }
 Console.WriteLine("PASS source871B empty-storage indexed visit/2animationroutes/paletteallF1waits/realenum0-0-5/threeenabledmenus/row1MSG11B490B/row0+2earlyreturn/four7pair-MENU8waits/9panelwaits/8EBC-black-redraw-converge/inputclones; not transfers/planarheap or capturedDOSphase");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.StorageVisitOracle]::Run()
