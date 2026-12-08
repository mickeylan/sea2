$ErrorActionPreference='Stop'
$source="using System;`nusing System.IO;`nusing System.Security.Cryptography;`n"
$source += [regex]::Replace([IO.File]::ReadAllText('Assets/Scripts/JohnPortPaletteState.cs'),'(?m)^using [^;]+;\r?\n','')+"`n"
$source+=@'
namespace Sea2.Prototype {public static class PortPaletteOracle {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Run(){string path="Assets/StreamingAssets/OriginalCity/";byte[] bank=File.ReadAllBytes(path+"john-port-palettes.bytes");var p=new JohnPortPaletteState(bank);int[] indices={0,1,2,2,3,0};long measured=0;
 for(int t=0;t<72;t++){byte[] target=p.CityTarget(t);for(int i=0;i<48;i++){Check(target[i]==bank[16+48*indices[t/12]+i],"independent98BAtarget "+t+"/"+i);measured++;}target[0]=255;Check(p.CityTarget(t)[0]==0,"target clone");}
 byte[] screen=File.ReadAllBytes(path+"john-start-city.bytes");
 for(int pattern=0;pattern<16;pattern++){
  byte[] s=new byte[65536];for(int i=0;i<s.Length;i++)s[i]=(byte)((i*13+pattern*17)&255);s[0x12b5]=0;s[0xcae]=0;s[0x535]=24;s[0x3ea]=0;
  // Deliberately arbitrary preconvergence values: endpoint is established by
  // completed original99CE, not copied from presumedzero or Unity RGB.
  byte[] before=(byte[])s.Clone(),after=p.CompleteInitialCity(s);
  for(int i=0;i<65536;i++){byte expected=before[i];if(i==0xc2d6)expected=0;else if(i>=0x8c36&&i<0x8c66)expected=bank[112+i-0x8c36];else if(i>=0xbcd6&&i<0xbd06)expected=bank[112+i-0xbcd6];Check(after[i]==expected&&s[i]==before[i],"exactinitialendpointDS "+i);measured++;}
  byte[] rgb=JohnPortPaletteState.DisplayRgb(after);for(int i=0;i<48;i++){Check(rgb[i]==screen[307208+i],"sourcecurrent endpoint matches existingRGB "+i);measured++;}
  after[0xc2d6]=1;byte[] inverse=JohnPortPaletteState.DisplayRgb(after);int[] order={1,2,0};for(int i=0;i<48;i++){int nibble=bank[112+(i/3)*3+order[i%3]];Check(inverse[i]==((15-nibble)*4*255+31)/63,"sourcehardwareinversion "+i);measured++;}
 }
 long activityBytes=0;
 for(int flags=0;flags<256;flags+=16){byte[] s=new byte[65536];for(int i=0;i<s.Length;i++)s[i]=(byte)(i*7+flags);s[0x12b5]=s[0xcae]=s[0x3ea]=s[0xa4aa]=0;s[0x535]=24;s[0xcb3]=(byte)flags;s=p.CompleteInitialCity(s);byte[] before=(byte[])s.Clone(),next=p.PrepareInitialActivity(s);for(int i=0;i<65536;i++){Check(s[i]==before[i]&&next[i]==(i==0xa4aa?1:before[i]),"B332 first entry exactDS " +i);activityBytes++;}next[0xa4aa]=2;Check(s[0xa4aa]==0,"B332 activity clone");}
 foreach(int at in new[]{0x12b5,0xcae,0x3ea,0xc2d6,0xa4aa,0xcb3,0x8c36,0xbcd6,0x535}){byte[] s=new byte[65536];s[0x535]=24;s=p.CompleteInitialCity(s);s[at]^=1;byte[] before=(byte[])s.Clone();bool refused=false;try{p.PrepareInitialActivity(s);}catch(NotSupportedException){refused=true;}Check(refused,"B332 first-entry conservative domain refusal "+at);for(int i=0;i<65536;i++)Check(s[i]==before[i],"B332 refusal input immutable");}
 Check(activityBytes==1048576,"B332 first-entry fullDS coverage");Console.WriteLine("PASS initial B332-FEA9914 tick24/A4AA0-to1/16upper-CB3flags/1048576DSbytes/onlyA4AA/clones/9atomicdomain-refusals; NOT repeated activity or sleep");
 long returnBytes=0;
 for(int tick=0;tick<256;tick++)for(int duration=0;duration<=4;duration++)for(int flags=0;flags<4;flags++){
  byte[] s=new byte[65536];for(int i=0;i<65536;i++)s[i]=(byte)(i*11+tick);s[0xcae]=0;s[0x533]=3;s[0x534]=9;s[0x535]=(byte)tick;s[0xcb0]=(byte)((flags&1)*128);s[0xc2d6]=(byte)(flags>>1);s[0xa4aa]=2;
  byte[] before=(byte[])s.Clone(),expected=(byte[])s.Clone();int sum=(tick+duration)&255;expected[0x535]=(byte)sum;
  if(sum<240){if((flags&1)!=0)expected[0x535]=72;else if(flags<2){int index=sum>=72?0:indices[sum/12];for(int i=0;i<48;i++)expected[0x8c36+i]=bank[16+48*index+i];}expected[0xa4aa]=1;}
  byte[] after=p.PublishActivityReturn(s,(byte)duration);for(int i=0;i<65536;i++){Check(after[i]==expected[i]&&s[i]==before[i],"B390-B3E3 exactreturnDS "+i);returnBytes++;}
 }
 int redraws=0;
 for(int tick=0;tick<256;tick++)for(int duration=0;duration<=4;duration++)for(int sleep=0;sleep<2;sleep++){
  byte[] s=new byte[65536];s[0xcae]=0;s[0x533]=3;s[0x534]=9;s[0x535]=(byte)tick;s[0xcb0]=(byte)(sleep*128);s[0xa4aa]=2;for(int i=0;i<48;i++){s[0x8c36+i]=7;s[0xbcd6+i]=9;}byte[] before=(byte[])s.Clone();int sum=(tick+duration)&255,calls=0;
  byte[] after=p.PublishActivityReturn(s,(byte)duration,delegate(byte[] at){calls++;redraws++;Check(at[0x535]==sum&&at[0xa4aa]==2,"B3A5 after-add BEFORE sleep72/A4AA");for(int i=0;i<48;i++)Check(at[0x8c36+i]==7&&at[0xbcd6+i]==9,"B3A5 before-target/no-convergence");at[0x500]=123;});
  Check(calls==(sum<240?1:0)&&after[0x500]==(sum<240?123:0),"exactone conditional B303/latest callback state retained");for(int i=0;i<65536;i++)Check(s[i]==before[i],"callback retained input clone");Check(after[0x535]==(sum>=240?sum:sleep!=0?72:sum),"postcallback correctduration-or-sleep");
 }
 for(int field=0x533;field<=0x534;field++){byte[] s=new byte[65536];s[field]=240;s[0xcb0]=128;s[0xa4aa]=2;byte[] after=p.PublishActivityReturn(s,3,delegate(byte[] at){throw new Exception("B4FA must skip B303");});for(int i=0;i<65536;i++)Check(after[i]==(i==0x535?3:s[i]),"B4FA calendar sentinel before sleep/palette/A4AA");}
 Check(redraws==2400,"B303 callback sourcebranch coverage");Console.WriteLine("PASS B3A5 2560returnfixtures/2400conditional-redraws/added535-before-sleep72-target-A4AA/current-unchanged/calendar-and-time-sentinel-skip/inputclones; callback sequencing NOT actual host rendering");
 Check(returnBytes==335544320,"B332return coverage");Console.WriteLine("PASS B390-B3E3 5120source-data-returnfixtures/335544320DSbytes/LOW8-duration/sentinel-before-sleep72/no-sleep-targetselection/inversion/onlytarget-notcurrent/clones; NOT B303-rendering or hostreturn integration");
 foreach(int at in new[]{0,8,100,255}){byte[] bad=(byte[])bank.Clone();bad[at]^=1;bool refused=false;try{new JohnPortPaletteState(bad);}catch(InvalidDataException){refused=true;}Check(refused,"sourceidentitycorruption");}
 foreach(int t in new[]{-1,72,255}){bool refused=false;try{p.CityTarget(t);}catch(NotSupportedException){refused=true;}Check(refused,"unclosed time selector refusal");}
 byte[] wrong=new byte[65536];wrong[0x535]=24;wrong[0xcae]=1;bool blocked=false;try{p.CompleteInitialCity(wrong);}catch(NotSupportedException){blocked=true;}Check(blocked,"noothercity endpoint invented");
 long stepBytes=0;int passCases=0;
 for(int from=0;from<16;from++)for(int to=0;to<16;to++)for(int inverted=0;inverted<2;inverted++){
  byte[] s=new byte[65536],target=new byte[48];for(int i=0;i<s.Length;i++)s[i]=(byte)((i*7+13)&255);s[0xc2d6]=(byte)inverted;
  for(int i=0;i<48;i++){s[0xbcd6+i]=(byte)((from+i)%16);target[i]=(byte)((to+3*i)%16);}
  byte[] before=(byte[])s.Clone(),goal=(byte[])target.Clone();bool expectedChanged=false;byte[] expected=(byte[])before.Clone();
  for(int i=0;i<48;i++){int a=before[0xbcd6+i],b=goal[i];if(a!=b){expectedChanged=true;expected[0xbcd6+i]=(byte)(a+Math.Sign(b-a));}}
  bool changed;ushort[] words;byte[] after=JohnPortPaletteState.StepCurrent(s,target,out changed,out words);Check(changed==expectedChanged&&words.Length==(changed?16:0),"9918 pre-stepdifference/sixteen-or-zerohardwarewrites");
  for(int i=0;i<65536;i++){Check(after[i]==expected[i]&&s[i]==before[i],"9918 exactDSbounds/inputclone "+i);stepBytes++;}
  for(int i=0;i<48;i++)Check(target[i]==goal[i],"9918 target caller immutable/8C36 notused");
  for(int i=0;i<words.Length;i++){int at=0xbcd6+3*i;int a=expected[at],b=expected[at+1],c=expected[at+2];int want=inverted==0?a+16*b+256*c:(15-a)+16*(15-b)+256*(15-c);Check(words[i]==want,"9918 originalhardwareword/invert "+i);}
  int loops=0,maximum=0;for(int i=0;i<48;i++)maximum=Math.Max(maximum,Math.Abs(before[0xbcd6+i]-goal[i]));byte[] current=before;
  do{current=JohnPortPaletteState.StepCurrent(current,goal,out changed,out words);loops++;}while(changed&&loops<17);
  Check(!changed&&loops==maximum+1&&words.Length==0,"9918 final unchanged pass: zero hardwarewrites and no5998wait");for(int i=0;i<48;i++)Check(current[0xbcd6+i]==goal[i],"9918 convergence originaltarget");passCases++;
 }
 for(int n=0;n<16;n++)for(int inv=0;inv<2;inv++){
  byte[] already=new byte[65536],target=new byte[48];for(int i=0;i<48;i++)already[0xbcd6+i]=target[i]=(byte)((n+i)%16);already[0xc2d6]=(byte)inv;byte[] before=(byte[])already.Clone();bool changed;ushort[] words;byte[] next=JohnPortPaletteState.StepCurrent(already,target,out changed,out words);Check(!changed&&words.Length==0,"32initiallyunchangedpasses mustskipallhardwareandwait");for(int i=0;i<65536;i++)Check(next[i]==before[i],"unchangedpass fullDS "+i);
 }
 Check(passCases==512&&stepBytes==33554432,"9918coverage");
 Console.WriteLine("PASS original9918 512nibble/inversion fixtures/33554432 fullDSbytes/exactoneunit/all16hardwarewords/lastchanged-return1/32initiallyunchanged+512final-zero-hardwarepasses/target8C36unmodified; no scheduler or inventedfade");
 Console.WriteLine("PASS sourcecompletedcitypalette "+measured+" assertions/72originaltime-targets/16arbitrary-preconvergencefixtures/fullDSwritebounds/inputclones/A50CRGBendpoint/inversion/corrupt+unsupportedrefusal; NOT first-fade frames or realtime/facility palette transition");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.PortPaletteOracle]::Run()
