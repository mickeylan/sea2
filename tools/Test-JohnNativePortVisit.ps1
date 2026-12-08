$ErrorActionPreference='Stop'
$source="using System;`nusing System.Text;`nusing System.IO;`nusing System.Collections.Generic;`nusing System.Security.Cryptography;`nusing System.Globalization;`n"
foreach($name in @('JohnNativePortTrainingVisit','JohnGeneratedPortraits','JohnCrewHireDialogue','JohnCrewResources','JohnPortChatHiringScreen','JohnWindowRestore','JohnPriceChoice','JohnNativePortVisit','JohnWaitIndicator','JohnDriverIrqClock','OriginalSeaWaitCounter','JohnNativePortResources','JohnPostedQuote','JohnPostedQuoteCursor','JohnPostedQuoteScreen','JohnFacility1MenuScreen','JohnFacility1Resources')){$source += [regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$name.cs"),'(?m)^using [^;]+;\r?\n','')+"`n"}
$source+=@'
namespace Sea2.Prototype {public static class NativePortVisitOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 static void P(byte[] s,int a,int n){s[a]=(byte)n;s[a+1]=(byte)(n>>8);}
 static int W(byte[] s,int a){return s[a]|s[a+1]<<8;}
 public static void Run(){var r=new JohnNativePortResources(Load("john-native-port.bytes"));r.LoadPrefix(Load("john-native-port-prefix.bytes"));byte[] ui=Load("john-dialogue-ui.bytes");int routes=0;long bytes=0;
 foreach(int hour in new[]{0,18,19,53,54,255})foreach(int draw in new[]{0,1,2})foreach(bool capital in new[]{false,true})foreach(bool active in new[]{false,true}){
  byte[] s=new byte[65536],c=new byte[307200];s[0x535]=(byte)hour;P(s,0xc2ce,0x12b6);P(s,0xc2d4,0x2e76);P(s,0xde6,1);s[0x12b6+0x2b]=100;for(int i=0;i<30;i++)s[0x2e1b+i]=255;for(int i=0;i<10;i++)s[0x52d4+30*i+0x1b]=255;for(int i=0;i<6;i++)s[0x117a+32*i+10]=99;s[0x117a+10]=capital?(byte)0:(byte)99;s[0x117a+0x12]=0x10;for(int i=0;i<10;i++)s[0x904+i]=(byte)(20+i);if(active)s[0x2e76+0x2b+8]=0x10;
  byte[] original=(byte[])s.Clone();int calls=0;var v=new JohnNativePortVisit(s,c,ui,r,delegate(int bound){Check(bound==3,"only actual conditional RNG3");calls++;return draw;});byte[] got=v.State();bool night=hour<=18||hour>=54;Check(calls==(night?1:0)&&v.RosterCount==1,"ordered prefix draw/currentactor roster");
  byte[] want=(byte[])s.Clone();P(want,0x538,0);if(!capital)P(want,0xa14c,4);if(!active)want[0xa14c]|=3;
  if(night&&draw==0)for(int i=0;i<4;i++){int from=0x904+2*(i==3?4:i),to=0xcc8+3*i;want[to]=i==2?(byte)255:(byte)(s[from]+2);want[to+1]=i==2?(byte)255:(byte)(s[from+1]+1);want[to+2]=(byte)i;}
  for(int i=0;i<65536;i++){Check(got[i]==want[i]&&s[i]==original[i],"prefix exact DS "+i);bytes++;}Check(v.DisabledMask==(capital?0:4)+(active?0:3),"source capital assignment/noactiveOR");got[0xcd6]=255;Check(v.State()[0xcd6]==0,"output clone");int row;Check(v.Key(c,27,out row)&&row==255&&v.Finished,"native menu Esc");Check(W(v.State(),0xa14c)==0&&!v.Key(c,13,out row),"selectorclearmask/duplicate");routes++;
 }
 // Nonempty duplicate crew entries survive2F43 exactly; no dedup/tailclear.
 byte[] crew=new byte[65536],canvas=new byte[307200];P(crew,0xc2ce,0x12b6);P(crew,0xc2d4,0x2e76);P(crew,0xde6,1);crew[0x535]=24;crew[0x12e1]=100;for(int i=0;i<30;i++)crew[0x2e1b+i]=255;for(int i=0;i<10;i++)crew[0x52d4+30*i+0x1b]=255;crew[0x2e1b]=crew[0x2e1c]=69;crew[0x12b6+50*69+0x2e]=6;crew[0x12b6+50*69+0x2b]=100;
 var roster=new JohnNativePortVisit(crew,canvas,ui,r,delegate(int n){throw new Exception("midday no draw");});Check(roster.RosterCount==3&&W(roster.State(),0x53a)==69&&W(roster.State(),0x53c)==69,"real duplicate roster not empty");
 crew[0x12b6+50*69+0x2b]=29;bool refused=false;int draws=0;try{new JohnNativePortVisit(crew,canvas,ui,r,delegate(int n){draws++;return 0;});}catch(NotSupportedException){refused=true;}Check(refused&&draws==0,"unclosed admittedtraining refuses BEFORE source draw");
 for(int country=0;country<6;country++){
  byte[] hint=new byte[65536],paint=new byte[307200];P(hint,0xc2ce,0x12b6);P(hint,0xc2d4,0x2e76);P(hint,0xde6,1);hint[0x535]=24;hint[0x12e1]=100;hint[0x5f69]=(byte)country;hint[0x12e7]=(byte)(0x60|country);hint[0xd62]=1;for(int i=0;i<30;i++)hint[0x2e1b+i]=255;for(int i=0;i<10;i++)hint[0x52d4+30*i+0x1b]=255;
  byte[] hintBefore=(byte[])hint.Clone(),paintBefore=(byte[])paint.Clone();int missingDraws=0;bool missingClock=false;try{new JohnNativePortVisit(hint,paint,ui,r,delegate(int n){missingDraws++;return 0;});}catch(NotSupportedException){missingClock=true;}Check(missingClock&&missingDraws==0,"hintcannot silentlyomit sharedF1indicator");for(int i=0;i<hint.Length;i++)Check(hint[i]==hintBefore[i],"failedhint preflight DS immutable");for(int i=0;i<paint.Length;i++)Check(paint[i]==paintBefore[i],"failedhint canvas atomic");
  for(int key=1;key<256;key++){byte[] keysCanvas=new byte[307200];var keysVisit=new JohnNativePortVisit(hint,keysCanvas,ui,r,delegate(int n){throw new Exception("no hint RNG");},new JohnDriverIrqClock());int chosen;bool accepted=key==13||key==27||key==48||key==32;bool used=keysVisit.Key(keysCanvas,key,out chosen);Check(used==accepted&&keysVisit.WaitingHint==!accepted&&keysVisit.State()[0xd62]==(accepted?3:1),"source59D7 exactkeys plus requestedSpace adapter "+key);}
  var hintClock=new JohnDriverIrqClock();var visit=new JohnNativePortVisit(hint,paint,ui,r,delegate(int n){throw new Exception("hint midday no RNG");},hintClock);Check(visit.WaitingHint&&visit.State()[0xd62]==1,"one combined hint wait before OR2");byte[] prior=(byte[])paint.Clone();int result;Check(!visit.Key(paint,0,out result)&&visit.WaitingHint,"original490B loops only while AX0");for(int i=0;i<paint.Length;i++)Check(paint[i]==prior[i],"unsupported hintkey immutable");Check(!visit.PollHint(paint,0)&&hintClock.Busy,"hintsharedF1request");Check(visit.PollHint(paint,400000)&&visit.HintToggles==1&&visit.WaitingHint&&visit.State()[0xd62]==1,"originalhinttimeout toggles but doesnotackorOR2");Check(visit.Key(paint,13,out result)&&!hintClock.Busy&&!visit.WaitingHint&&result==-1&&visit.State()[0xd62]==3,"final hint wait OR2 exactly once");Check(visit.Key(paint,27,out result)&&visit.Finished,"hint then originalmenu cancel");
 }
 Console.WriteLine("PASS six-country originalhint combinedwait/1530keycases/59D7-EnterEsc0-only-plus-Spaceadapter/letters-rejected/zero-noadvance/finalwait-D62OR2/menuEsc/sharedF1-timeout-indicator/no-clock-atomic-refusal");
 Console.WriteLine("PASS native8993 no-training admitted slice "+routes+" routes/"+bytes+" exactDSbytes/conditionalRNG3-before-gates/4sourcecoordinates/realduplicate-roster/capital-assignment4/noactiveOR3/selectorclear/clones/training-refusal-before-RNG; pending actualPlayer integration and training portrait owner");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.NativePortVisitOracle]::Run()
