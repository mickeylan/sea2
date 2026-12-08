using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace Sea2.Prototype {
// Opt-in, real normal career/walk/input methods. No coordinate/flag/RNG injection.
public sealed class FacilityEntranceValidation:MonoBehaviour {
 const BindingFlags P=BindingFlags.Instance|BindingFlags.NonPublic;
 OriginalJohnCityPlayer city;byte[] walk;int steps,frames;string folder="Builds/FacilityEntranceValidation";
 static void Check(bool b,string m){if(!b)throw new InvalidDataException(m);}
 static object Field(object o,string s){return o.GetType().GetField(s,P).GetValue(o);}
 static void Call(object o,string n,params object[] a){o.GetType().GetMethod(n,P).Invoke(o,a);}
 static byte[] ReadableDigitOracle(int code){
  Check(code==32||(code>=48&&code<=57),"readable money repertoire");if(code==32)return new byte[8];
  string[] rows={"38444C5464443800","1030101010103800","3844040810207C00","7804043804047800","081828487C080800","7C40407804047800","3840407844443800","7C04081020202000","3844443844443800","3844443C04043800"};
  var result=new byte[8];for(int y=0;y<8;y++)result[y]=Convert.ToByte(rows[code-48].Substring(y*2,2),16);return result;
 }
 void CheckReadableHostDigits(){
  var font=(JohnInformationAsciiFallback)Field(city,"informationAscii");uint rng=city.CurrentRandomState;byte[] before=city.InitialBusinessState;Check(before!=null&&before.Length==65536,"initial font state available");
  for(int d=0;d<10;d++){byte[] expected=ReadableDigitOracle(48+d),actual=font.Glyph(48+d);for(int y=0;y<8;y++)Check(actual[y]==expected[y],"actual host readable digit "+d+" row"+y);}
  CheckMoneyRaster(0,"initial-readable");byte[] after=city.InitialBusinessState;for(int i=0;i<65536;i++)Check(before[i]==after[i],"font validation immutable DS");Check(city.CurrentRandomState==rng,"font validation RNG immutable");
  Debug.Log("PASS FACILITY_READABLE_DIGITS actual-host-ten-digits/independent80rows/initial-two-money-bands2560pixels/noDS-RNGmutation/original-cell-coordinates");
 }
 void CheckMoneyRaster(uint money,string stage){
  Check(city.Money==money,"actual money before raster "+stage);var ascii=new JohnInformationAsciiFallback(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/windows-information-ascii.bytes")),true);int signed=unchecked((int)money);string[] rows={unchecked((short)(signed%10000)).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5),unchecked((ushort)(signed/10000)).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5)};
  foreach(string field in new[]{"baseIndices","currentIndices"}){byte[] canvas=(byte[])Field(city,field);for(int r=0;r<2;r++)for(int col=0;col<5;col++){byte[] glyph=rows[r][col]==32||(rows[r][col]>=48&&rows[r][col]<=57)?ReadableDigitOracle(rows[r][col]):ascii.Glyph(rows[r][col]);for(int y=0;y<16;y++)for(int x=0;x<8;x++)Check(canvas[(360+40*r+y)*640+40+8*col+x]==((glyph[y/2]&(128>>x))==0?7:0),"money source band "+stage+"/"+field);}}
  Debug.Log("PASS FACILITY_INFORMATION_MONEY "+stage+"/actual"+money+"/source8787-87C3/DS8BC8-two40x16bands/base-and-current2560pixels/WindowsDefault-noDS-RNG-forcing");
 }
 void CheckCountryCallbackReturn(int message){
  string root=Path.Combine(Application.streamingAssetsPath,"OriginalCity");byte[] ui=File.ReadAllBytes(Path.Combine(root,"john-dialogue-ui.bytes")),expected=new byte[307200],actual=(byte[])Field(city,"currentIndices");var resources=new JohnCountryInformationResources(File.ReadAllBytes(Path.Combine(root,"john-country-information.bytes")));resources.LoadInformationPorts(File.ReadAllBytes(Path.Combine(root,"john-country-information-ports.bytes")));var ascii=new JohnInformationAsciiFallback(File.ReadAllBytes(Path.Combine(root,"windows-information-ascii.bytes")),true);byte[] raw=message==0x59?resources.FormatMessage(message,resources.InformationPort(city.Slot7State[0x117e])):resources.Message(message);new JohnPostedQuoteScreen(ui).DrawPortText(expected,raw,resources.Glyph,24,b=>ascii.Glyph(b));
  int pixels=0;for(int y=48;y<176;y++)for(int x=240;x<480;x++){Check(actual[y*640+x]==expected[y*640+x],"D471 retains latest upper message "+message);pixels++;}
  for(int row=0;row<4;row++)for(int col=0;col<3;col++)for(int part=0;part<3;part++){int px=96+128*col+(part==0?0:64),py=176+64*row+(part==1?32:0),height=part==0?64:32,source=part==2?0x3da0:0x3ca0;for(int y=0;y<height;y++)for(int x=0;x<64;x++){Check(actual[(py+y)*640+px+x]==((ui[source+y*8+x/8]>>(7-x%8))&1),"D471 lower B5F6 pattern");pixels++;}}
  Debug.Log("PASS FACILITY_COUNTRY_CALLBACK_RETURN MSG"+message.ToString("X")+"/actualD40E-D471B6E0/latest-upper30720-plus-lower98304-independentpixels/parentMENU1-not-cityreturn");
 }
 IEnumerator ParentMenuRestore(int menu){
  Check(city.ParentMenuRestoring&&city.OrdinaryOpen&&!city.OrdinaryNotice,"parent44C4 result still pending");var restore=(JohnWindowRestore)Field(city,"parentMenuRestore");byte[] state=city.Slot7State,visible=(byte[])((byte[])Field(city,"currentIndices")).Clone(),target=(byte[])Field(restore,"target");uint rng=city.CurrentRandomState;int width=(int)Field(restore,"width"),height=menu==1?76:100;
  int framesWaited=0;while(city.ParentMenuRestoring&&framesWaited++<180){
   Check(!city.OrdinaryKey(13)&&!city.OrdinaryKey(27)&&!city.OrdinaryKey(31)&&!city.OrdinaryClick(490,161)&&!city.OrdinaryPointer(550,300,true)&&!city.OrdinaryPointer(550,300,false)&&!city.OrdinaryWaitMouse(0)&&!city.TryCityIdleStep()&&!city.TryCityStep(0,1),"parentrestore blocks input/city");city.OpenSystemMenu();Check(!city.SystemMenuOpen,"parentrestore blocks system API");byte[] ds=city.Slot7State;for(int i=0;i<65536;i++)Check(ds[i]==state[i],"parentrestore DS before finalwait");Check(city.CurrentRandomState==rng,"parentrestore no idleRNG");int painted=(int)Field(restore,"pair");byte[] expected=(byte[])visible.Clone();for(int pair=0;pair<painted;pair++)for(int y=0;y<8;y++)foreach(int at in new[]{144+8*pair+y,144+height-8-8*pair+y})Array.Copy(target,at*640+480,expected,at*640+480,width);byte[] actual=(byte[])Field(city,"currentIndices");for(int i=0;i<actual.Length;i++)Check(actual[i]==expected[i],"parentrestore orderedstrips/fullcanvas/outside");yield return null;
  }
  Check(!city.ParentMenuRestoring&&restore.Finished&&city.ParentMenuRestoreWaits==(menu==1?5:7),"parent5/7waits including finalwait");byte[] completedState=city.Slot7State,completedCanvas=(byte[])((byte[])Field(city,"currentIndices")).Clone();uint completedRng=city.CurrentRandomState;int completedX=city.PlayerX,completedY=city.PlayerY;Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(490,161)&&!city.OrdinaryPointer(550,300,true)&&!city.OrdinaryPointer(550,300,false)&&!city.OrdinaryWaitMouse(0)&&!city.TryCityIdleStep()&&!city.TryCityStep(0,1)&&!city.TryTalkToNpc()&&!city.CityInput(255,620,80),"completion frame cannot fall through any city API");for(int operation=0;operation<4;operation++)Check(!city.OpenOperationMenu(operation),"completion frame operation API");city.OpenSystemMenu();Check(!city.SystemMenuOpen&&city.PlayerX==completedX&&city.PlayerY==completedY&&city.CurrentRandomState==completedRng,"completion frame system-position-RNG invariant");byte[] finalState=city.Slot7State,finalCanvas=(byte[])Field(city,"currentIndices");for(int i=0;i<65536;i++)Check(finalState[i]==completedState[i],"completion APIs DS immutable");for(int i=0;i<307200;i++)Check(finalCanvas[i]==completedCanvas[i],"completion APIs canvas immutable");Debug.Log("PASS FACILITY_PARENT_COMPLETION_FRAME MENU"+menu+"/all-four-operation-city-move-idle-talk-system-key-pointer-ACK-refused/DS65536-canvas307200-RNG-position-immutable");Debug.Log("PASS FACILITY_PARENT_MENU_RESTORE MENU"+menu+"/actual44C4-4551-796D/"+restore.Waits+"sharedF1-waits/shadow-inclusive76-or100/fullcanvas-source-strips/DS64K-RNG-input-system-isolation/finalwait-before-callback");yield return null;
 }
 IEnumerator CheckSpecialMenuReturn(string menu){
  var w=(JohnCityWalking)Field(city,"walking");int phase=w.WalkPhase,x=w.X,y=w.Y,vx=w.ViewX,vy=w.ViewY;uint rng=city.CurrentRandomState;byte[] before=city.Slot7State;
  Check(city.OrdinaryKey(27),"source special menu Esc "+menu);var restore=ParentMenuRestore(menu=="MENU1"?1:4);while(restore.MoveNext())yield return restore.Current;Check(!city.OrdinaryOpen,"parentEsc return afterfinalwait");
  Check(w.Facing==2&&w.WalkPhase==(phase^1)&&w.X==x&&w.Y==y&&w.ViewX==vx&&w.ViewY==vy,"B303 down XOR0280 without displacement "+menu);
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++)Check(after[i]==before[i],"B303 projected return DS "+menu);Check(city.CurrentRandomState==rng,"B303 no new RNG "+menu);
  byte[] c=(byte[])Field(city,"currentIndices"),sprites=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-directional-sprites.bytes"));int count=0;
  for(int py=0;py<384;py++)for(int px=0;px<384;px++){
   int tile=walk[8+(vy+py/16)*96+vx+px/16],at=9252+128*tile,expected=0;
   for(int p=0;p<4;p++)expected|=((walk[at+32*p+2*(py%16)+(px%16)/8]>>(7-px%8))&1)<<p;
   int sx=px-16*(x-vx),sy=py-16*(y-vy);
   if(sx>=0&&sx<32&&sy>=0&&sy<32){int block=2*(sy/16)+sx/16,sp=2560+640*(phase^1)+160*block;int composed=0;for(int p=0;p<4;p++){int i=32*p+2*(sy%16)+(sx%16)/8,bit=7-sx%8;composed|=((((expected>>p)&1)&((sprites[sp+128+i%32]>>bit)&1))|((sprites[sp+i]>>bit)&1))<<p;}expected=composed;}
   Check(c[(48+py)*640+96+px]==expected,"B303 raw map+downplayer pixel "+menu);count++;
  }
  Check(count==147456,"B303 full map count");Debug.Log("PASS FACILITY_B303_RETURN "+menu+"/actualEsc/60E0-down-XOR0280/147456-independent-map-playerpixels/noNPCpublication/DS64K-RNG-position-camera-unchanged/not-fullheap-cursor-certification");
 }
 void MeasureTavernAdmission(byte[] state){
  // Observations only: no guessed A162/style initialization, actor fields, or RNG writes.
  uint rng=city.CurrentRandomState;byte[] before=(byte[])state.Clone();
  var roster=new JohnPortChatRoster(state);Debug.Log("MEASURE FACILITY_TAVERN_ROSTER actual-retained-count="+roster.Count+" sentinel="+roster.Sentinel+" actors="+string.Join(",",Array.ConvertAll(roster.Actors,delegate(int id){return id.ToString();}))+" source2FBA-30A2/no-publication/no-RNG; NOT conversation certification");
  byte[] observed=roster.State;for(int i=0;i<65536;i++)if(i<0x538||i>=0x628)Check(observed[i]==before[i],"source roster write outside120-word538scratch "+i);
  var portraits=new JohnPortChatPortraits(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-chat-portraits.bytes")));
  foreach(int actor in new[]{85,96}){byte[] p=portraits.Portrait(actor);Check(p.Length==5120,"deployed bounded portrait dimensions");for(int i=0;i<p.Length;i++)Check(p[i]<8,"deployed portrait index");p[0]=255;Check(portraits.Portrait(actor)[0]<8,"Player portrait getter clone");}
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++)Check(after[i]==before[i],"portrait admission observation altered DS "+i);Check(city.CurrentRandomState==rng,"portrait observation altered RNG");
  Debug.Log("MEASURE FACILITY_TAVERN_ADMISSION retained-A162="+(state[0xa162]|state[0xa163]<<8)+" retained-8A25="+state[0x8a25]+" source-portraits85-96-loaded/10240indexed-pixels/DS64K-RNG-unchanged; NOT TABLE86-conversation-admission-or-original-mode-initialization-proof");
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityEntranceTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facility10Test")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityDailyReturnTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityExtendedReturnTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facilitySleepReturnTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityClockedStoryTest")>=0)new GameObject("Real facility entrance validation").AddComponent<FacilityEntranceValidation>();}
 IEnumerator Start(){Directory.CreateDirectory(folder);var e=Run();bool ok=true;while(true){bool more=false;try{more=e.MoveNext();}catch(Exception x){ok=false;Debug.LogError("FACILITY_ENTRANCE_FAILED "+x);}if(!ok||!more)break;yield return e.Current;}Debug.Log("FACILITY_ENTRANCE_RESULT pass="+ok+" steps="+steps+" frames="+frames);Application.Quit(ok?0:1);}
 void Capture(string n){var t=ScreenCapture.CaptureScreenshotAsTexture();try{File.WriteAllBytes(Path.Combine(folder,n+".png"),t.EncodeToPNG());frames++;}finally{Destroy(t);}}
 void WalkTo(int tx,int ty){for(int k=0;k<4096;k++){if(city.PlayerX==tx&&city.PlayerY==ty)return;var people=(JohnCityPeople)Field(city,"people");int start=city.PlayerY*96+city.PlayerX,target=ty*96+tx,best=start,dist=999;var prev=new Dictionary<int,int>();var q=new Queue<int>();prev[start]=-1;q.Enqueue(start);int[] dx={0,1,0,-1},dy={-1,0,1,0};while(q.Count>0&&!prev.ContainsKey(target)){int at=q.Dequeue(),x=at%96,y=at/96;int d=Math.Abs(x-tx)+Math.Abs(y-ty);if(at!=start&&d<dist){best=at;dist=d;}for(int i=0;i<4;i++){int nx=x+dx[i],ny=y+dy[i],n=ny*96+nx;if(nx<0||nx>=95||ny<0||ny>=94||prev.ContainsKey(n)||people.Contact(nx,ny,city.CityTime)!=0)continue;int a=walk[8+96*(ny+1)+nx],z=walk[8+96*(ny+1)+nx+1];if(a>=walk[9250]||(z>=walk[9249]&&z<walk[9250])||z>=walk[9251])continue;bool door=false;for(int j=0;j<12;j++)if(walk[9224+2*j]==nx&&walk[9225+2*j]==ny)door=true;if(door)continue;prev[n]=at;q.Enqueue(n);}}int goal=prev.ContainsKey(target)?target:best;Check(goal!=start,"No reachable approach");while(prev[goal]!=start)goal=prev[goal];Check(city.TryCityStep(goal%96-city.PlayerX,goal/96-city.PlayerY),"walk rejected");steps++;}throw new InvalidDataException("4096 realwalk attempts exceeded");}
 IEnumerator Visit(int facility,int[] messages,int[] resources){int x=walk[9224+facility*2],y=walk[9225+facility*2];WalkTo(x,y+1);int activitySequence=city.FacilityActivitySequence,activityTick=city.CityTime;Check(city.TryCityStep(0,-1),"entrance step "+facility);steps++;Check(city.StoryOpen&&city.PlayerX==x&&city.PlayerY==y+1,"visible facility entry "+facility);uint rng=city.CurrentRandomState;int commonDuration=city.PendingFacilityActivityDuration;Check(city.FacilityActivitySequence==activitySequence+1&&city.PendingFacilityActivitySlot==facility&&city.PendingFacilityActivityEnteredTick==activityTick,"one outer activity identity before public work");Check(commonDuration==2+(int)((rng>>16)&0x7fff)%3,"ALL facility entries retain original rand3+2 without fresh draw");int retainedActivity=city.PendingWildcardActivityDuration;if(facility==4||facility==6||facility==8)Check(retainedActivity==2+(int)((rng>>16)&0x7fff)%3,"B81A retains same entry rand3+2 without fresh draw");for(int i=0;i<messages.Length;i++){Check(city.StoryMessage==messages[i],"message order facility="+facility+" actual="+city.StoryMessage.ToString("x"));yield return null;yield return new WaitForEndOfFrame();Capture("facility"+facility+"-"+messages[i].ToString("x"));var music=FindObjectOfType<TitleMusicPlayer>();Check(music!=null&&music.Playing&&music.Fault==null&&music.Resource==resources[i],"resource facility="+facility+" actual="+(music==null?-1:music.Resource));long n=music.MixerNonzero,driverBefore=city.DriverIrqs;yield return new WaitForSecondsRealtime(0.4f);Check(city.DriverIrqs>driverBefore,"application IRQ advances independently of facility music owner");Check(music.MixerNonzero>n+1000,"actual source mixer facility="+facility);Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"modal walking refused");Check(city.AdvanceStory(13),"real next wait");if(facility==4&&i==messages.Length-1){var sourceDraw=new JohnSourceRandom(rng);int value=sourceDraw.Next(0x3fff)|0xc000;Check(city.CurrentRandomState==sourceDraw.State,"slot4 callback exactly one source draw");byte[] state4=city.Slot7State;Check((state4[0xbdc6]|state4[0xbdc7]<<8)==value,"slot4 source BDC6 write");}else Check(city.CurrentRandomState==rng,"dialogue altered career RNG");}Check(!city.StoryOpen,"facility exited");if(facility==3){var native=NativeInitialPort();while(native.MoveNext())yield return native.Current;}if(facility==4){Check(city.OrdinaryOpen&&city.OrdinarySelection==0,"slot4 special callback must run even F8return0");yield return null;yield return new WaitForEndOfFrame();Capture("facility4-original-menu4");byte[] menuState=city.Slot7State;MeasureTavernAdmission(menuState);Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&!city.OrdinaryKey(13),"capital disables MENU4 row1 without deleting row");Check(city.OrdinaryKey(30)&&city.OrdinaryKey(13),"MENU4 row0 submit");var parentChat=ParentMenuRestore(4);while(parentChat.MoveNext())yield return parentChat.Current;Check(!city.OrdinaryNotice&&city.PortChatPhase==JohnPortChatVisit.Phase.Selection,"actualMENU4 row0 opensTABLE86 after796D not oldnotice");var chat=ActualPortChat(menuState);while(chat.MoveNext())yield return chat.Current;byte[] preSleep=city.Slot7State;Check(city.OrdinaryKey(31)&&city.OrdinaryKey(31)&&city.OrdinarySelection==2&&city.OrdinaryKey(13),"MENU4 sleep submit");var parentSleep=ParentMenuRestore(4);while(parentSleep.MoveNext())yield return parentSleep.Current;Check(city.OrdinaryNotice,"MENU4 sleep is not an exit: unimplemented sleep visibly refused");byte[] sleepState=city.Slot7State;for(int j=0;j<65536;j++)Check(preSleep[j]==sleepState[j],"unimplemented sleep altered DS "+j);Check(city.OrdinaryKey(13),"dismiss sleep notice");var exit4=CheckSpecialMenuReturn("MENU4");while(exit4.MoveNext())yield return exit4.Current;Debug.Log("PASS FACILITY_SPECIAL_MENU4 F8-still-dispatched/three-source-rows/capital-disabled/actualTABLE86-FFconversation/Esc-cancel/sleep-notice-DS64K-unchanged/no-fake-business");}if(facility==8&&city.Slot8Phase!=null){yield return null;Check(city.Slot8Phase==JohnSlot8Visit.Phase.Menu,"natural interleaved MENU0");Capture("facility8-interleaved-menu0");Check(city.OrdinaryKey(27),"MENU0 Esc");var restore8=Slot8Restore();while(restore8.MoveNext())yield return restore8.Current;Check(city.Slot8Message==0xa4,"bank source exit A4");Check(city.OrdinaryKey(13)&&!city.OrdinaryOpen,"bank A4 exit ACK");yield return null;}yield return null;yield return new WaitForEndOfFrame();Capture("facility"+facility+"-return");Check(FindObjectOfType<TitleMusicPlayer>().Resource==11,"city music restored");Check(city.FacilityActivitySequence==activitySequence+1&&city.PendingFacilityActivityDuration==commonDuration&&city.PendingFacilityActivitySlot==facility&&city.PendingFacilityActivityEnteredTick==activityTick,"outer activity provenance survives all callbacks and parent menu returns");Debug.Log("PASS FACILITY_ACTIVITY_DURATION slot="+facility+"/same-entry-rand3-plus2/one-identity/retained-across-nested-business/no-extra-draw/no-duration-publication");Debug.Log("PASS FACILITY_ENTRANCE_PLAYER slot="+facility+" waits="+messages.Length+"/realwalk/original-graph-PAT-portrait/actual-mixer/return/no-forced-flags-or-RNG");}
 IEnumerator ActualPortChat(byte[] entry){
  var roster=new JohnPortChatRoster(entry);Check(roster.Count==2&&!roster.Sentinel&&roster.Actors[0]==85&&roster.Actors[1]==96,"natural roster85/96, never injected");Check((entry[0xca4]&1)!=0,"actual retained animated restore");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility4-chat-table86");
  for(int route=0;route<2;route++){
   int actor=roster.Actors[route];Check(city.PortChatPhase==JohnPortChatVisit.Phase.Selection,"realTABLE owner");
   Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.OrdinaryClick(410,110),"TABLE exclusive/unsupportedpointer no fake hit");
   uint rng=city.CurrentRandomState;var expected=new JohnSourceRandom(rng);expected.Next(100);Check(city.OrdinaryKey(route==0?30:28)&&city.OrdinarySelection==route&&city.CurrentRandomState==expected.State,"one shared draw per navigation/Right mapsDown");
   Check(city.OrdinaryKey(13)&&city.PortChatPhase==JohnPortChatVisit.Phase.Selection,"row waits beforecallback");uint restoreRng=city.CurrentRandomState;
   for(int n=0;city.PortChatPhase==JohnPortChatVisit.Phase.Selection&&n<180;n++){Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"restoration excludes city");yield return null;Check(city.CurrentRandomState==restoreRng,"noRNG duringTABLE796D");}
   Check(city.PortChatPhase==JohnPortChatVisit.Phase.GreetingWait&&city.PortChatActor==actor&&city.PortChatTableWaits==13*(route+1),"actor published after13waits");
   byte[] pixels=(byte[])Field(city,"currentIndices");var faces=new JohnPortChatPortraits(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-chat-portraits.bytes")));byte[] face=faces.Portrait(actor);for(int i=0;i<5120;i++)Check(pixels[(248+i/64)*640+176+i%64]==face[i],"actual64x80face actor"+actor+"/"+i);
   yield return new WaitForEndOfFrame();Capture("facility4-chat-"+actor+"-48");uint waitRng=city.CurrentRandomState;Check(!city.OrdinaryKey(65)&&!city.OrdinaryWaitMouse(2),"490Bletter/middle rejected");yield return new WaitForSecondsRealtime(0.45f);Check(city.PortChatPhase==JohnPortChatVisit.Phase.GreetingWait&&city.CurrentRandomState==waitRng,"wait notautoadvance/norandom");
   Check(city.OrdinaryWaitMouse(1)&&city.PortChatPhase==JohnPortChatVisit.Phase.Menu&&city.OrdinarySelection==0,"rightmouseACK48 then4B/menu3 nofallthrough");yield return new WaitForEndOfFrame();Capture("facility4-chat-"+actor+"-menu3");
   Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.OrdinaryKey(31)&&city.OrdinarySelection==0,"BL2 second selectable row and wraps after second not raw3");
   uint beforeInformation=city.CurrentRandomState;var informationRng=new JohnSourceRandom(beforeInformation);int expectedPort=informationRng.Next(8);expectedPort-=Math.Min(informationRng.Next(4),expectedPort);
   Check(city.OrdinaryKey(13)&&city.PortChatPhase==JohnPortChatVisit.Phase.MenuRestore&&city.CurrentRandomState==beforeInformation,"information executes only afterMENU796D");
   for(int n=0;city.PortChatPhase!=JohnPortChatVisit.Phase.InformationWait&&n<180;n++){yield return null;if(city.PortChatPhase==JohnPortChatVisit.Phase.MenuRestore)Check(city.CurrentRandomState==beforeInformation,"noRNG duringinformationMENUrestore");}
   Check(city.PortChatPhase==JohnPortChatVisit.Phase.InformationWait&&city.PortChatInformationPort==expectedPort&&city.CurrentRandomState==informationRng.State,"actual6710 exactsharedrand8-rand4/sourceunsignedmin");byte[] informationState=city.Slot7State;int actorPtr=0x12b6+50*actor;Check(informationState[0xbb38]==actor&&(informationState[0xaeea]|informationState[0xaeeb]<<8)==actorPtr,"actual7A0D wrapper actorwrites");
   yield return new WaitForEndOfFrame();Capture("facility4-chat-"+actor+"-information");Check(!city.OrdinaryKey(65)&&!city.OrdinaryWaitMouse(2),"6710 message490B letter/middle reject");yield return new WaitForSecondsRealtime(0.45f);Check(city.PortChatPhase==JohnPortChatVisit.Phase.InformationWait&&city.CurrentRandomState==informationRng.State,"6710 timeout doesnotadvance-or-drawRNG");
   Check(city.OrdinaryWaitMouse(1)&&city.PortChatPhase==JohnPortChatVisit.Phase.PanelRestore,"6710 rightACK directlyseparatepanel796D");uint returnRng=city.CurrentRandomState;
   for(int n=0;city.PortChatPhase!=JohnPortChatVisit.Phase.Selection&&n<180;n++){yield return null;Check(city.CurrentRandomState==returnRng,"noRNG acrossmenu/panelrestores");}
   Check(city.PortChatPhase==JohnPortChatVisit.Phase.Selection&&city.PortChatMenuWaits==5*(route+1)&&city.PortChatPanelWaits==10*(route+1),"MENU3five/paneltenwaits thenTABLErebuild");
  }
  var hireRoutes=ActualPortHiring();while(hireRoutes.MoveNext())yield return hireRoutes.Current;
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++)if(!(i>=0x538&&i<0x628)&&i!=0xb0a2&&i!=0xbd8c&&i!=0xbd8d&&i!=0xa14c&&i!=0xa14d&&i!=0xa15e&&i!=0xa15f&&i!=0x8a28&&i!=0xbb38&&i!=0xaeea&&i!=0xaeeb)Check(after[i]==entry[i],"chat sourcewritebounds "+i);
  Check(city.OrdinaryKey(27),"cancel rebuiltTABLE");for(int n=0;city.PortChatPhase!=null&&n<180;n++)yield return null;Check(city.PortChatPhase==null&&city.OrdinaryOpen&&city.OrdinarySelection==0&&!city.OrdinaryNotice,"TABLEcancel returnsMENU4");
  Debug.Log("PASS FACILITY_TAVERN_CHAT actualMENU4-TABLE86/roster85-96/sharedpoll100/26selection13waits/two64x80portraits/MSG48-490B-rightACK-7F6E-MSG4B/MENU3BL2/10menu-and20panelwaits/rebuild-cancel/sourceDSbounds/no-injection/no-fake-business");
  Debug.Log("PASS FACILITY_TAVERN_INFORMATION actualMENU3row0/7A0D-BB38-AEEA/6710-rand8-then-rand4-unsignedmin/twoactors-naturalport0/MENU5wait-before-business/actual-original-message-PAT-24pitch/490B-rightACK/panel10wait-TABLErebuild/retained-money-world/hiring-still-pending");
 }
 IEnumerator ActualPortHiring(){
  for(int route=0;route<2;route++){
   int actor=route==0?85:96;byte[] before=city.Slot7State;Check(city.PortChatPhase==JohnPortChatVisit.Phase.Selection,"hiring naturalTABLE");Check(city.OrdinaryKey(route==0?30:28)&&city.OrdinarySelection==route&&city.OrdinaryKey(13),"hiring originalactor selection");
   for(int n=0;city.PortChatPhase==JohnPortChatVisit.Phase.Selection&&n<180;n++)yield return null;
   Check(city.PortChatPhase==JohnPortChatVisit.Phase.GreetingWait&&city.PortChatActor==actor&&city.OrdinaryWaitMouse(1),"hiring selectedactualFFactor/greetingACK");
   Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.OrdinaryKey(13)&&city.PortChatPhase==JohnPortChatVisit.Phase.MenuRestore,"actualrow1 selects7A1DAX0 notnotice");
   for(int n=0;city.PortChatPhase!=JohnPortChatVisit.Phase.Hiring&&n<180;n++)yield return null;
   var hire=city.PortChatHiring;Check(hire!=null&&hire.Stage==JohnPortChatHiringVisit.Phase.PlayerWait&&hire.Message==0x30,"6978 original7ED8player0MSG30");
   byte[] pixels=(byte[])Field(city,"currentIndices");var renderer=new JohnPortChatHiringScreen(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-dialogue-ui.bytes")),File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-chat-hiring.bytes")),File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-facility-entrances.bytes")));byte[] face=renderer.PlayerPortrait();for(int i=0;i<5120;i++)Check(pixels[(72+i/64)*640+120+i%64]==face[i],"actualauthorizedplayer0face5120");
   yield return new WaitForEndOfFrame();Capture("facility4-hiring-"+actor+"-30");uint rng=city.CurrentRandomState;Check(!city.OrdinaryKey(65)&&!city.OrdinaryWaitMouse(2),"hiring490B rejectsletter/middle");yield return new WaitForSecondsRealtime(0.4f);Check(city.CurrentRandomState==rng&&hire.Stage==JohnPortChatHiringVisit.Phase.PlayerWait,"player30timeoutnoRNG");
   Check(city.OrdinaryWaitMouse(1)&&hire.Stage==JohnPortChatHiringVisit.Phase.PlayerRestore,"30ACK startsoriginal144height796D");
   int p=0x12b6+50*actor,expectedMessage=0;var predicted=new JohnSourceRandom(rng);if(before[p+46]!=0)expectedMessage=0x31;else{bool free=false;for(int i=0;i<30;i++)if(before[0x2e1b+i]==255)free=true;if(!free)expectedMessage=0x8c;else{int skill=0,max=0;for(int i=0;i<7;i++)if(before[p+28+i]>max){max=before[p+28+i];skill=i;}int candidate=unchecked((short)((before[p+36]+before[p+37])*before[p+28+skill])),player=before[0xc2ce]|before[0xc2cf]<<8;int weight=unchecked((short)((before[player+36]+before[player+37])*before[player+28+skill]));int relation=before[0x125a+14*before[0x12b5]+13];int threshold=unchecked((ushort)(weight+unchecked((short)(weight*relation))/10));expectedMessage=unchecked((ushort)(predicted.Next(20)+candidate))>=threshold?0x91:0x8e;if(expectedMessage==0x8e)predicted.Next(3);}}
   for(int n=0;hire.Stage==JohnPortChatHiringVisit.Phase.PlayerRestore&&n<180;n++){yield return null;if(hire.Stage==JohnPortChatHiringVisit.Phase.PlayerRestore)Check(city.CurrentRandomState==rng,"noRNGacrossplayer796D");}
   Check(hire.PlayerRestoreWaits==10&&hire.Message==expectedMessage,"original10wait-before-682D-weighted-rand20actualbranch");
   if(expectedMessage==0x8e){Check(hire.Stage==JohnPortChatHiringVisit.Phase.Choice,"realofferYesNo");yield return new WaitForEndOfFrame();Capture("facility4-hiring-"+actor+"-offer");Check(city.OrdinaryKey(29)&&hire.ChoiceSelection==1&&city.OrdinaryKey(13),"visibleNo noforcedhire");for(int n=0;hire.Stage==JohnPortChatHiringVisit.Phase.ChoiceRestore&&n<180;n++)yield return null;Check(hire.ChoiceRestoreWaits==4&&hire.Message==0x8f,"No4waitbeforeMSG8F");}else Check(city.CurrentRandomState==predicted.State&&hire.Stage==JohnPortChatHiringVisit.Phase.ResponseWait,"actualrefusalexactRNG/sourcegate-notforced");
   yield return new WaitForEndOfFrame();Capture("facility4-hiring-"+actor+"-response");rng=city.CurrentRandomState;Check(!city.OrdinaryKey(65)&&!city.OrdinaryWaitMouse(2),"hire-response490Bnegativekeys");Check(city.OrdinaryWaitMouse(1)&&city.PortChatPhase==JohnPortChatVisit.Phase.PanelRestore&&!hire.Hired,"responseACKouterpanelreturn-no-fakehire");for(int n=0;city.PortChatPhase!=JohnPortChatVisit.Phase.Selection&&n<180;n++){yield return null;Check(city.CurrentRandomState==rng,"noRNGouterhiringpanelrestore");}
   Check(city.PortChatPhase==JohnPortChatVisit.Phase.Selection,"hiringcallbackreturnsTABLE");byte[] after=city.Slot7State;for(int i=0;i<65536;i++)if(!(i>=0x538&&i<0x628)&&i!=0xb0a2&&i!=0xbd8c&&i!=0xbd8d&&i!=0xa14c&&i!=0xa14d&&i!=0xa15e&&i!=0xa15f&&i!=0x8a28&&i!=0xbb38&&i!=0xaeea&&i!=0xaeeb)Check(after[i]==before[i],"naturalhire-refusal-orNo-no-economic-fleet-worldmutation");Debug.Log("MEASURE FACILITY_HIRING actor="+actor+" originalMessage="+expectedMessage.ToString("x")+" actualResponse="+hire.Message.ToString("x")+" hired=False/no-forced-eligibility");
  }
  Debug.Log("PASS FACILITY_TAVERN_HIRING actualMENU3row1/7A1D-AX0/85-96/7ED8authorizedplayer0-MSG30/10player796Dwaits-before-682D/sourceweightedLOW16-rand20-branch/no-forced-eligibility/490B-response/panelreturn-TABLE/sourceDSbounds; natural-refusal-orNo-only-not-Yeshire-certification");
 }
 IEnumerator NativeInitialPort(){
  Check(city.NativePortOpen&&city.OrdinaryOpen&&!city.StoryOpen,"initial3 source-return1 opens actual native8993 MENU9");
  var owner=(JohnNativePortVisit)Field(city,"nativePort");byte[] ds=city.Slot7State;uint rng=city.CurrentRandomState;
  // Independent original2F43 scan of ACTUAL retainedDS, not a fixture count.
  int expectedRoster=1;for(int ship=0;ship<10;ship++)if(ds[0x52ef+30*ship]==ds[0x12b5]){expectedRoster=0;break;}
  for(int slot=0;slot<30;slot++){int actor=ds[0x2e1b+slot];if(actor!=255&&ds[0x12e4+50*actor]>2)expectedRoster++;}
  Check(owner.RosterCount==expectedRoster&&!owner.WaitingHint&&owner.DisabledMask==3,"actual John source2F43/admission/capital/noactive mask3 not forced");
  Check(ds[0xde6]==1&&ds[0xde7]==0&&ds[0xcd6]==0,"DE6suppression notscript0/nativeflag unchanged");
  Debug.Log("JOHN_NATIVE_PORT_SOURCE_ROSTER actual="+expectedRoster+"/ten52D4-detailcaptains+30crew/original2F43/no-fixturecount");
  int stored=0,free=0,active=0,fleet=ds[0xc2d4]|ds[0xc2d5]<<8;
  for(int ship=0;ship<10;ship++)if((ds[(fleet+0x2b+9*ship+8)&65535]&0x30)==0x10)active++;
  for(int ship=10;ship<40;ship++){int bits=ds[0x572a+9*ship+8]&0x30;if(ds[0x52ef+30*ship]==(ds[0xcae]|0x80)&&bits==0x10)stored++;if(bits!=0x10&&bits!=0x20)free++;}
  Debug.Log("JOHN_NATIVE_STORAGE_SOURCE_MEASUREMENT actualDS/active="+active+"/stored-currentport="+stored+"/free-extended="+free+"/no-inventory-injection-or-blanket-disable");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility3-native-menu9");
  Check(!city.OrdinaryKey(13)&&city.OrdinaryClick(500,160)&&!city.OrdinaryNotice,"actual disableddeparture no callback/eligibilityoverride");
  Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&!city.OrdinaryKey(13),"native supply disabled until actualship");
  Check(city.OrdinaryKey(31)&&city.OrdinarySelection==2&&city.OrdinaryKey(13)&&city.StoragePhase==JohnPortStorageVisit.Phase.Palette&&!city.OrdinaryNotice,"native row2 source871B connected notnotice");
  for(int i=0;city.StoragePhase==JohnPortStorageVisit.Phase.Palette&&i<180;i++){Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.OrdinaryKey(13),"palette exclusiveowner");yield return null;}
  Check(city.StoragePhase==JohnPortStorageVisit.Phase.Menu,"sourcepalette completed beforeMENU8");var visit=(JohnPortStorageVisit)Field(city,"storageVisit");Check(visit.ChangedPasses==visit.CompletedPaletteWaits&&visit.ChangedPasses>0,"sourceeachpalettepassincludinglastwait");
  byte[] inventory=city.Slot7State;Check((inventory[0xb068]|inventory[0xb069]<<8)==5&&inventory[0xb066]==0,"actualsourceemptyinventory capacity5 notfreecount30");
  yield return new WaitForEndOfFrame();Capture("facility3-storage-menu8");
  Check(city.OrdinaryKey(13)&&city.StoragePhase==JohnPortStorageVisit.Phase.RestoreMenu,"row0 sourceMENU8 sevenpairrestorebeforecallback");
  for(int i=0;city.StoragePhase==JohnPortStorageVisit.Phase.RestoreMenu&&i<180;i++)yield return null;
  Check(city.StoragePhase==JohnPortStorageVisit.Phase.Menu,"noactive row0 sourceearlyreturnafterselectorrestore");
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(13),"row1 selected");
  for(int i=0;city.StoragePhase==JohnPortStorageVisit.Phase.RestoreMenu&&i<180;i++)yield return null;
  Check(city.StoragePhase==JohnPortStorageVisit.Phase.RefusalWait&&!city.OrdinaryNotice,"row1 originalMSG11B notfakebusiness");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility3-storage-original11b");
  Check(!city.OrdinaryKey(65)&&!city.OrdinaryKey(49)&&city.StoragePhase==JohnPortStorageVisit.Phase.RefusalWait,"source59D7 rejects letters andnonzero-unacceptedkeys");
  var wait=(JohnWaitIndicator)Field(visit,"waitIndicator");Check(wait!=null,"actualsource20B0 waitindicatorowner");
  for(int i=0;wait.Toggles==0&&i<180;i++)yield return null;Check(wait.Toggles>0,"5A1B4 count24 IRQ timeout toggles originalbitmap");
  Check(city.OrdinaryKey(32)&&city.StoragePhase==JohnPortStorageVisit.Phase.Menu,"requestedSpace mapsoriginalEnter notallnonzero");
  Debug.Log("PASS FACILITY_STORAGE_WAIT source490B20B0/5A1B4-times6-F1-24/59D7-letters-and-digit1-rejected/SpaceEnter-adapter/actualtimeout-toggle");
  Check(!city.OrdinaryWaitMouse(0),"menu pointer mustnotacknowledge aswait");
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(13),"repeatrow1 for507Eack");
  for(int i=0;city.StoragePhase==JohnPortStorageVisit.Phase.RestoreMenu&&i<180;i++)yield return null;
  Check(city.StoragePhase==JohnPortStorageVisit.Phase.RefusalWait&&!city.OrdinaryWaitMouse(2),"mousemiddle notsource507E");
  Check(city.OrdinaryWaitMouse(1)&&city.StoragePhase==JohnPortStorageVisit.Phase.Menu&&city.OrdinarySelection==0,"original507E rightbuttonack noMENU8fallthrough");
  Debug.Log("PASS FACILITY_STORAGE_MOUSE source507E-rightbutton/letter-rejection-retained/waitonly/middle-and-menu-refusal/no-menu-fallthrough");
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(31)&&city.OrdinaryKey(13),"row2 selected");
  for(int i=0;city.StoragePhase==JohnPortStorageVisit.Phase.RestoreMenu&&i<180;i++)yield return null;
  Check(city.StoragePhase==JohnPortStorageVisit.Phase.Menu,"noactive row2 originalearlyreturnafterselectorrestore");
  Check(city.OrdinaryKey(27)&&city.StoragePhase==JohnPortStorageVisit.Phase.RestoreMenu,"sourceEsc timed796D menubeforepanel");
  for(int i=0;city.StoragePhase!=null&&i<180;i++){Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"restore exclusiveowner");yield return null;}
  Check(city.StoragePhase==null&&city.NativePortOpen&&!city.OrdinaryNotice,"original871B AX0 backMENU9");Check(visit.RestoreWaits==((ds[0xca4]&1)!=0?9:0)&&visit.MenuRestoreWaits==((ds[0xca4]&1)!=0?35:0),"sourcefive7pairMENU8and9panelwaits includinglast");
  var restoredPalettes=new JohnPortPaletteState(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-palettes.bytes")));byte[] goal=restoredPalettes.CityTarget(city.CityTime),returned=city.Slot7State;for(int i=0;i<48;i++)Check(returned[0xbcd6+i]==goal[i]&&returned[0x8c36+i]==goal[i],"actual8EBCblack-redraw-convergencebeforeMENU9 "+i);
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++){bool scratch=(i>=0x538&&i<0x588)||(i>=0xb062&&i<0xb06f)||(i>=0x8c36&&i<0x8c66)||(i>=0xbcd6&&i<0xbd06)||i==0xa14c||i==0xa14d;if(!scratch)Check(after[i]==ds[i],"storage originalwritebounds "+i);}
  Check(city.CurrentRandomState==rng&&city.OrdinaryKey(27)&&!city.NativePortOpen&&!city.OrdinaryOpen,"native menuEsc city/sharedRNGnohiddenreset");
  for(int i=0;Field(city,"cityPaletteReturn")!=null&&i<180;i++){Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"cityouterpalette nohiddenwalking/RNG");yield return null;}
  Check(Field(city,"cityPaletteReturn")==null&&city.Slot7State[0xa14c]==0&&city.Slot7State[0xa14d]==0,"original selectorclearsmask/citycolorreturn");
  Debug.Log("PASS FACILITY_NATIVE_PORT initial3-return1/actual8993-source2F43-roster/DE6word1/capital-mask3/noactive-disabled-departure-supply/source871B-MENU8/MSG11B490B/palette-five7-and9stripwaits/8EBC-black-redraw-converge/sourceDSbounds/exclusive/Esc-city/no-forced-story-eligibility-RNG");
 }
 void CheckActivityInputExcluded(){
  uint rng=city.CurrentRandomState;byte[] before=city.Slot7State;
  Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.TryTalkToNpc(),"B41A/B332 excludes walking-idle-talk including finalframe");
  Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(520,176)&&!city.OrdinaryWaitMouse(0)&&!city.OrdinaryPointer(520,176,true),"B41A/B332 excludes ordinary keyboard-mouse-slider");
  Check(!city.PollTradeMenu(false,false,13)&&!city.AdvanceStory(13)&&!city.CloseDialogue(13)&&!city.OpenOperationMenu(0),"B41A/B332 excludes trade-story-dialogue-rightmenu");
  Check(!city.OperationKey(13)&&!city.OperationClick(520,176)&&!city.SystemKey(13),"B41A/B332 operation and system APIs refused");city.OpenSystemMenu();Check(!city.SystemMenuOpen&&city.CurrentRandomState==rng,"B41A/B332 F10 refused/no inputRNG");byte[] after=city.Slot7State;for(int i=0;i<65536;i++)Check(before[i]==after[i],"B41A input calls cannot mutate latestDS "+i);
 }
 IEnumerator ClockedFacilityReturns(){
  var expectedInputs=new JohnPortDailyInputs(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-daily-inputs.bytes")));byte[] raw=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-daily-inputs.bytes"));
  bool extended=Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityExtendedReturnTest")>=0,story=Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityClockedStoryTest")>=0;int[] facilities=story?new[]{5,2,3,4,1,1,6,8,9,7,8,1,7,2}:extended?new[]{5,2,3,4,6,8,9}:new[]{5,2,3,4};
  int total=0,index=0,overnights=0,anchor=24;foreach(int facility in facilities){
   if(story&&index==13&&(city.CityTime<12||city.CityTime>=60)){
    int beforeDay=city.Slot7State[0x534];var accommodation=ActualAccommodation(expectedInputs);while(accommodation.MoveNext())yield return accommodation.Current;
    Check(city.Slot7State[0x534]==beforeDay+1&&city.CityTime==24,"source hours require genuine overnight, never forced time");overnights++;anchor=24;total=0;
   }
   int x=walk[9224+facility*2],y=walk[9225+facility*2];WalkTo(x,y+1);int start=city.CityTime,sequence=city.FacilityActivitySequence,completed=city.CompletedFacilityActivities;
   Check(city.TryCityStep(0,-1)&&city.StoryOpen,"actualclocked facilityentry "+facility);steps++;int duration=city.PendingFacilityActivityDuration;Check(duration>=2&&duration<=4&&city.FacilityActivitySequence==sequence+1,"retained sourceentry draw identity");
   city.OpenSystemMenu();Check(city.SystemMenuOpen,"F10 suspends active original story");uint overlaySeed=city.CurrentRandomState;int overlayMessage=city.StoryMessage;Check(!city.AdvanceStory(13)&&city.StoryMessage==overlayMessage&&city.CurrentRandomState==overlaySeed&&!city.PortActivityReturning,"direct public ACK cannot complete behind systemoverlay");city.CloseSystemMenu();
   int pages=0;while(city.StoryOpen){Check(++pages<(story?40:12),"boundedinitial originalmessages");
    if(story){int wanted=-1;if(index==4)wanted=0x37+pages;else if(index==5)wanted=0x37;else if(index==11)wanted=0x3f+pages;else if(index==12)wanted=pages;else if(index==13)wanted=0x7f+pages;if(wanted>=0)Check(city.StoryMessage==wanted,"source connected story page index="+index+" page="+pages);}
    yield return null;uint seed=city.CurrentRandomState;Check(city.AdvanceStory(13),"actual original facilitywait ACK");
    if(facility==4&&!city.StoryOpen){var menuRandom=new JohnSourceRandom(seed);int word=menuRandom.Next(0x3fff)|0xc000;byte[] ds=city.Slot7State;Check(city.CurrentRandomState==menuRandom.State&&(ds[0xbdc6]|ds[0xbdc7]<<8)==word,"source8FA4-8FAF MENU4 ONE rand3FFF/ORC000 not weather or duration redraw");}
    else Check(city.CurrentRandomState==seed,"message ACK not a weather or duration draw");
   }
   if(facility==3||facility==4){Check(city.OrdinaryOpen&&!city.PortActivityReturning&&city.CompletedFacilityActivities==completed&&city.CityTime==start,"script-to-parent menu is NOT completed outeractivity");
    Check(city.OrdinaryKey(31)&&city.OrdinaryKey(30),"real parentmenu navigation");Check(city.FacilityActivitySequence==sequence+1&&city.PendingFacilityActivityDuration==duration,"parentmenu retains SAME outerduration");Check(city.OrdinaryKey(27),"real parentmenu Esc");
    int parentFrames=0;while(city.ParentMenuRestoring){Check(++parentFrames<180,"MENU4 final796D timeout");yield return null;}
   }
   if(story&&city.Slot8Phase!=null){
    Check(facility==8&&city.Slot8Phase==JohnSlot8Visit.Phase.Menu&&!city.PortActivityReturning,"post07 source9511 bank is nested business, not terminal");
    yield return null;Check(city.OrdinaryKey(27),"real bank Esc before outerreturn");int bankFrames=0;while(city.Slot8Phase==JohnSlot8Visit.Phase.MenuRestore){Check(++bankFrames<180,"bank parent796D timeout");yield return null;}
    Check(city.Slot8Phase==JohnSlot8Visit.Phase.Wait&&city.Slot8Message==0xa4&&!city.PortActivityReturning,"source bank MSGA4 before terminal");yield return null;Check(city.OrdinaryKey(13),"original bank finalA4 ACK");
   }
   Check(city.PortActivityReturning&&!city.OrdinaryOpen&&city.CompletedFacilityActivities==completed,"terminal starts common B41A owner instead of directcity");
   Check(city.ActivityCityRedraws==2&&city.ActivityFirstRedrawTick==start&&city.ActivitySecondRedrawTick==start+duration,"actual firstB303 before and secondB303 after retainedduration");
   byte[] expected=city.Slot7State;var oracle=new JohnSourceRandom(city.CurrentRandomState);bool singleChanged=false;for(int i=0;i<48;i++)singleChanged|=expected[0xbcd6+i]!=expected[0x8c36+i];
   for(int cursor=start;cursor<start+duration;cursor++){expected[0xc2ea]=(byte)cursor;expected=expectedInputs.StepFleet(expected,oracle.Next);}expected[0x535]=(byte)(start+duration);
   int fleet=expected[0xc2d4]|expected[0xc2d5]<<8,wx=unchecked((short)(expected[fleet]|expected[fleet+1]<<8)),wy=unchecked((short)(expected[fleet+2]|expected[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=raw[12310+cell];
   if((expected[0xcb3]&15)!=0)expected[0xcb1]=(byte)((expected[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+oracle.Next(2),7),turn=oracle.Next(3)-1,quarter=oracle.Next(5)/4;expected[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}expected[0xcb2]=raw[12760+cell];expected[0xcb3]&=240;
   int polls=0;while(city.PortActivityReturning){Check(++polls<600&&city.PortActivityBlocker==null,"actual commonreturn timeout or source implementationlimit: "+city.PortActivityBlocker);CheckActivityInputExcluded();yield return null;}
   CheckActivityInputExcluded();Check(city.CompletedFacilityActivities==sequence+1&&city.DailyFleetCursor==start+duration&&city.CityTime==start+duration&&city.DailyCyclePhase==JohnPortDayCycle.Phase.Activity,"real persistent cursor completes before admitting nextactivity");
   byte[] after=city.Slot7State;for(int i=0;i<65536;i++)if(i!=0xa4aa&&!(i>=0x8c36&&i<0x8c66)&&!(i>=0xbcd6&&i<0xbd06))Check(after[i]==expected[i],"actual latestchild+orderedfleets+independentweather DS "+i.ToString("x"));
   Check(after[0xa4aa]==(singleChanged?1:0),"real nextB332 one99C5 result then convergence");byte[] goal=new JohnPortPaletteState(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-palettes.bytes"))).CityTarget(city.CityTime);for(int i=0;i<48;i++)Check(after[0x8c36+i]==goal[i]&&after[0xbcd6+i]==goal[i],"actual completed nextB332 palette "+i);
   Check(city.CurrentRandomState==oracle.State,"real shared RNG sourcefleet draws then independentweather2-3-5/no-reseed");yield return null;yield return new WaitForEndOfFrame();Check(FindObjectOfType<TitleMusicPlayer>().Resource==11,"B516 citymusic during and after commonreturn");Capture("clocked-return-"+facility+(story?"-"+index:""));total+=duration;
   if(story){if(index==4)Check(pages==7&&city.Slot7State[0xcd6]==0x10,"initialstory sevenpages sets flag4");if(index==9)Check(pages==33&&city.Slot7Complete&&city.Slot7State[0xcd6]==0x11,"event07 continuous original33pages");if(index==11)Check(pages==23&&city.Event09Complete&&city.Slot7State[0xcd6]==0x31&&city.Money==1000,"event09 continuous23pages money1000");if(index==12)Check(pages==17&&city.Event10Complete&&city.Slot7State[0xcd6]==0x33,"event10 continuous17pages");if(index==13)Check(pages==4&&city.Event11Complete&&city.Slot7State[0xcd6]==0x3b&&city.Slot7State[0x2ea9]==16,"event11 originalship10 continuous4pages");}index++;
   Debug.Log("PASS FACILITY_CLOCKED_RETURN slot="+facility+" start="+start+" duration="+duration+" cursor="+city.DailyFleetCursor+" polls="+polls+"/actualnormalcareer/latestchild/twoB303/sharedfleet-weatherRNG/realB332IRQ/finalframe-input-exclusion/no-calendar");
  }
  Check(city.CompletedFacilityActivities==facilities.Length+overnights&&city.DailyFleetCursor==anchor+total,"genuine connected outeractivities/persistent anchor including real accommodation");Debug.Log("PASS FACILITY_CLOCKED_RETURNS "+(story?"fourteen":extended?"seven":"four")+"actual-port-activities/nestedMENU9-MENU4-not-terminal/no-time-or-eligibility-forcing; NOT sleep-dayreturn-calendar-or-naturalexpiry");
  if(story&&Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityPostShipPortTest")>=0){var port=ActualPostShipPort(expectedInputs);while(port.MoveNext())yield return port.Current;}
  if(story&&Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityServiceRefusalTest")>=0){var poor=ActualServiceRefusal(expectedInputs);while(poor.MoveNext())yield return poor.Current;}
  if(story&&Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityReadablePurchaseTest")>=0){var purchase=ActualReadablePurchase();while(purchase.MoveNext())yield return purchase.Current;}
  if(story&&Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityNaturalBookingTest")>=0){var booking=ActualNaturalBooking(expectedInputs);while(booking.MoveNext())yield return booking.Current;}
 }
 IEnumerator ActualServiceRefusal(JohnPortDailyInputs expectedInputs){
  Check(city.Event11Complete&&city.Money==1000,"poor-service starts genuine story wallet1000, no force");
  var enter=NaturalServiceEntry();while(enter.MoveNext())yield return enter.Current;int paid=1;
  while(true){
   Check(city.ServiceOwner!=null&&city.ServiceOwner.Stage==JohnServiceVisit.Phase.Menu,"paid service MENU0E before genuine Esc");
   yield return null;Check(city.OrdinaryKey(27),"paid service rootEsc");var close=ServiceRestore();while(close.MoveNext())yield return close.Current;
   Check(city.ServiceOwner==null&&city.OrdinaryOpen,"same parent after paid service");yield return null;
   while(city.OrdinarySelection!=4)Check(city.OrdinaryKey(31),"parent row4 for next real fee");Check(city.OrdinaryKey(13),"next service row4");
   for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"next service parent restore");yield return null;}
   Check(city.ServiceOwner!=null&&city.ServiceOwner.MessageId==0x92,"each actual fee starts92");yield return null;
   if(city.Money<10)break;
   uint before=city.Money;Check(paid<100&&city.OrdinaryKey(13)&&city.Money==before-10,"natural repeated source fee10, no wallet injection");paid++;
  }
  Check(paid==100&&city.Money==0,"100 real source fees deplete genuine1000 to0");var owner=city.ServiceOwner;byte[] state=owner.State();uint seed=city.CurrentRandomState;
  Capture("natural-service-poor-92");Check(!city.OrdinaryWaitMouse(2)&&!city.OrdinaryKey(65)&&city.CurrentRandomState==seed,"poor92 source490B rejects middle/letter without RNG");Check(city.OrdinaryWaitMouse(0)&&owner.MessageId==0x93&&owner.RefusalOwner!=null,"poor92 leftmouseAPI ACK enters9076 and93 instead of throwing");
  Check(owner.RefusalOwner.Speaker==69&&city.CurrentRandomState==seed,"genuine actor69 fixed31 refusal no extra portrait RNG");
  byte[] refused=owner.State();for(int i=0;i<65536;i++)Check(refused[i]==state[i],"actual poor noDS charge before93ACK "+i);
  yield return null;yield return new WaitForEndOfFrame();Capture("natural-service-poor-93");Check(!city.OrdinaryWaitMouse(2)&&!city.OrdinaryKey(65)&&city.CurrentRandomState==seed,"poor93 source490B rejects middle/letter without RNG");Check(city.OrdinaryWaitMouse(1)&&owner.Busy,"actual93 rightmouseAPI ACK starts796D");
  for(int n=0;city.ServiceOwner!=null;n++){Check(n<240&&city.Money==0&&!city.OrdinaryKey(13)&&!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"poor796D exclusive no duplicate keyboard or mouse input");yield return null;}
  Check(owner.RefusalOwner.RestoreWaits==10&&owner.Stage==JohnServiceVisit.Phase.Finished&&city.CurrentRandomState==seed,"poor10 restoration waits finish without RNG");
  refused=owner.State();for(int i=0;i<65536;i++)Check(refused[i]==state[i],"actual poor allDS unchanged after796D "+i);
  yield return null;yield return new WaitForEndOfFrame();Capture("natural-service-poor-parent");
  // Reuse the genuinely depleted wallet for7701's distinct exact-zero branch.
  yield return null;while(city.OrdinarySelection!=5)Check(city.OrdinaryKey(31),"natural zero-wallet row5");Check(city.OrdinaryKey(13),"actual row5 poor callback");
  for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"row5 poor parent796D");yield return null;}
  var poorGame=city.Row5Owner;Check(poorGame!=null&&poorGame.Stage==JohnFacility1Row5Visit.Phase.PoorWait&&city.Money==0&&poorGame.OpeningOwner==null,"7701 zero-wallet direct3F2 not game selector or blackscreen");
  byte[] poorState=poorGame.State;uint poorSeed=city.CurrentRandomState;yield return new WaitForEndOfFrame();Capture("natural-row5-poor-3f2");yield return null;
  Check(!city.OrdinaryKey(65)&&!city.OrdinaryWaitMouse(2)&&city.CurrentRandomState==poorSeed&&city.OrdinaryWaitMouse(1)&&poorGame.Busy,"3F2 rejects letter-middle but source507E rightmouse ACK then lower796D");
  for(int n=0;city.Row5Owner!=null;n++){Check(n<240&&!city.OrdinaryKey(13)&&!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1)&&city.Money==0&&city.CurrentRandomState==poorSeed,"7701 poor exclusive restoration keyboard-and-mouse exclusion noRNG");yield return null;}
  Check(poorGame.PoorRestoreWaits==10&&poorGame.Stage==JohnFacility1Row5Visit.Phase.Finished,"7701 poor tenwaits then originalparent");byte[] poorAfter=poorGame.State;for(int i=0;i<65536;i++)Check(poorAfter[i]==poorState[i],"actual7701 poor businessDS immutable "+i);
  yield return null;yield return new WaitForEndOfFrame();Capture("natural-row5-poor-parent");
  Debug.Log("PASS FACILITY_NATURAL_ROW5_POOR genuine100-sourcefees-wallet0/7701-direct3F2-generatedFF/noGRAPH1B-or-game/strictACK-796D10/full65536DS-exactRNG/noForce; source507E-rightmouse-ACK/middle-refusal/restore-bothbuttons-excluded; portrait-opening independently component-tested; API injection NOT physical OS mouse");
  var exit=NaturalServiceExit(expectedInputs,true);while(exit.MoveNext())yield return exit.Current;
  Debug.Log("PASS FACILITY_NATURAL_SERVICE_REFUSAL genuine-story1000-to0-via100-real10-fees/92ACK-9076-actual69-93ACK/796D10/full65536DS-nocharge/exactRNG/parent-commonreturn/noForce; NOT high-actor or empty-roster actualPlayer");
  Debug.Log("PASS FACILITY_SERVICE_REFUSAL_MOUSE source92-93-490B-59D7-507E/92left-93rightAPI-ACK/middle-letter-refused/796D-bothbuttons-excluded/full65536DS-exactRNG-nocharge; API injection NOT physical OS mouse");
 }
 IEnumerator ActualReadablePurchase(){
  Check(city.Event11Complete&&city.Money==1000,"natural story wallet/ship before purchase, no force");
  WalkTo(41,60);Check(city.TryCityStep(0,-1)&&city.TradeOpen,"real trade entrance");steps++;
  byte[] state=city.Slot7State,log=city.TradeLogState;uint seed=city.CurrentRandomState;var random=new JohnSourceRandom(seed);int polls=city.TradeMenuPolls;
  Check(city.PollTradeMenu(false,false,13)&&city.BuyIntroWaiting,"real buy callback");random.Next(100);polls++;
  Check(city.PollTradeMenu(false,false,27)&&city.BuyGoodsPending,"real intro ACK");
  Check(city.CurrentRandomState==random.State&&city.TradeMenuPolls==polls,"intro no additional RNG");
  Func<string,byte[]> bank=name=>File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity",name));
  var font=new JohnInformationAsciiFallback(bank("windows-information-ascii.bytes"),true);
  var expected=new JohnBuyPresentation(new JohnPostedPurchaseSnapshot(state,log),bank,font.Glyph,24);expected.Open((byte[])Field(city,"currentIndices"));
  int[] keys={13,27,13,13,49,13};
  for(int j=0;j<keys.Length;j++){
   bool generic=expected.GenericPollRequired;Check(city.PollTradeMenu(false,false,keys[j])&&expected.Key(keys[j]),"real purchase key"+j);
   if(generic){random.Next(100);polls++;}
   if(expected.Flow.Stage==JohnBuyFlowStage.ShipTable&&!expected.GenericPollRequired)expected.ContinuePostedControls();
   Check(city.BuyStage==expected.Flow.Stage&&city.CurrentRandomState==random.State&&city.TradeMenuPolls==polls,"purchase exact ordered RNG and phase"+j);
   byte[] actual=city.Slot7State,desired=expected.Flow.Snapshot.State(),actualLog=city.TradeLogState,desiredLog=expected.Flow.Snapshot.TradeLogState();
   for(int i=0;i<65536;i++)Check(actual[i]==desired[i],"purchase fullDS "+j+"/"+i);for(int i=0;i<768;i++)Check(actualLog[i]==desiredLog[i],"purchase full log"+i);
  }
  Check(city.Money==964&&city.Slot7State[0x52ea]==11&&city.Slot7State[0x52e0]==1,"natural first purchase36 good11 quantity1");
  CheckMoneyRaster(964,"natural-purchase");
  yield return new WaitForEndOfFrame();Capture("natural-readable-purchase-committed");
  // Capturing a generic phase legitimately advances empty menu polls.
  while(polls<city.TradeMenuPolls){random.Next(100);polls++;}Check(city.CurrentRandomState==random.State,"purchase capture idle RNG");
  Check(city.PollTradeMenu(false,false,27)&&city.BuyStage==null,"goods Esc returns actual MENU6");random.Next(100);polls++;
  Check(city.PollTradeMenu(false,false,27)&&!city.TradeOpen&&city.PortActivityReturning,"MENU6 Esc genuine commonreturn");random.Next(100);polls++;
  Check(city.CurrentRandomState==random.State,"purchase exit RNG");
  byte[] returned=city.Slot7State;int from=city.DailyFleetCursor,to=city.CityTime;Check(to>from&&to-from>=2&&to-from<=4,"purchase retained activity duration");
  string root=Path.Combine(Application.streamingAssetsPath,"OriginalCity");byte[] raw=File.ReadAllBytes(Path.Combine(root,"john-port-daily-inputs.bytes"));
  var inputs=new JohnPortDailyInputs(raw);bool changed=false;for(int i=0;i<48;i++)changed|=returned[0xbcd6+i]!=returned[0x8c36+i];
  for(int cursor=from;cursor<to;cursor++){returned[0xc2ea]=(byte)cursor;returned=inputs.StepFleet(returned,random.Next);}returned[0x535]=(byte)to;
  int fleet=returned[0xc2d4]|returned[0xc2d5]<<8,wx=unchecked((short)(returned[fleet]|returned[fleet+1]<<8)),wy=unchecked((short)(returned[fleet+2]|returned[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=raw[12310+cell];
  if((returned[0xcb3]&15)!=0)returned[0xcb1]=(byte)((returned[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+random.Next(2),7),turn=random.Next(3)-1,quarter=random.Next(5)/4;returned[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}returned[0xcb2]=raw[12760+cell];returned[0xcb3]&=240;
  int wait=0;while(city.PortActivityReturning){Check(++wait<600&&city.PortActivityBlocker==null,"purchase commonreturn bounded");CheckActivityInputExcluded();yield return null;}
  byte[] final=city.Slot7State;for(int i=0;i<65536;i++)if(i!=0xa4aa&&!(i>=0x8c36&&i<0x8c66)&&!(i>=0xbcd6&&i<0xbd06))Check(final[i]==returned[i],"purchase return fullDS "+i);
  Check(city.CurrentRandomState==random.State&&city.DailyFleetCursor==to&&city.CityTime==to,"purchase return fleet/weather exact ordered RNG and cursor");Check(final[0xa4aa]==(changed?1:0),"purchase nextB332 singlepass");
  byte[] goal=new JohnPortPaletteState(File.ReadAllBytes(Path.Combine(root,"john-port-palettes.bytes"))).CityTarget(to);for(int i=0;i<48;i++)Check(final[0x8c36+i]==goal[i]&&final[0xbcd6+i]==goal[i],"purchase return palette");
  Debug.Log("PASS FACILITY_READABLE_PURCHASE_RETURN full65536DS-projection/ordered-fleet-and-independent-weather-RNG/retained2to4-duration/nextB332-palette/input-exclusion/noForce");
  yield return null;Check(city.Money==964&&!city.TradeOpen,"purchase retained wallet after commonreturn");CheckMoneyRaster(964,"natural-purchase-return");Capture("natural-readable-purchase-return");
  Debug.Log("PASS FACILITY_READABLE_PURCHASE natural-story1000-to964/good11-quantity1/full65536DS-768log-component-oracle/exactordered-menuRNG/independent-money2560pixels/genuine-commonreturn/noForce; component transaction oracle not independent arithmetic oracle");
 }
 IEnumerator ActualPostShipPort(JohnPortDailyInputs expectedInputs){
  Check(city.Event11Complete&&city.Slot7State[0xcd6]==0x3b,"natural postship flag3B; never clear bit4");
  int x=walk[9224+6],y=walk[9225+6];WalkTo(x,y+1);int start=city.CityTime,completed=city.CompletedFacilityActivities;byte[] entryState=city.Slot7State;
  Check(city.TryCityStep(0,-1)&&city.StoryOpen&&city.StoryMessage==0x88,"natural3B enters original port88");steps++;
  int duration=city.PendingFacilityActivityDuration;Check(duration>=2&&duration<=4&&start+duration<70,"postship port retained duration/same-day oracle");
  string root=Path.Combine(Application.streamingAssetsPath,"OriginalCity");
  // Public-script scratch oracle is shared with component tests, not independent ABI proof.
  var model=new JohnPortBlock(File.ReadAllBytes(Path.Combine(root,"john-port-block.bytes")),File.ReadAllBytes(Path.Combine(root,"john-first-trade-event.bytes")),entryState,(byte)start,duration-2);
  byte[] before=model.State();uint seed=city.CurrentRandomState;
  for(int page=0;page<2;page++){
   Check(city.StoryOpen&&city.StoryMessage==0x88+page,"original88-89 page order");byte[] actual=city.Slot7State;
   for(int i=0;i<65536;i++)Check(actual[i]==before[i],"postship port visible page fullDS "+page+"/"+i);
   Check(!city.AdvanceStory(0)&&!city.AdvanceStory(65)&&!city.TryCityStep(0,1)&&city.CurrentRandomState==seed,"postship port strictACK/modal/noRNG");
   yield return null;yield return new WaitForEndOfFrame();Capture("postship-port-"+(0x88+page).ToString("x"));
   Check(city.AdvanceStory(13)&&city.CurrentRandomState==seed,"postship port original C7 noRNG");model.CompleteWait();
  }
  Check(!city.StoryOpen&&city.PortActivityReturning&&city.ActivityCityRedraws==2&&city.ActivityFirstRedrawTick==start&&city.ActivitySecondRedrawTick==start+duration,"port return0 commonreturn/no duplicate duration");
  byte[] expected=model.State(),raw=File.ReadAllBytes(Path.Combine(root,"john-port-daily-inputs.bytes"));var random=new JohnSourceRandom(seed);
  for(int cursor=start;cursor<start+duration;cursor++){expected[0xc2ea]=(byte)cursor;expected=expectedInputs.StepFleet(expected,random.Next);}
  int fleet=expected[0xc2d4]|expected[0xc2d5]<<8,wx=unchecked((short)(expected[fleet]|expected[fleet+1]<<8)),wy=unchecked((short)(expected[fleet+2]|expected[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=raw[12310+cell];
  if((expected[0xcb3]&15)!=0)expected[0xcb1]=(byte)((expected[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+random.Next(2),7),turn=random.Next(3)-1,quarter=random.Next(5)/4;expected[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}expected[0xcb2]=raw[12760+cell];expected[0xcb3]&=240;
  bool changed=false;byte[] target=new JohnPortPaletteState(File.ReadAllBytes(Path.Combine(root,"john-port-palettes.bytes"))).CityTarget(start+duration);
  for(int i=0;i<48;i++){changed|=expected[0xbcd6+i]!=target[i];expected[0x8c36+i]=target[i];expected[0xbcd6+i]=target[i];}expected[0xa4aa]=(byte)(changed?1:0);
  for(int n=0;city.PortActivityReturning;n++){Check(n<600&&city.PortActivityBlocker==null,"postship port commonreturn bounded");CheckActivityInputExcluded();yield return null;}CheckActivityInputExcluded();
  byte[] final=city.Slot7State;for(int i=0;i<65536;i++)Check(final[i]==expected[i],"postship port final fullDS "+i.ToString("x"));
  Check(final[0xcd6]==0x3b&&city.CurrentRandomState==random.State&&city.CompletedFacilityActivities==completed+1&&city.DailyFleetCursor==start+duration&&city.CityTime==start+duration,"natural3B preserved/exactfleet-weatherRNG/oneclockpublication");
  yield return null;yield return new WaitForEndOfFrame();Capture("postship-port-return");
  Debug.Log("PASS FACILITY_POSTSHIP_PORT natural3B/88-89-twoACK/bit4-preserved/full65536DS-eachpage-and-final/component-publicscratch-oracle/independent-weather/exactsharedRNG/commonreturn/noForce; NOT sea departure or OSinput proof");
 }
 IEnumerator NaturalServiceEntry(){
  WalkTo(54,35);Check(city.TryCityStep(0,-1)&&city.OrdinaryOpen&&city.OrdinaryWaiting,"natural booking facility1 original greeting11");steps++;
  yield return null;Check(city.OrdinaryKey(13)&&!city.OrdinaryWaiting&&city.OrdinarySelection==0,"original greeting11 ACK opens MENU0F");
  Check(city.OrdinaryOpen&&!city.PortActivityReturning,"source MENU0F before service");
  while(city.OrdinarySelection!=4)Check(city.OrdinaryKey(31),"natural service row4");Check(city.OrdinaryKey(13),"real service selection");
  for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"service parent restore");yield return null;}
  Check(city.ServiceOwner!=null&&city.ServiceOwner.MessageId==0x92,"natural service92");uint cash=city.Money;yield return null;Check(city.OrdinaryKey(13)&&city.Money==cash-10,"natural service onefee10");
 }
 IEnumerator NaturalServiceExit(JohnPortDailyInputs expectedInputs,bool parentAlreadyRestored=false){
  if(!parentAlreadyRestored){Check(city.OrdinaryKey(27),"service rootEsc starts source MENU0E restore");var serviceRestore=ServiceRestore();while(serviceRestore.MoveNext())yield return serviceRestore.Current;Check(city.ServiceOwner==null&&city.OrdinaryOpen,"service rootEsc restores parent before outer exit");}
  else Check(city.Row3Owner==null&&city.OrdinaryOpen,"row3 real TABLE Esc restores parent before outer exit");yield return null;int start=city.CityTime,duration=city.PendingFacilityActivityDuration,completed=city.CompletedFacilityActivities;
  Check(city.OrdinaryKey(27),"outer MENU0F Esc");for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"outer restore");yield return null;}
  Check(city.PortActivityReturning&&city.ActivityFirstRedrawTick==start&&city.ActivitySecondRedrawTick==start+duration,"service source common return");
  byte[] expected=city.Slot7State,raw=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-daily-inputs.bytes"));var oracle=new JohnSourceRandom(city.CurrentRandomState);
  Check(start+duration<70,"bounded service same-day return oracle");
  for(int cursor=start;cursor<start+duration;cursor++){expected[0xc2ea]=(byte)cursor;expected=expectedInputs.StepFleet(expected,oracle.Next);}expected[0x535]=(byte)(start+duration);
  int fleet=expected[0xc2d4]|expected[0xc2d5]<<8,wx=unchecked((short)(expected[fleet]|expected[fleet+1]<<8)),wy=unchecked((short)(expected[fleet+2]|expected[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=raw[12310+cell];
  if((expected[0xcb3]&15)!=0)expected[0xcb1]=(byte)((expected[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+oracle.Next(2),7),turn=oracle.Next(3)-1,quarter=oracle.Next(5)/4;expected[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}expected[0xcb2]=raw[12760+cell];expected[0xcb3]&=240;
  for(int n=0;city.PortActivityReturning;n++){Check(n<600&&city.PortActivityBlocker==null,"service common continuation: "+city.PortActivityBlocker);CheckActivityInputExcluded();yield return null;}CheckActivityInputExcluded();
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++)if(i!=0xa4aa&&!(i>=0x8c36&&i<0x8c66)&&!(i>=0xbcd6&&i<0xbd06))Check(after[i]==expected[i],"naturalservice return fullDS "+i.ToString("x"));
  Check(city.CurrentRandomState==oracle.State&&city.CompletedFacilityActivities==completed+1&&city.DailyFleetCursor==start+duration,"natural service exact sharedRNG and cursor");yield return null;
 }
 IEnumerator ActualNaturalBooking(JohnPortDailyInputs expectedInputs){
  Check(city.Slot7State[0xcd6]==0x3b&&city.Money==1000,"booking only after genuine complete story");var entry=NaturalServiceEntry();while(entry.MoveNext())yield return entry.Current;
  var row=ServiceRow(2);while(row.MoveNext())yield return row.Current;var owner=city.ServiceOwner;Check(owner.AppointmentOwner.MessageId==0x216,"natural relation100 newappointment country7");
  Check(city.OrdinaryKey(13),"country0 Enter");var restore=ServiceRestore();while(restore.MoveNext())yield return restore.Current;
  Check(owner.AppointmentOwner.MessageId==0x217&&owner.AppointmentOwner.RowCount==3,"detail3 after13waits");uint seed=city.CurrentRandomState;var random=new JohnSourceRandom(seed);int delay=random.Next(3)+2;
  Check(city.OrdinaryKey(13),"detail0 Enter");restore=ServiceRestore();while(restore.MoveNext())yield return restore.Current;
  int recipient=JohnServiceRecipient.Pointer(city.Slot7State);Check(owner.AppointmentOwner.MessageId==0x218&&city.CurrentRandomState==random.State&&city.Slot7State[recipient+17]==delay,"natural delay2..4 exact sharedrand3");
  Check(city.OrdinaryKey(13),"218 ACK commits booking");restore=ServiceRestore();while(restore.MoveNext())yield return restore.Current;Capture("natural-booking-218");
  var exit=NaturalServiceExit(expectedInputs);while(exit.MoveNext())yield return exit.Current;
  int nights=0;while(city.Slot7State[recipient+17]!=0){Check(++nights<=4,"natural expiry within source2..4days");int before=city.Slot7State[recipient+17];var sleep=ActualAccommodation(expectedInputs);while(sleep.MoveNext())yield return sleep.Current;Check(city.Slot7State[recipient+17]==before-1,"one actual9877 countdown decrement per realday");}
  Debug.Log("MEASURE FACILITY_NATURAL_BOOKING_EXPIRED delay="+delay+" nights="+nights+" day="+city.Slot7State[0x534]+"/no-forced-time-or-countdown");
  entry=NaturalServiceEntry();while(entry.MoveNext())yield return entry.Current;row=ServiceRow(2);while(row.MoveNext())yield return row.Current;owner=city.ServiceOwner;
  var result=owner.AppointmentOwner.ResultOwner;Check(result!=null&&result.PageCount==10,"natural ready country0 detail0 source tenACKs");uint readySeed=city.CurrentRandomState;int[] messages={0x21a,0x21b,0x21d,0x229,0x21d,0x229,0x21d,0x229,0x21d,0x229};
  for(int i=0;i<10;i++){Check(result.PageIndex==i&&result.MessageId==messages[i]&&city.Slot7State[recipient+16]==0&&city.Slot7State[recipient+17]==0,"ready original page before finalFFFF "+i);yield return null;Check(city.OrdinaryKey(13),"ready realACK "+i);}
  restore=ServiceRestore();while(restore.MoveNext())yield return restore.Current;Check(city.CurrentRandomState==readySeed&&city.Slot7State[recipient+16]==255&&city.Slot7State[recipient+17]==255&&city.Money==980,"FFFF only finalACK/secondfee/noRNG");Capture("natural-booking-ready-result");
  exit=NaturalServiceExit(expectedInputs);while(exit.MoveNext())yield return exit.Current;Debug.Log("PASS FACILITY_NATURAL_BOOKING actualstory-relation100/pay10-book-country0-detail0/sharedrand3-2to4days/genuine-accommodation-countdown/ready-tenACKs-finalFFFF/pay10-result/no-force");
  byte[] row3Before=city.Slot7State;uint row3Seed=city.CurrentRandomState;var flagged=new JohnPortChatRoster(row3Before,true);int[] actualActors=flagged.Actors;
  foreach(int actor in actualActors){int p=0x12b6+50*actor;Debug.Log("MEASURE FACILITY_ROW3_ACTOR id="+actor+" fleet="+row3Before[p+44]+" portrait="+(row3Before[p+26]|row3Before[p+27]<<8)+"/read-only");}
  byte[] row3After=city.Slot7State;for(int i=0;i<65536;i++)Check(row3After[i]==row3Before[i],"row3 observation cannot publish roster scratch");Check(city.CurrentRandomState==row3Seed,"row3 observation no RNG");Debug.Log("MEASURE FACILITY_ROW3_ROSTER count="+flagged.Count+" sentinel="+flagged.Sentinel+" actors="+actualActors.Length+"/read-only-NOT-row3-business-certification");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityRow3Test")>=0){var row3=ActualNaturalRow3(expectedInputs);while(row3.MoveNext())yield return row3.Current;}
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityRow5Test")>=0){var row5=ActualNaturalRow5(expectedInputs);while(row5.MoveNext())yield return row5.Current;}
 }
 IEnumerator ActualNaturalRow5(JohnPortDailyInputs expectedInputs){
  WalkTo(54,35);Check(city.TryCityStep(0,-1)&&city.OrdinaryWaiting,"row5 natural greeting11");steps++;yield return null;Check(city.OrdinaryKey(13),"row5 greeting ACK");while(city.OrdinarySelection!=5)Check(city.OrdinaryKey(31),"row5 original MENU0F row5");uint cash=city.Money;Check(city.OrdinaryKey(13),"row5 selection");
  for(int n=0;city.Row5Owner==null||city.Row5Owner.Busy;n++){Check(n<600,"row5 source entry black-picture-palette");yield return null;}var owner=city.Row5Owner;Check(owner.Stage==JohnFacility1Row5Visit.Phase.Menu&&!city.OrdinaryNotice&&owner.Blocker==null,"row5 original GRAPH1B selector not compatibility notice");Check(!city.OrdinaryKey(27),"row5 entry final frame excludes key");yield return new WaitForEndOfFrame();Capture("natural-row5-menu");uint seed=city.CurrentRandomState;yield return null;
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityRow5DeclineTest")>=0){var declines=ActualRow5Declines(owner);while(declines.MoveNext())yield return declines.Current;yield return new WaitForEndOfFrame();seed=city.CurrentRandomState;yield return null;}
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityRow5BlackjackTest")>=0){var blackjack=ActualRow5Blackjack(owner);while(blackjack.MoveNext())yield return blackjack.Current;cash=city.Money;yield return new WaitForEndOfFrame();seed=city.CurrentRandomState;yield return null;}
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityRow5DiceTest")>=0){var dice=ActualRow5Dice(owner);while(dice.MoveNext())yield return dice.Current;yield return null;var rerollDice=ActualRow5Dice(owner,true);while(rerollDice.MoveNext())yield return rerollDice.Current;cash=city.Money;yield return new WaitForEndOfFrame();seed=city.CurrentRandomState;yield return null;}
  var oracle=new JohnSourceRandom(seed);oracle.Next(100);Check((int)Field(city,"slot8RandomFrame")==Time.frameCount&&city.CurrentRandomState==oracle.State,"row5 one Update selector poll100 before sameframe API");Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.CurrentRandomState==oracle.State,"row5 original second label navigation shares frame poll100");Check(city.OrdinaryKey(27)&&owner.Busy&&city.CurrentRandomState==oracle.State,"row5 actual Esc shares poll then starts restore");uint restoringSeed=city.CurrentRandomState;
  for(int n=0;city.Row5Owner!=null;n++){Check(n<600&&owner.Blocker==null,"row5 real selector796D-black-facility-palette");Check(!city.OrdinaryKey(13)&&!city.TryCityStep(1,0)&&city.CurrentRandomState==restoringSeed,"row5 busy APIs refuse without RNG");yield return null;}
  Check(owner.MenuRestoreWaits==5&&city.OrdinaryOpen&&!city.OrdinaryNotice&&city.Money==cash&&city.CurrentRandomState==restoringSeed,"row5 five waits exact no fee no game RNG");Check(!city.OrdinaryKey(27),"row5 parent final frame excludes outer exit");yield return new WaitForEndOfFrame();Capture("natural-row5-parent");yield return null;var exit=NaturalServiceExit(expectedInputs,true);while(exit.MoveNext())yield return exit.Current;
  Debug.Log("PASS FACILITY_NATURAL_ROW5 source7701-GRAPH1B-two-original-labels/Esc-five796D-black-facility-palette-parent-outer/no-money-or-round-simulation; NOT games or stack/scratchDS equivalence");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityBankSuccessTest")>=0){var bankSuccess=ActualBankSuccess();while(bankSuccess.MoveNext())yield return bankSuccess.Current;}
 }
 static byte[][] DiceReferenceHands(JohnSourceRandom rng){var hands=new byte[3][];for(int actor=0;actor<3;actor++){byte[] f=new byte[5];bool[] held=new bool[5];for(int pass=0;pass<(actor==2?1:3);pass++){for(int i=0;i<5;i++)if(!held[i])f[i]=(byte)rng.Next(6);byte[] prev=(byte[])f.Clone();bool[] keep=(bool[])held.Clone();int[] order={0,1,2,3,4};Array.Sort(order,(a,b)=>prev[a]!=prev[b]?prev[a]-prev[b]:a-b);for(int i=0;i<5;i++){f[i]=prev[order[i]];held[i]=keep[order[i]];}if(actor<2&&pass<2){int[] count=new int[6];foreach(byte v in f)count[v]++;for(int i=0;i<5;i++)if(count[f[i]]>1)held[i]=true;}}for(int i=0;i<5;i++)if(f[i]==0)f[i]=6;hands[actor]=f;}return hands;}
 IEnumerator ActualRow5Dice(JohnFacility1Row5Visit owner,bool reroll=false){
  uint cash=city.Money;Check(city.OrdinarySelection==0&&city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.OrdinaryKey(13),"dice actual original row1");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"dice initial portraits/prompt");yield return null;}yield return null;Check(city.OrdinaryKey(13)&&owner.Busy,"dice original visible Yes fourwaits");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"dice accepted intro after restore");yield return null;}var round=owner.OpeningOwner.DiceOwner;Check(round!=null&&round.Stage==JohnRow5DiceVisit.Phase.IntroWait&&round.Message==0x3ea&&city.Money==cash,"dice actual intro490B no stake");yield return new WaitForEndOfFrame();Capture("natural-dice-intro");yield return null;var rng=new JohnSourceRandom(city.CurrentRandomState);rng.Next(2);Check(!city.OrdinaryWaitMouse(2)&&!city.OrdinaryKey(65)&&city.OrdinaryWaitMouse(0)&&owner.Numeric&&round.Stage==JohnRow5DiceVisit.Phase.Quantity&&city.CurrentRandomState==rng.State&&city.Money==cash,"dice intro507E leftACK selectedrand2 numeric nocharge");Check(!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"dice quantity excluded from490B mouse ACK");yield return new WaitForEndOfFrame();Capture("natural-dice-quantity");yield return null;Check(city.OrdinaryKey(49)&&city.OrdinaryKey(48)&&round.QuantityValue==10&&city.OrdinaryKey(13)&&owner.Busy&&city.Money==cash,"dice source592A stake10 no early debit");var expectedStake=new JohnRow5DiceStake(10,Math.Min((int)cash,500),rng.Next);
  for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.Money==cash,"dice numeric tenwaits/3359 no early debit");yield return null;}Check(round.QuantityRestoreWaits==10&&city.CurrentRandomState==rng.State,"dice ten numeric waits conditional15F8 RNG");
  if(expectedStake.ChoicePending){Check(round.Stage==JohnRow5DiceVisit.Phase.StakeChoice&&round.Message==0x3d9,"dice visible original proposal");yield return new WaitForEndOfFrame();Capture("natural-dice-proposal");yield return null;Check(city.OrdinaryKey(13)&&owner.Busy&&city.Money==cash,"dice visible negotiationYes fourwaits");expectedStake.Resolve(true);for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.Money==cash,"dice negotiation and release no early debit");yield return null;}}
  Check(round.Stage==JohnRow5DiceVisit.Phase.InputActivity&&city.Money==cash,"dice3359 release followed by332D newactivity not arbitrary frame");Check(!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"dice3359 freshactivity excluded from490B mouse ACK");yield return new WaitForEndOfFrame();Capture("natural-dice-before-activity");yield return null;Check(city.Money==cash&&round.Stage==JohnRow5DiceVisit.Phase.InputActivity,"dice3359 idle does not debit");rng=new JohnSourceRandom(city.CurrentRandomState);var hands=DiceReferenceHands(rng);Check(city.OrdinaryKey(13)&&owner.Busy&&city.Money==cash-expectedStake.Stake,"dice fresh activity starts source debit/first5998count20");
  for(int n=0;owner.Busy;n++){Check(n<1200&&owner.Blocker==null,"dice source13E1 three participants rolling");Check(!city.OrdinaryKey(13),"dice busy roll input exclusion");yield return null;}Check(round.Stage==JohnRow5DiceVisit.Phase.KeepChoice&&round.Message==0x3d8&&city.CurrentRandomState==rng.State,"dice exact auto0C89/two3passes/player1pass sharedrand6");Check(!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"dice keep47FC excluded from490B mouse ACK");yield return new WaitForEndOfFrame();Capture("natural-dice-hands");yield return null;if(reroll)Check(city.OrdinaryKey(0x1c)&&city.OrdinarySelection==1,"dice player visible keepNo selection");Check(city.OrdinaryKey(13)&&owner.Busy,"dice player original fourwaits");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"dice keep restore then17E3 comparison");yield return null;}
  if(reroll){Check(round.Stage==JohnRow5DiceVisit.Phase.DieSelection&&city.OrdinarySelection==0,"dice keepNo real4684 initial release and die0 highlight");byte[] diePixels=(byte[])Field(city,"currentIndices");for(int j=0;j<4;j++){for(int x=110-j;x<=138+j;x++)Check(diePixels[(374-j)*640+x]==4&&diePixels[(402+j)*640+x]==4,"actual opaque4 source frame horizontal inclusive pixels");for(int y=374-j;y<=402+j;y++)Check(diePixels[y*640+110-j]==4&&diePixels[y*640+138+j]==4,"actual opaque4 source frame vertical inclusive pixels");}yield return new WaitForEndOfFrame();Capture("natural-dice-keep-no-selection");yield return null;Check(city.OrdinaryKey(0x1c)&&city.OrdinarySelection==1&&city.OrdinaryKey(0x1c)&&city.OrdinarySelection==2,"dice4684 horizontal navigation");Check(city.OrdinaryKey(13)&&owner.Busy,"dice4684 die2 selection waits release before0C18");while(owner.Busy)yield return null;yield return null;Check(city.OrdinarySelection==0,"dice4684 resets0 after each toggle");Check(city.OrdinaryKey(0x1c)&&city.OrdinaryKey(0x1c)&&city.OrdinaryKey(13),"dice toggle2 off rather than forced keep");while(owner.Busy)yield return null;yield return null;Check(city.OrdinaryKey(27)&&owner.Busy,"dice FF requires release before external0C18");rng=new JohnSourceRandom(city.CurrentRandomState);byte[] second=new byte[5];for(int i=0;i<5;i++)second[i]=(byte)rng.Next(6);Array.Sort(second);for(int i=0;i<5;i++)if(second[i]==0)second[i]=6;hands[2]=second;for(int n=0;owner.Busy;n++){Check(n<1200&&owner.Blocker==null,"dice keepNo actual reroll wait");yield return null;}Check(round.Stage==JohnRow5DiceVisit.Phase.KeepChoice&&round.ExternalSentinelWord==1&&city.CurrentRandomState==rng.State,"dice FFmutatesGameData01A4 and exact five reroll RNG draws");yield return new WaitForEndOfFrame();Capture("natural-dice-rerolled");yield return null;Check(city.OrdinaryKey(13)&&owner.Busy,"dice reroll then keepYes");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"dice reroll keep restore");yield return null;}}
   short result=JohnRow5DiceComparison.RoundResult(hands[0],hands[1],hands[2]);var expected=new JohnRow5DiceSettlement(result,0,expectedStake.Stake,(int)cash-expectedStake.Stake);Check(round.Stage==JohnRow5DiceVisit.Phase.ResultWait&&city.Money==(uint)expected.Money&&round.Turn==expected.Turn,"dice17E3 original settlement/turn");for(int a=0;a<3;a++)Check(BitConverter.ToString(round.Hands[a])==BitConverter.ToString(hands[a]),"dice all actual hands match independent RNG/sort/normalization");yield return new WaitForEndOfFrame();Capture("natural-dice-result");yield return null;rng=new JohnSourceRandom(city.CurrentRandomState);rng.Next(2);uint resultCash=city.Money;Check(!city.OrdinaryWaitMouse(2)&&!city.OrdinaryKey(65)&&city.OrdinaryWaitMouse(1)&&round.Stage==JohnRow5DiceVisit.Phase.Replay&&round.Message==0x3ed&&city.CurrentRandomState==rng.State&&city.Money==resultCash,"dice490B rightmouseACK then original replay sourceone-rand2 nocharge");Check(!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"dice replay47FC excluded from490B mouse ACK");Debug.Log("PASS FACILITY_DICE_WAIT_MOUSE source1C27-1C37-490B-59D7-507E/intro-left-result-rightAPI-ACK/middle-letter-refused/quantity-3359-keep-replay-excluded/exact-rand2-nocharge; NOT physical OS mouse or natural poor-gain-loss");if(reroll){var replay=ActualRow5DiceReplay(owner,round);while(replay.MoveNext())yield return replay.Current;}uint closingCash=city.Money;Check(city.OrdinaryKey(29)&&city.OrdinarySelection==1,"dice visible replayNo");yield return new WaitForEndOfFrame();Capture("natural-dice-replay-no");yield return null;Check(city.OrdinaryKey(13)&&owner.Busy,"dice replayNo restore before GRAPH1B");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.Money==closingCash,"dice actual return no duplicate stake");yield return null;}Check(owner.Stage==JohnFacility1Row5Visit.Phase.Menu,"dice original selector restored");yield return new WaitForEndOfFrame();Capture("natural-dice-returned");yield return null;if(reroll)Debug.Log("PASS FACILITY_ROW5_DICE_KEEP_NO visible4684-navigation-two-toggles-release-FF0C18-GameData01A4-five-rand6-reroll-keepYes-settlement-return/noForce");Debug.Log("PASS FACILITY_ROW5_DICE actualnatural-money="+cash+"->"+city.Money+"/stake="+expectedStake.Stake+"/numeric10waits/15F8/3359-release-then-fresh-activity/13E1-three-hands/keepYes/17E3-result="+expected.Message+"/replayNo-GRAPH1B/noForce; NOT keepNo or all dice domains");
 }
 // Same real1BD0 owner: replayYes retains generated opponents/GameData and natural turn.
 static byte[] DiceReferenceActor(JohnSourceRandom rng,int actor){byte[] f=new byte[5];bool[] held=new bool[5];for(int pass=0;pass<(actor==2?1:3);pass++){for(int i=0;i<5;i++)if(!held[i])f[i]=(byte)rng.Next(6);byte[] prev=(byte[])f.Clone();bool[] keep=(bool[])held.Clone();int[] order={0,1,2,3,4};Array.Sort(order,(a,b)=>prev[a]!=prev[b]?prev[a]-prev[b]:a-b);for(int i=0;i<5;i++){f[i]=prev[order[i]];held[i]=keep[order[i]];}if(actor<2&&pass<2){int[] count=new int[6];foreach(byte v in f)count[v]++;for(int i=0;i<5;i++)if(count[f[i]]>1)held[i]=true;}}for(int i=0;i<5;i++)if(f[i]==0)f[i]=6;return f;}
 IEnumerator ActualRow5DiceReplay(JohnFacility1Row5Visit owner,JohnRow5DiceVisit round){
  uint cash=city.Money;ushort turn=round.Turn;int rounds=round.Rounds;byte[] data=owner.GameData;Check(cash>=10&&round.Stage==JohnRow5DiceVisit.Phase.Replay&&city.OrdinarySelection==0&&round.ExternalSentinelWord==1,"dice genuine replayYes available afterFF no forcedstate");yield return new WaitForEndOfFrame();Capture("natural-dice-replay-yes");yield return null;var rng=new JohnSourceRandom(city.CurrentRandomState);rng.Next(2);Check(city.OrdinaryKey(13)&&owner.Busy&&city.Money==cash,"dice visible replayYes fourwaits no early debit");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"dice real replayYes restore");yield return null;}Check(ReferenceEquals(owner.OpeningOwner.DiceOwner,round)&&round.Rounds==rounds+1&&round.Stage==JohnRow5DiceVisit.Phase.Quantity&&round.Turn==turn&&city.CurrentRandomState==rng.State,"dice sameowner replay no intro portraitRNG onlyrand2 speaker");Check(BitConverter.ToString(owner.GameData)==BitConverter.ToString(data)&&round.ExternalSentinelWord==1,"dice replay retains full5568GameData and FFword");yield return new WaitForEndOfFrame();Capture("natural-dice-replay-quantity");yield return null;Check(city.OrdinaryKey(49)&&city.OrdinaryKey(48)&&round.QuantityValue==10&&city.OrdinaryKey(13)&&city.Money==cash,"dice replay real numericstake10 beforedebit");var stake=new JohnRow5DiceStake(10,Math.Min((int)cash,500),rng.Next);for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.Money==cash,"dice replay numeric10waits");yield return null;}Check(round.QuantityRestoreWaits==10&&city.CurrentRandomState==rng.State,"dice replay exact15F8 draws");if(stake.ChoicePending){Check(round.Stage==JohnRow5DiceVisit.Phase.StakeChoice,"dice replay originalstakeproposal");yield return null;Check(city.OrdinaryKey(13),"dice replay proposalYes");stake.Resolve(true);for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.Money==cash,"dice replay proposalrestore release");yield return null;}}
  Check(round.Stage==JohnRow5DiceVisit.Phase.InputActivity&&city.Money==cash,"dice replay release precedesfreshactivity");Check(!city.OrdinaryKey(13)&&city.Money==cash,"dice replay release completionframe cannot debit");yield return new WaitForEndOfFrame();Capture("natural-dice-replay-before-activity");yield return null;rng=new JohnSourceRandom(city.CurrentRandomState);byte[][] hands=new byte[3][];int playerOrder=0;for(int i=0;i<3;i++){int actor=(turn+i)%3;hands[actor]=DiceReferenceActor(rng,actor);if(actor==2){playerOrder=i;break;}}Check(city.OrdinaryKey(13)&&owner.Busy&&city.Money==cash-stake.Stake,"dice replay single stake debit");for(int n=0;owner.Busy;n++){Check(n<1200&&owner.Blocker==null,"dice replay naturalturn ordered hands beforeplayer");yield return null;}Check(round.Stage==JohnRow5DiceVisit.Phase.KeepChoice&&city.CurrentRandomState==rng.State,"dice replay exact orderedrand6 beforeplayerchoice");yield return new WaitForEndOfFrame();Capture("natural-dice-replay-hands");yield return null;Check(city.OrdinaryKey(13)&&owner.Busy,"dice replay visiblekeepYes");rng=new JohnSourceRandom(city.CurrentRandomState);for(int i=playerOrder+1;i<3;i++){int actor=(turn+i)%3;hands[actor]=DiceReferenceActor(rng,actor);}for(int n=0;owner.Busy;n++){Check(n<1200&&owner.Blocker==null,"dice replay remainingactors afterplayerchoice");yield return null;}var result=new JohnRow5DiceSettlement(JohnRow5DiceComparison.RoundResult(hands[0],hands[1],hands[2]),turn,stake.Stake,(int)cash-stake.Stake);Check(round.Stage==JohnRow5DiceVisit.Phase.ResultWait&&round.Turn==result.Turn&&city.Money==(uint)result.Money&&city.CurrentRandomState==rng.State,"dice replay original17E3 settlement/exactRNG/samenaturalturn");for(int i=0;i<3;i++)Check(BitConverter.ToString(round.Hands[i])==BitConverter.ToString(hands[i]),"dice replay independent orderedhands");yield return new WaitForEndOfFrame();Capture("natural-dice-replay-result");yield return null;rng=new JohnSourceRandom(city.CurrentRandomState);rng.Next(2);uint resultCash=city.Money;Check(city.OrdinaryWaitMouse(0)&&round.Stage==JohnRow5DiceVisit.Phase.Replay&&round.Rounds==2&&city.CurrentRandomState==rng.State&&city.Money==resultCash,"dice replay resultleftACK returnsoriginal3ED one-rand2 nocharge notnewintro");Debug.Log("PASS FACILITY_ROW5_DICE_REPLAY_YES same1BD0owner/twoRounds/noIntroOrPortraitRNG/full5568GameData-FFword-retained/naturalTurn="+turn+"/realNumeric10waits-singledebit/independentOrderedHands-exactRNG/17E3/replay3ED/noForce; settlementhelper reused not independent settlementoracle");
 }
 IEnumerator ActualRow5Blackjack(JohnFacility1Row5Visit owner){
  // Fixed stake selected before any cards, never by inspecting a deck or changing RNG.
  int stake=Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityBankSuccessTest")>=0?50:10;
  uint cash=city.Money;Check(city.OrdinarySelection==0&&city.OrdinaryKey(13),"blackjack select actual original row0");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"blackjack original prompt");yield return null;}Check(!city.OrdinaryKey(13),"blackjack original prompt protected finalframe");yield return null;uint seed=city.CurrentRandomState;Check(city.OrdinaryKey(13)&&owner.Busy,"blackjack visible Yes starts four796D");var rng=new JohnSourceRandom(seed);byte[] deck=new byte[52];for(int i=0;i<52;i++)deck[i]=(byte)i;for(int i=0;i<208;i++){int j=rng.Next(52),at=i%52;byte t=deck[at];deck[at]=deck[j];deck[j]=t;}
  for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"blackjack Yes source208shuffle afterfinalrestore");yield return null;}var round=owner.OpeningOwner.RoundOwner;Check(round!=null&&round.Stage==JohnRow5BlackjackVisit.Phase.Quantity&&owner.Numeric&&city.CurrentRandomState==rng.State&&city.Money==cash,"blackjack genuine208 shared52/quantity before money");Check(!city.OrdinaryKey(13)&&!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"blackjack quantity completionframe guarded for keys and mouse");yield return new WaitForEndOfFrame();Capture("natural-blackjack-quantity");yield return null;Check(city.CurrentRandomState==rng.State&&city.OrdinaryKey(13)&&round.Stage==JohnRow5BlackjackVisit.Phase.Quantity&&city.Money==cash,"blackjack lowerbound10 rejects empty Enter no debit noRNG");Check(city.OrdinaryKey(stake==50?53:49)&&city.OrdinaryKey(48)&&round.QuantityValue==stake&&city.OrdinaryKey(13),"blackjack real fixed numeric stake "+stake);Check(city.Money==cash&&owner.Busy,"blackjack no early debit during numeric796D");
  for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.CurrentRandomState==rng.State,"blackjack numeric10waits and original5998count40 noRNG");Check(!city.OrdinaryKey(13),"blackjack sharedIRQ busy keys refused");yield return null;}Check(round.QuantityRestoreWaits==10,"blackjack actual numeric796D ten waits");yield return new WaitForEndOfFrame();Capture("natural-blackjack-cards");yield return null;
  int ps=JohnRow5BlackjackCards.Score(new[]{JohnRow5BlackjackCards.Value(deck[0]),JohnRow5BlackjackCards.Value(deck[2])},2);if(ps>21)ps=0;
  if(round.Stage==JohnRow5BlackjackVisit.Phase.HitStand){Check(!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"blackjack selector must not be treated as490B mouse ACK");uint pollSeed=city.CurrentRandomState;Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.CurrentRandomState==pollSeed,"blackjack original stand row1 shares rendered poll");yield return new WaitForEndOfFrame();Capture("natural-blackjack-stand-selected");yield return null;Check(city.OrdinaryKey(13)&&owner.Busy,"blackjack stand beforefive796D");for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"blackjack stand/dealer/result");yield return null;}Check(round.MenuRestoreWaits==5,"blackjack real hitstand five796D waits");}
  Check(round.Stage==JohnRow5BlackjackVisit.Phase.ResultWait&&round.PlayerScore==ps,"blackjack actual source result not notice");var values=new System.Collections.Generic.List<byte>();values.Add(JohnRow5BlackjackCards.Value(deck[1]));int ds=0,last=0;for(int i=3;i<9;i++){values.Add(JohnRow5BlackjackCards.Value(deck[i]));last=i;ds=JohnRow5BlackjackCards.Score(values.ToArray(),values.Count);if(ds>=17||values.Count==6)break;}if(ds>21)ds=0;byte[] first24=new byte[24];Array.Copy(deck,first24,24);var expected=new JohnRow5BlackjackSettlement(first24,ps,2,ds,last,stake,(int)cash-stake);Check(round.DealerScore==ds&&round.Message==expected.Message&&city.Money==(uint)expected.Money,"blackjack exact0397 specialresult/dealer17orsix/sourcewallet");yield return new WaitForEndOfFrame();Capture("natural-blackjack-result");yield return null;uint finalSeed=city.CurrentRandomState;Check(!city.OrdinaryWaitMouse(2)&&!city.OrdinaryKey(65)&&city.OrdinaryWaitMouse(1)&&round.Stage==JohnRow5BlackjackVisit.Phase.Replay&&city.Money==(uint)expected.Money&&city.CurrentRandomState==finalSeed,"blackjack490B source507E rightmouse ACK then original3D5 replay noRNG or payment");Check(!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"blackjack replay selector excluded from wait mouse ACK");Debug.Log("PASS FACILITY_BLACKJACK_RESULT_MOUSE source0397-0688-490B-59D7-507E/rightmouseAPI-ACK/middle-letter-refused/quantity-hitstand-replay-excluded/noRNG-nocharge; NOT physical OS mouse or other game waits");Check(city.OrdinaryKey(29)&&city.OrdinarySelection==1,"blackjack visible replayNo");yield return new WaitForEndOfFrame();Capture("natural-blackjack-replay-no");yield return null;Check(city.OrdinaryKey(13)&&owner.Busy,"blackjack replayNo restore before return");uint returnSeed=city.CurrentRandomState;for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.Money==(uint)expected.Money&&city.CurrentRandomState==returnSeed,"blackjack replay796D-black-GRAPH1B-menu no additional feeRNG");yield return null;}Check(owner.Stage==JohnFacility1Row5Visit.Phase.Menu&&!city.OrdinaryKey(13),"blackjack actual callback returnedselector protectedframe");yield return new WaitForEndOfFrame();Capture("natural-blackjack-returned");yield return null;Debug.Log("PASS FACILITY_ROW5_BLACKJACK actualnatural-money="+cash+"->"+city.Money+"/208shared52/numeric10waits-beforestake"+stake+"/5998count40/stand5waits/dealer17orsix/0397message="+expected.Message+"/490B/replayNo-GRAPH1B-selector/no-force; NOT dice or other blackjack routes");
 }
 IEnumerator ActualRow5Declines(JohnFacility1Row5Visit owner){
  uint cash=city.Money;
  for(int game=0;game<2;game++){
   Check(owner.Stage==JohnFacility1Row5Visit.Phase.Menu&&city.OrdinarySelection==0,"row5 original selector reopened at row0");uint seed=city.CurrentRandomState;if(game==1)Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1,"row5 original dice row");Check(city.CurrentRandomState==seed,"row5 menu API shares Update poll");Check(city.OrdinaryKey(13),"row5 game Enter starts fivewait restore");var oracle=new JohnSourceRandom(seed);int face=0;
   for(int i=0;i<game+1;i++){face=oracle.Next(0x3fff)|0xc000;oracle.Next(7);}
   for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null,"row5 initial source callback afterselector796D");yield return null;}
   var opening=owner.OpeningOwner;Check(opening!=null&&opening.Stage==JohnRow5OpeningVisit.Phase.Choice&&city.CurrentRandomState==oracle.State&&city.Money==cash,"row5 initial authentic two/four face-style draws and no fee");if(game==0)Check((owner.State[0xbd76]|owner.State[0xbd77]<<8)==face,"row5 original BD76 generated face");Check(!city.OrdinaryKey(13)&&city.CurrentRandomState==oracle.State,"row5 prompt finalframe blocks premature Yes");yield return new WaitForEndOfFrame();Capture("natural-row5-game"+game+"-prompt");yield return null;
   uint noSeed=city.CurrentRandomState;Check(city.OrdinaryKey(29)&&city.OrdinarySelection==1&&city.CurrentRandomState==noSeed,"row5 visible keyboard No selection shares Update poll");yield return new WaitForEndOfFrame();Capture("natural-row5-game"+game+"-no-selected");var noOracle=new JohnSourceRandom(city.CurrentRandomState);noOracle.Next(100);yield return null;Check(city.CurrentRandomState==noOracle.State&&city.OrdinarySelection==1,"row5 No stays selected across one genuine outer poll");noSeed=city.CurrentRandomState;Check(city.OrdinaryKey(13)&&city.CurrentRandomState==noSeed&&owner.Busy,"row5 No Enter shares Update poll and starts popup796D");
   for(int n=0;owner.Busy;n++){Check(n<600&&owner.Blocker==null&&city.CurrentRandomState==noSeed&&city.Money==cash,"row5 No popuprestore-black-GRAPH1B-palette without RNG or money");Check(!city.OrdinaryKey(13),"row5 No restore cannot accept second input");yield return null;}
   Check(owner.Stage==JohnFacility1Row5Visit.Phase.Menu&&owner.DeclinedGames==game+1&&opening.RestoreWaits==4&&city.CurrentRandomState==noSeed,"row5 No fourwaits then original selector not parent");Check(!city.OrdinaryKey(13),"row5 No returnedselector finalframe blocks newgame");yield return new WaitForEndOfFrame();Capture("natural-row5-game"+game+"-declined");yield return null;
  }
  Debug.Log("PASS FACILITY_ROW5_INITIAL_DECLINES two-original-prompts-visible-keyboardNo/two-four-face-style-sharedRNG/four-popup796Dwaits/black-GRAPH1B-selector/no-fee-no-round-no-force; NOT actual rounds or scratchDS equivalence");
 }
 IEnumerator ActualNaturalRow3(JohnPortDailyInputs expectedInputs){
  WalkTo(54,35);Check(city.TryCityStep(0,-1)&&city.OrdinaryWaiting,"row3 real greeting11");steps++;yield return null;Check(city.OrdinaryKey(13),"row3 greeting ACK");while(city.OrdinarySelection!=3)Check(city.OrdinaryKey(31),"row3 actualMENU0F navigation");Check(city.OrdinaryKey(13),"row3 original row3");
  for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"row3 parent selector796D");yield return null;}var owner=city.Row3Owner;Check(owner!=null&&owner.TableOpen&&!city.OrdinaryNotice,"source3048 actual TABLE86 not notice");yield return new WaitForEndOfFrame();Capture("natural-row3-table");yield return null;
  byte[] before=owner.State;uint cash=city.Money;Check(city.OrdinaryKey(13)&&owner.Restoring,"TABLE69 Enter starts13waits before callback");var oracle=new JohnSourceRandom(city.CurrentRandomState);int message=0x86+oracle.Next(3);
  for(int n=0;!owner.Waiting;n++){Check(n<240,"TABLE796D before6270");yield return null;}Check(owner.SelectedActor==69&&owner.MessageId==message&&owner.Replies==1&&city.CurrentRandomState==oracle.State,"natural samefleet source6270 rand3 reply86..88");
  int pointer=0x12b6+50*69;before[0xaeea]=(byte)pointer;before[0xaeeb]=(byte)(pointer>>8);before[0xbb38]=69;before[0xaef0]=before[0xaef1]=0;byte[] after=owner.State;for(int i=0;i<65536;i++)Check(after[i]==before[i],"naturalrow3 reply fullDS "+i.ToString("x"));Check(city.Money==cash,"row3 no invented fee");
  Check(!city.OrdinaryKey(13)&&city.CurrentRandomState==oracle.State,"TABLE final796D frame rejects early reply ACK without RNG");yield return new WaitForEndOfFrame();Capture("natural-row3-reply");yield return null;
  uint waitingSeed=city.CurrentRandomState;long indicatorIrq=city.DriverIrqs;for(int n=0;owner.IndicatorToggles==0;n++){Check(n<600&&owner.Waiting,"real row3 source490B indicator timeout");yield return null;}Check(city.DriverIrqs-indicatorIrq>=110&&city.CurrentRandomState==waitingSeed&&owner.MessageId==message,"actual row3 24count F1 toggle noRNG/no-page-advance");yield return new WaitForEndOfFrame();Capture("natural-row3-wait-indicator");yield return null;
  Check(city.OrdinaryKey(13)&&owner.Restoring,"6270 real ACK starts panel796D");uint restoreSeed=city.CurrentRandomState;for(int n=0;owner.Restoring;n++){Check(n<240,"row3 lower796D");yield return null;}Check(owner.TableOpen&&city.CurrentRandomState==restoreSeed,"samefleetAX0 rebuild3048 TABLE86 no extraRNG");Check(!city.OrdinaryKey(27)&&city.CurrentRandomState==restoreSeed,"reply-to-TABLE final796D frame excludes second input");yield return null;Check(city.OrdinaryKey(27),"row3 TABLE Esc");for(int n=0;city.Row3Owner!=null;n++){Check(n<240,"row3 TABLE exit13waits");yield return null;}Check(city.OrdinaryOpen&&!city.OrdinaryNotice,"row3 real parent MENU0F return");yield return new WaitForEndOfFrame();Capture("natural-row3-parent");yield return null;
  var exit=NaturalServiceExit(expectedInputs,true);while(exit.MoveNext())yield return exit.Current;Debug.Log("PASS FACILITY_NATURAL_ROW3 source6B6F-3048-actual69TABLE86/6270-samefleet-rand3-MSG86to88/ACK-796D-rebuild-TABLE-Esc-parent-outer/fullDS-sharedRNG-noForce/no-othercaptainMENU0C-claim");
 }
 IEnumerator ActualAccommodation(JohnPortDailyInputs retainedOracleInputs=null){
  byte[] raw=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-daily-inputs.bytes"));var expectedInputs=retainedOracleInputs??new JohnPortDailyInputs(raw);
  int nights=Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityRepeatedSleepTest")>=0?3:1;
  for(int night=0;night<nights;night++){
  int x=walk[9224+4*2],y=walk[9225+4*2];WalkTo(x,y+1);int start=city.CityTime,day=(city.Slot7State??(byte[])Field(city,"initializedState"))[0x534],completed=city.CompletedFacilityActivities;
  Check(city.TryCityStep(0,-1)&&city.StoryOpen,"natural accommodation entrance");steps++;int duration=city.PendingFacilityActivityDuration;
  int pages=0;while(city.StoryOpen){Check(++pages<12,"accommodation entrance messages");yield return null;Check(city.AdvanceStory(13),"original accommodation entry ACK");}
  Check(city.OrdinaryOpen&&!city.PortActivityReturning&&city.OrdinarySelection==0,"real MENU4 before accommodation");Check(city.OrdinaryKey(31)&&city.OrdinaryKey(31)&&city.OrdinarySelection==2&&city.OrdinaryKey(13),"keyboard selects real MENU4 accommodation row2");
  int polls=0;while(city.ParentMenuRestoring){Check(++polls<180,"accommodation selector796D");yield return null;}
  Check(Field(city,"accommodationBlack")!=null&&!city.OrdinaryNotice,"sleep is source99F2 owner not compatibilitynotice");uint seed=city.CurrentRandomState;byte[] before=city.Slot7State;Check((before[0xcb0]&128)!=0&&before[0x535]==start&&before[0x534]==day,"8EB8 only sleep bit before palette/duration/day");
  polls=0;while(Field(city,"accommodationBlack")!=null){Check(++polls<300,"actual99F2 sharedIRQ timeout");CheckActivityInputExcluded();yield return null;}
  Check(city.PortActivityReturning&&!city.OrdinaryOpen&&!city.OrdinaryNotice,"source9021 exits MENU4, no reopen");Check(city.CurrentRandomState==seed,"black fade no RNG");Check(city.ActivityCityRedraws==2&&city.ActivityFirstRedrawTick==start&&city.ActivitySecondRedrawTick==start+duration,"sleep outertwoB303 boundary before forced72");
  byte[] expected=city.Slot7State;for(int i=0;i<48;i++)Check(expected[0xbcd6+i]==0,"actual black endpoint before sourcecommonreturn");Check(expected[0x535]==72&&expected[0x534]==day,"B390 forces72 not calendar shortcut");Capture("sleep-black-before-fleets"+(night==0?"":"-"+night));var oracle=new JohnSourceRandom(seed);
  for(int cursor=start;cursor<72;cursor++)if(cursor<70){expected[0xc2ea]=(byte)cursor;expected=expectedInputs.StepFleet(expected,oracle.Next);}
  expected=JohnPortDayEnd.Apply(expected,oracle.Next);Check(expected[0xcad]==24,"real9877 sleepCAD24");for(int cursor=0;cursor<expected[0xcad];cursor++){expected[0xc2ea]=(byte)cursor;expected=expectedInputs.StepFleet(expected,oracle.Next);}
  expected[0x534]++;expected[0x535]=24;int fleet=expected[0xc2d4]|expected[0xc2d5]<<8,wx=unchecked((short)(expected[fleet]|expected[fleet+1]<<8)),wy=unchecked((short)(expected[fleet+2]|expected[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=raw[12310+cell];
  if((expected[0xcb3]&15)!=0)expected[0xcb1]=(byte)((expected[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+oracle.Next(2),7),turn=oracle.Next(3)-1,quarter=oracle.Next(5)/4;expected[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}expected[0xcb2]=raw[12760+cell];expected[0xcb3]&=240;
  polls=0;while(city.PortActivityReturning){Check(++polls<1000&&city.PortActivityBlocker==null,"actualovernight implementationlimit: "+city.PortActivityBlocker);CheckActivityInputExcluded();yield return null;}
  CheckActivityInputExcluded();byte[] after=city.Slot7State;for(int i=0;i<65536;i++)if(i!=0xa4aa&&!(i>=0x8c36&&i<0x8c66)&&!(i>=0xbcd6&&i<0xbd06))Check(after[i]==expected[i],"actual overnight orderedfleet-dayend-tail-calendar-weather DS "+i.ToString("x"));
  Check(city.CurrentRandomState==oracle.State&&city.CompletedFacilityActivities==completed+1&&city.CityTime==24&&city.DailyFleetCursor==24&&after[0x534]==day+1,"one calendar day/shared RNG and persistent nextcursor");byte[] goal=new JohnPortPaletteState(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-palettes.bytes"))).CityTarget(24);for(int i=0;i<48;i++)Check(after[0xbcd6+i]==goal[i]&&after[0x8c36+i]==goal[i],"overnight realnextB332 endpoint");Check(after[0xa4aa]==1,"black-to-city single99C5 changed");
  yield return null;yield return new WaitForEndOfFrame();Check(FindObjectOfType<TitleMusicPlayer>().Resource==11,"overnight citymusic restored");Capture("sleep-nextday-city"+(night==0?"":"-"+night));Check(city.TryCityStep(0,1),"nextday walking released only after completedB332/finalframe");steps++;
  Debug.Log("PASS FACILITY_ACTUAL_ACCOMMODATION naturalMENU4row2/real99F2-sharedIRQ/CB080-B6E0-exit/twoB303-retainedduration/B41A-9877-tail/one63DF-calendar/same-inputs-RNG/nextB332-palette/nextday-walk; NOT monthboundary-or-naturalappointmentexpiry");
  }
 }
 IEnumerator Run(){yield return new WaitForSecondsRealtime(1);var intro=FindObjectOfType<OpeningEraScrollPlayer>();Check(intro!=null&&intro.OpeningKey(27),"normal opening Esc");yield return null;var front=FindObjectOfType<SeaPrototype>();Call(front,"ChangeFrontIndex",1);Call(front,"ActivateFront");Call(front,"ActivateFront");Call(front,"ActivateFront");Call(front,"ActivateFront");Call(front,"ReviewManualName");Call(front,"ResolveManualName",true);city=FindObjectOfType<OriginalJohnCityPlayer>();Check(city!=null,"normal career");city.AutomaticWalkingInput=false;yield return null;walk=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-city-walking.bytes"));
 CheckReadableHostDigits();
 byte[] initialPaletteState=(byte[])Field(city,"initializedState"),paletteBank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-palettes.bytes"));
 // Independent first B41A weather oracle, BEFORE first movement/NPC poll.
 var initialRandom=new JohnSourceRandom(city.InitializationEntryRandom);for(int draw=0;draw<city.InitializationDraws;draw++)initialRandom.Next15();
 byte[] weatherBank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-daily-inputs.bytes")),template=new JohnSlot7Event(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-slot7-event.bytes"))).State();
 int current=initialPaletteState[0xc2d4]|initialPaletteState[0xc2d5]<<8,wx=unchecked((short)(initialPaletteState[current]|initialPaletteState[current+1]<<8)),wy=unchecked((short)(initialPaletteState[current+2]|initialPaletteState[current+3]<<8));int cell=(wy/24/3)*30+wx/24/3;Check(cell>=0&&cell<450,"initial weather source450 cell");
 int wind=weatherBank[12310+cell],expectedWind;
 if((template[0xcb3]&15)!=0)expectedWind=(template[0xcb1]&63)|(wind&192);
 else{int low=Math.Min((wind&7)+initialRandom.Next(2),7),turn=initialRandom.Next(3)-1,quarter=initialRandom.Next(5)/4;expectedWind=(((wind&248)+turn*quarter*8)&56)+low;}
 Check(initialPaletteState[0xcb1]==expectedWind&&initialPaletteState[0xcb2]==weatherBank[12760+cell]&&initialPaletteState[0xcb3]==(template[0xcb3]&240),"initial A171 exact rawmaps-and-independent-bit-composition");
 Check(city.CurrentRandomState==initialRandom.State,"initial weather sharedRNG follows init with exact ordered2-3-5/no-reseed");
 Debug.Log("PASS FACILITY_INITIAL_WEATHER actualnormalcareer/B41A-before-first-input/raw450cell="+cell+"/independent2-3-5-LCG/CB1-CB2-CB3/sourceWeatherNotFullDay");
 Check(initialPaletteState[0xc2d6]==0&&initialPaletteState[0x535]==24,"sourceinitial normalC2D6zero/clock24");
 Check(template[0xa4aa]==0&&(initialPaletteState[0xcb3]&15)==0&&initialPaletteState[0xa4aa]==1,"initial B332 FEA9914 tick24/A50C returns1 publishedA4AA afterweather");
 Check(city.DailyFleetCursor==24&&city.DailyCyclePhase==JohnPortDayCycle.Phase.Activity,"fresh persistent B41A cursor24 awaitinggenuineBC67 not reconstructed from535");
 byte[] cycleAnchor=((JohnPortDayCycle)Field(city,"portDayCycle")).State();for(int i=0;i<65536;i++)Check(cycleAnchor[i]==initialPaletteState[i],"actual cycle first suspension fullDS ownership "+i);
 Debug.Log("PASS FACILITY_INITIAL_CYCLE freshB41A-CAD24/after-first-weather-and-B332/cursor24-awaitingBC67/fullDS65536/sharedRNG-no-extra-draw; NOT terminalresume-or-sleep");
 Debug.Log("PASS FACILITY_INITIAL_ACTIVITY actualnormalcareer/B332-FEA9914/tick24-A50C/A4AA0-to1/unchanged-current-target/no-extra-RNG/no-skipped-palette-wait; NOT repeatedactivity-or-sleep");
 for(int i=0;i<48;i++)Check(initialPaletteState[0x8c36+i]==paletteBank[112+i]&&initialPaletteState[0xbcd6+i]==paletteBank[112+i],"actualinitial8DA0-completedcurrent+target "+i);
 Debug.Log("PASS FACILITY_INITIAL_PALETTE actualcityready/source8DA0-99CE/currentBCD6-target8C36-96bytes/A50C-invert0/not-preblack-or-first-fade-proof");
 if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilitySleepReturnTest")>=0){folder="Builds/FacilitySleepReturnValidation";Directory.CreateDirectory(folder);var sleep=ActualAccommodation();while(sleep.MoveNext())yield return sleep.Current;yield break;}
 if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityDailyReturnTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityExtendedReturnTest")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityClockedStoryTest")>=0){folder=Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityClockedStoryTest")>=0?"Builds/FacilityClockedStoryValidation":Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityExtendedReturnTest")>=0?"Builds/FacilityExtendedReturnValidation":"Builds/FacilityDailyReturnValidation";Directory.CreateDirectory(folder);var daily=ClockedFacilityReturns();while(daily.MoveNext())yield return daily.Current;yield break;}
 if(Array.IndexOf(Environment.GetCommandLineArgs(),"-facility10Test")>=0){folder="Builds/Facility10Validation";Directory.CreateDirectory(folder);var ten=Facility10Continuation();while(ten.MoveNext())yield return ten.Current;yield break;}
 var visits=new[]{Visit(5,new[]{0x57},new[]{16}),Visit(2,new[]{0x7d,0x7e,0x7f},new[]{11,11,11}),Visit(3,new[]{0x85,0x86},new[]{11,11}),Visit(4,new[]{0xb3,0xb4},new[]{11,11}),Visit(1,new[]{0x38,0x39,0x3a,0x3b,0x3c,0x3d,0x3e},new[]{20,20,20,20,2,2,2}),Visit(1,new[]{0x37},new[]{20})};foreach(var v in visits)while(v.MoveNext())yield return v.Current;
 WalkTo(38,36);byte[] before6=city.Slot7State;long factor6=(short)(before6[0x12dc]|before6[0x12dd]<<8)+(long)before6[0x12da];uint seed6=unchecked((uint)((before6[0x532]*(long)before6[0x533]*factor6+before6[0x534]+city.CityTime)*256L));seed6=unchecked(seed6*0x5d588b65u+1u);int draw6=(int)((seed6>>8)&0x7fff)%3;int msg6=0xb3+draw6*2;var sixth=Visit(6,new[]{msg6,msg6+1},new[]{11,11});while(sixth.MoveNext())yield return sixth.Current;Check(city.Slot7State[0xb876]==6,"public6 actual facility retained");Debug.Log("PASS FACILITY_ENTRANCE_SLOT6 public66-1ec/full-prefix-and-tail/original-wildcard/realwalk/no-eligibility-forcing");
 WalkTo(31,60);byte[] before8=city.Slot7State;long factor8=(short)(before8[0x12dc]|before8[0x12dd]<<8)+(long)before8[0x12da];uint seed8=unchecked((uint)((before8[0x532]*(long)before8[0x533]*factor8+before8[0x534]+city.CityTime)*256L));seed8=unchecked(seed8*0x5d588b65u+1u);int msg8=0xb3+2*(int)((seed8>>8)&0x7fff)%6;var eighth=Visit(8,new[]{msg8,msg8+1},new[]{11,11});while(eighth.MoveNext())yield return eighth.Current;Check(!city.OrdinaryOpen,"initial slot8 source F8 must not admit services");Debug.Log("PASS FACILITY_ENTRANCE_SLOT8 initial-source-wildcard/original-GRAPH14/realwalk/return0/no-forced-services");
 var ninth=Visit(9,new[]{0xad},new[]{11});while(ninth.MoveNext())yield return ninth.Current;Check(city.Slot7State[0xde6]==1&&city.Slot7State[0xde7]==0,"slot9 literal word63=1 retained");Debug.Log("PASS FACILITY_ENTRANCE_SLOT9 initial-MSGAD/bounded34bytes/14originalglyphs/GRAPH15/one-wait/return0");
 Check(city.Slot7State[0xcd6]==0x10,"natural initial dialogue flag4");WalkTo(69,50);Check(city.TryCityStep(0,-1)&&city.StoryOpen,"story continuation slot7");for(int i=0;i<33;i++){yield return null;Check(city.AdvanceStory(13),"event07 wait");}Check(city.Slot7Complete&&city.Slot7State[0xcd6]==0x11,"retain flag4 through event07, no state reset");Debug.Log("PASS FACILITY_ENTRANCE_CONTINUATION six-real-visits/flag4-retained/event07-33waits/ship-companion/no-reset/CA04-logical4-resource2");
 // Interleave a genuine facility visit after07: its retained ordinary DS
 // used to shadow event09's money and flag writes even after all23 waits.
 WalkTo(31,60);byte[] between=city.Slot7State;long betweenFactor=(short)(between[0x12dc]|between[0x12dd]<<8)+(long)between[0x12da];uint betweenSeed=unchecked((uint)((between[0x532]*(long)between[0x533]*betweenFactor+between[0x534]+city.CityTime)*256L));betweenSeed=unchecked(betweenSeed*0x5d588b65u+1u);int betweenDraw=(int)((betweenSeed>>8)&0x7fff)%3;int[] betweenMessages=betweenDraw==0?new[]{0xb9,0xba}:new[]{betweenDraw==1?0xbb:0xbc};int[] betweenMusic=new int[betweenMessages.Length];for(int k=0;k<betweenMusic.Length;k++)betweenMusic[k]=11;var betweenVisit=Visit(8,betweenMessages,betweenMusic);while(betweenVisit.MoveNext())yield return betweenVisit.Current;Check(Field(city,"ordinaryState")!=null&&city.Slot7State[0xcd6]==0x11,"real interleaved retained ordinary owner");
 int[] pages09=new int[23],music09=new int[23];for(int i=0;i<23;i++){pages09[i]=0x40+i;music09[i]=20;}var next=Visit(1,pages09,music09);while(next.MoveNext())yield return next.Current;Check(city.Event09Complete&&city.Slot7State[0xcd6]==0x31&&city.Money==1000,"event09 retains flag4 and money");CheckMoneyRaster(1000,"event09-return");
 int[] pages10=new int[17],music10=new int[17];for(int i=0;i<17;i++){pages10[i]=1+i;music10[i]=11;}next=Visit(7,pages10,music10);while(next.MoveNext())yield return next.Current;Check(city.Event10Complete&&city.Slot7State[0xcd6]==0x33,"event10 retains flag4");
 next=Visit(2,new[]{0x80,0x81,0x82,0x83},new[]{11,11,11,11});while(next.MoveNext())yield return next.Current;Check(city.Event11Complete&&city.Slot7State[0xcd6]==0x3b&&city.Slot7State[0x2ea9]==16,"event11 ship10 retains flag4");
 WalkTo(48,8);Check(city.TryCityStep(0,-1)&&city.Slot5BlockedOpen&&city.OrdinaryWaiting,"postship palace original58 with flag4 retained");yield return null;yield return new WaitForEndOfFrame();Capture("facility5-postship-58");Check(FindObjectOfType<TitleMusicPlayer>().Resource==16,"postship facility5 music");Check(city.OrdinaryKey(13)&&!city.OrdinaryOpen,"postship refusal return");Check(city.Slot7State[0xcd6]==0x3b,"postship preserves flags");Debug.Log("PASS FACILITY_ENTRANCE_FULL_STORY initial-dialogues/event07/event09-23pages/event10-17pages/event11-ship10/postship58/flag4-preserved/no-reset/no-forced-story-state");
 WalkTo(38,36);byte[] post6=city.Slot7State;long factorPost=(short)(post6[0x12dc]|post6[0x12dd]<<8)+(long)post6[0x12da];uint seedPost=unchecked((uint)((post6[0x532]*(long)post6[0x533]*factorPost+post6[0x534]+city.CityTime)*256L));seedPost=unchecked(seedPost*0x5d588b65u+1u);int drawPost=(int)((seedPost>>8)&0x7fff)%3;int[] postMessages=drawPost==0?new[]{0xb9,0xba}:new[]{drawPost==1?0xbb:0xbc};
 Check(city.TryCityStep(0,-1)&&city.StoryOpen,"postship slot6 original entrance");steps++;uint postRng=city.CurrentRandomState;foreach(int msg in postMessages){Check(city.StoryMessage==msg,"postship slot6 source message");yield return null;yield return new WaitForEndOfFrame();Capture("facility6-postship-"+msg.ToString("x"));Check(city.AdvanceStory(13),"postship slot6 wait");Check(city.CurrentRandomState==postRng,"postship slot6 wait RNG");}
 Check(city.OrdinaryOpen&&!city.StoryOpen&&city.OrdinarySelection==0,"postship slot6 admitted MENU1");byte[] menu6=city.Slot7State;yield return null;yield return new WaitForEndOfFrame();Capture("facility6-postship-menu1");Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.OrdinaryKey(31)&&city.OrdinarySelection==0,"MENU1 two rows and wrap");Check(city.OrdinaryKey(13),"MENU1 row0 submit");var parentJob=ParentMenuRestore(1);while(parentJob.MoveNext())yield return parentJob.Current;Check(city.OrdinaryNotice,"MENU1 pending service visible refusal");Check(city.OrdinaryKey(13),"MENU1 notice dismissed");var exit1=CheckSpecialMenuReturn("MENU1");while(exit1.MoveNext())yield return exit1.Current;byte[] after6=city.Slot7State;for(int j=0;j<65536;j++)Check(menu6[j]==after6[j],"MENU1 controls mutated DS "+j);Check(after6[0xcd6]==0x3b&&after6[0x2ea9]==16,"postship6 preserves ship/story");yield return null;yield return new WaitForEndOfFrame();Capture("facility6-postship-return");Debug.Log("PASS FACILITY_POSTSHIP_SLOT6 original-wildcard-F2/MENU1-two-rows/wrap/notice-and-Esc/fullDS64K-preserved/no-fake-service");
 var country=CountryInformation();while(country.MoveNext())yield return country.Current;
 var quote=QuoteSourcePosition();while(quote.MoveNext())yield return quote.Current;
 var bank=ActualSlot8();while(bank.MoveNext())yield return bank.Current;
 var crew=ActualCrewDistribution();while(crew.MoveNext())yield return crew.Current;
 var hire=ActualCrewHire();while(hire.MoveNext())yield return hire.Current;
 }
 IEnumerator HireBusy(){
  var restores=new List<JohnWindowRestore>();var palettes=new List<JohnPaletteTransition>();int guard=0;
  while(city.CrewHirePhase==JohnCrewHireVisit.Phase.Restore||city.CrewHirePhase==JohnCrewHireVisit.Phase.Palette){var v=Field(city,"crewHire");var r=(JohnWindowRestore)Field(v,"restore");var p=(JohnPaletteTransition)Field(v,"palette");if(r!=null&&!restores.Contains(r))restores.Add(r);if(p!=null&&!palettes.Contains(p))palettes.Add(p);Check(++guard<600,"hire exclusiveowner timeout");Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(520,348)&&!city.OrdinaryWaitMouse(0)&&!city.TryCityIdleStep(),"hirebusy captures all APIs");city.OpenSystemMenu();Check(!city.SystemMenuOpen,"hirebusy F10 excluded");yield return null;}
  int total=0;foreach(var r in restores){int height=(int)Field(r,"height");Check(r.Finished&&r.Waits==height/16+1,"hire actual796D exact finalwait");total+=r.Waits;}foreach(var p in palettes)Check(p.Finished&&p.ChangedPasses==p.WaitsCompleted,"595B everychangedpass incllast waits");
  Debug.Log("PASS FACILITY_HIRE_BUSY restores="+restores.Count+"/waits="+total+"/palettes="+palettes.Count+"/exclusive-finalwait-beforepublication");Check(!city.OrdinaryKey(13)&&!city.TryCityIdleStep(),"hire completedframeguard");yield return null;
 }
 IEnumerator ActualCrewHire(){
  WalkTo(54,35);Check(city.TryCityStep(0,-1)&&city.OrdinaryWaiting,"naturalhireentrygreeting11");steps++;Check(city.OrdinaryKey(13)&&city.OrdinarySelection==0,"hireMENU0F row0");
  for(int route=0;route<2;route++){
   byte[] initial=city.Slot7State;uint cash=city.Money;Check((initial[0xcb0]&1)==0&&(initial[0x2ea1]|initial[0x2ea2]<<8)==0,"naturalcrew0 row0admitted withoutforcing");
   Check((route==0?city.OrdinaryClick(500,160):city.OrdinaryKey(13))&&city.ParentMenuRestoring,"hireparent topedgepointer160 orkeyboard source11waits");for(int n=0;city.ParentMenuRestoring;n++){Check(n<240&&!city.OrdinaryKey(13),"hireparentexclusive");yield return null;}Check(city.ParentMenuRestoreWaits==11&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Wait,"parentrestored beforeadmission");yield return null;
   if(city.CrewHireMessage==0x1f){Check(city.OrdinaryKey(13)&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Choice,"naturallowfactor original20yesno");Check(city.OrdinaryKey(13),"admissionrealYes");var admit=HireBusy();while(admit.MoveNext())yield return admit.Current;}
   Check(city.CrewHireMessage==0x21&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Wait,"57D8 player21name-emptyrank0");if(route==0){yield return new WaitForEndOfFrame();Capture("facility1-hire-player21");}
   Check(city.OrdinaryKey(13),"player21 ACK");var busy=HireBusy();while(busy.MoveNext())yield return busy.Current;Check(city.CrewHirePhase==JohnCrewHireVisit.Phase.Wait&&(city.CrewHireMessage==0x79||city.CrewHireMessage==0x7a),"naturalpositive supply notforced");
   if(route==0){yield return new WaitForEndOfFrame();Capture("facility1-hire-supply");}Check(city.OrdinaryKey(13)&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Quantity&&city.CrewHireValue==0&&city.CrewHireMaximum>=1,"original22-7C-7D numeric0");
   byte[] numeric=city.Slot7State;uint rng=city.CurrentRandomState;Check(!city.OrdinaryKey(32),"hire numericSpaceignored");yield return null;yield return null;Check(city.CurrentRandomState==rng,"hire numeric2UpdateRNGfree");byte[] numericAfter=city.Slot7State;for(int i=0;i<65536;i++)Check(numericAfter[i]==numeric[i],"hire numericidleDS");
   if(route==0){yield return new WaitForEndOfFrame();Capture("facility1-hire-quantity0");}else Check(city.OrdinaryKey(49)&&city.CrewHireValue==1,"naturalpurchase1");
   Check(city.OrdinaryKey(13),"purchasequantityconfirm");busy=HireBusy();while(busy.MoveNext())yield return busy.Current;
   if(route==0){Check(city.CrewHirePhase==null&&city.OrdinarySelection==0&&city.Money==cash&&(city.Slot7State[0xcb0]&1)==0,"zero purchase nocharge-noCB0 originalparent");continue;}
   int port=numeric[0xc2dc]|numeric[0xc2dd]<<8;int unit=(numeric[port]|numeric[port+1]<<8)/20+5;
   Check(city.CrewHirePhase==JohnCrewHireVisit.Phase.Table&&city.Money==cash-(uint)unit&&(city.Slot7State[0xcb0]&1)==0,"chargeafter numeric10 THENpanel10 beforeallocation");yield return new WaitForEndOfFrame();Capture("facility1-hire-table87");
   Check(city.OrdinaryKey(13),"actualTABLErow0 mapDS538");busy=HireBusy();while(busy.MoveNext())yield return busy.Current;Check(city.CrewHirePhase==JohnCrewHireVisit.Phase.Quantity&&city.CrewHireMaximum==1&&city.CrewHireValue==0,"pre595B palette/draw thennumeric noextraACK");yield return new WaitForEndOfFrame();Capture("facility1-hire-595b-allocation");
   Check(city.OrdinaryKey(49)&&city.OrdinaryKey(13),"actualallocation1");busy=HireBusy();while(busy.MoveNext())yield return busy.Current;Check(city.CrewHirePhase==JohnCrewHireVisit.Phase.Wait&&city.Slot7State[0x2ea1]==1&&(city.Slot7State[0xcb0]&1)==0,"postwrite595B ACK beforefinalCB0");yield return new WaitForEndOfFrame();Capture("facility1-hire-595b-result");
   Check(city.OrdinaryKey(13)&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Table,"poolzero stilloriginalTABLE");Check(city.OrdinaryKey(27),"TABLEcancelpoolzero");busy=HireBusy();while(busy.MoveNext())yield return busy.Current;
   byte[] end=city.Slot7State;Check(city.CrewHirePhase==null&&city.OrdinaryOpen&&!city.OrdinaryNotice&&city.Money==cash-(uint)unit&&end[0x2ea1]==1&&end[0x52f0]==60&&(end[0xcb0]&1)==1,"naturalpositivehire finishedonlyonTABLEexit");
   for(int i=0;i<65536;i++){bool allowed=i==0x538||i==0x539||i>=0x12ae&&i<=0x12b1||i==0x2ea1||i==0x2ea2||i==0x52f0||i==0xcb0||i==0xa14c||i>=0x8c36&&i<0x8c66||i>=0xbcd6&&i<0xbd06;Check(allowed||end[i]==initial[i],"actualhire fullDSbounds "+i);}
   Check(!city.OrdinaryKey(13)&&city.CrewHirePhase==null,"dailyhire row0 remainsvisibleDISABLED");yield return new WaitForEndOfFrame();Capture("facility1-hire-return-menu0f");
  }
  Check(city.Slot7State[0xa14c]==1,"source799F disabledmask published beforeselector");
  Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.OrdinaryKey(13),"afterhire distribution row1");for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"afterhire parentrestoretimeout");yield return null;}yield return null;Check(city.Slot7State[0xa14c]==0,"source4556 maskcleared afterrestore BEFOREcallback");
  Check(city.OrdinaryKey(13),"naturalcrew1 TABLEselection");var reduction=CrewRestore();while(reduction.MoveNext())yield return reduction.Current;Check(city.CrewDistributionMaximum==1&&city.CrewDistributionValue==0,"naturalonecrew reductionmax1/initial0");yield return new WaitForEndOfFrame();Capture("facility1-crew-positive-quantity");
  Check(city.OrdinaryKey(13),"naturalreduce1to0 confirmnumeric");reduction=CrewRestore();while(reduction.MoveNext())yield return reduction.Current;Check(city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.Confirmation&&city.Slot7State[0x2ea1]==1,"reduction noearlycrewwrite beforeYes");yield return new WaitForEndOfFrame();Capture("facility1-crew-positive-confirmation");
  Check(city.OrdinaryKey(13),"sourceYes reduce1to0");reduction=CrewRestore();while(reduction.MoveNext())yield return reduction.Current;Check(city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.Table&&city.Slot7State[0x2ea1]==0,"naturalreductionwrite afterchoice4THENpanel10");
  Check(city.OrdinaryKey(27),"reductionTABLEexit");reduction=CrewRestore();while(reduction.MoveNext())yield return reduction.Current;Check(city.CrewDistributionPhase==null&&city.Slot7State[0x52f0]==0&&city.Slot7State[0xa14c]==1&&(city.Slot7State[0xcb0]&1)==1,"5C3E cleanup plus799F currentdaily mask");Check(!city.OrdinaryKey(13)&&city.CrewHirePhase==null,"hire remainsDISABLED afterdistribution callback");yield return new WaitForEndOfFrame();Capture("facility1-crew-positive-return");
  Debug.Log("PASS FACILITY_CREW_POSITIVE_REDUCTION naturalhire1-then-distribution0/max1-initial0/Yes-choice4-THENpanel10-beforewrite/5C3E-statezero/A14C-parent1-selectorclear0-parent1/CB0-retained-row0-visible-disabled/no-crew-cash-RNGforcing");
  var drink=ActualDrink();while(drink.MoveNext())yield return drink.Current;
  Check(city.OrdinaryKey(27)&&!city.OrdinaryOpen&&city.Slot7State[0xa14c]==0,"hire parentreturncity selectorwordcleared");
  byte[] selected=city.Slot7State;byte[] goal=new JohnPortPaletteState(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-palettes.bytes"))).CityTarget(city.CityTime);var transition=(JohnPaletteTransition)Field(city,"cityPaletteReturn");Check(transition!=null,"positive595B requires real outer city convergence");int expected=0;for(int i=0;i<48;i++){Check(selected[0x8c36+i]==goal[i],"7A04 citytarget copied8C36");expected=Math.Max(expected,Math.Abs(selected[0xbcd6+i]-goal[i]));}uint paletteRng=city.CurrentRandomState;
  for(int n=0;Field(city,"cityPaletteReturn")!=null;n++){Check(n<240,"citypalette returntimeout");Check(!city.TryCityIdleStep()&&!city.TryCityStep(0,1)&&!city.CityInput(32,320,240)&&!city.OrdinaryKey(13)&&!city.OpenOperationMenu(0),"citypalette exclusive APIs");city.OpenSystemMenu();Check(!city.SystemMenuOpen,"citypalette F10excluded");yield return null;}
  Check(transition.Finished&&transition.ChangedPasses==expected&&transition.WaitsCompleted==expected&&expected>0,"citypalette allchangingpassesincllast waited");Check(!city.TryCityIdleStep()&&!city.OpenOperationMenu(0),"citypalette completionframe exclusion");byte[] converged=city.Slot7State;for(int i=0;i<65536;i++)Check(i>=0xbcd6&&i<0xbd06?converged[i]==goal[i-0xbcd6]:converged[i]==selected[i],"citypalette authoritativeDS no crew-money rollback");Check(city.CurrentRandomState==paletteRng,"citypalette noRNG");
  Debug.Log("PASS FACILITY_HIRE_CITY_PALETTE source7A04-98CE-8C36-outerB386-99E8/changedpasses="+expected+"/everyF1incllast/DS65536-onlyBCD6/no-crew-money-rollback/RNGfree/allAPIs-F10-finalframe-exclusive");yield return null;yield return new WaitForEndOfFrame();Capture("facility1-hire-return-city");
  Debug.Log("PASS FACILITY_CREW_HIRE naturalwalk-MENU0Frow0/noeligibility-cash-crew-RNGforcing/56F5admission/57D8player21-emptyrank0-clerk69supply/zero-nopayment-noCB0/positive1-numeric10-THENpanel10-charge/pre595B-palette-numeric/postwrite595B-ACK-TABLE-evenpoolzero/exit-weight60-CB0OR1/dailyrow0disabled/parent-city/fullDSbounds");
 }
 IEnumerator ActualDrink(){
  for(int quantity=0;quantity<=1;quantity++){
   byte[] before=city.Slot7State;uint cash=city.Money;
   yield return null;
   for(int move=0;city.OrdinarySelection!=2;move++)Check(move<6&&city.OrdinaryKey(31),"drink navigate actualparent selection");
   Check(city.OrdinarySelection==2&&city.OrdinaryKey(13),"naturalMENU0F drinkrow2");
   Check(city.ParentMenuRestoring&&city.ParentMenuRestoreWaits==0&&city.DrinkOwner==null,"drink actualparent796D started not stalewaitcounter");
   for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"drinkparent bounded");yield return null;}
   Check(city.ParentMenuRestoreWaits==11&&city.DrinkPhase==JohnDrinkVisit.Phase.Quantity&&city.DrinkValue==0&&city.DrinkMaximum>=1,"drinkMSG13 directlynumeric0 afterparent11");yield return null;
   var owner=city.DrinkOwner;uint rng=city.CurrentRandomState;Check(!city.OrdinaryKey(32),"drinknumeric Spaceignored");yield return null;Check(city.CurrentRandomState==rng&&city.Money==cash,"drinknumeric idle noRNGcash");
   yield return new WaitForEndOfFrame();Capture("facility1-drink-quantity"+quantity);
   if(quantity==1)Check(city.OrdinaryKey(49)&&city.DrinkValue==1,"drink actualquantity1");Check(city.OrdinaryKey(13),"drink confirm");
   for(int n=0;owner.Stage==JohnDrinkVisit.Phase.Restore;n++){Check(n<240&&city.Money==cash&&city.CurrentRandomState==rng,"drink noearlypayment-RNG duringnumeric796D");Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(520,348)&&!city.TryCityIdleStep(),"drinknumericrestore inputexclusive");yield return null;}
   Check(owner.NumericRestore.Finished&&owner.NumericRestore.Waits==10,"drinknumeric10incllast");
   if(quantity==0){Check(city.DrinkPhase==null&&owner.EventOwner==null&&city.Money==cash&&city.CurrentRandomState==rng,"drinkzero noevent-payment-RNG");}
   else{
    int price=new JohnDrinkResources(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-drink-resources.bytes"))).SourceData(0x7be)[0];
    Check(owner.EventOwner!=null&&owner.EventOwner.Stage==JohnDrinkEventVisit.Phase.Wait&&city.Money==cash-(uint)price,"drinkpositive exactregionalcost then generatedintro");
    var randomCheck=new JohnSourceRandom(rng);randomCheck.Next(0x3fff);randomCheck.Next(7);Check(city.CurrentRandomState==randomCheck.State,"drink generatedtwo ordered shareddraws");
    yield return null;yield return new WaitForEndOfFrame();Capture("facility1-drink-generated-intro");
    int pages=0;while(owner.EventOwner.Stage==JohnDrinkEventVisit.Phase.Wait){Check(++pages<6&&city.OrdinaryKey(13),"drinkoriginal pageACK");yield return null;}
    uint finalRng=city.CurrentRandomState;
    for(int n=0;city.DrinkPhase!=null;n++){Check(n<240&&!city.OrdinaryKey(13)&&!city.TryCityIdleStep()&&city.CurrentRandomState==finalRng,"drinkfinal796D exclusive");yield return null;}
    Check(owner.EventOwner.RestoreOwner.Finished&&owner.EventOwner.RestoreOwner.Waits==10,"drink onefinalpanel10incllast");
   }
   byte[] published=city.Slot7State;for(int i=0;i<65536;i++){bool allowed=quantity==1&&(i>=0x12ae&&i<=0x12b1||i==0xaee8||i==0xd62);Check(allowed||published[i]==before[i],"drink wholeDS bounds "+i);}
   yield return null;Check(city.OrdinaryOpen&&!city.OrdinaryNotice,"drinkparent returned business notnotice");yield return new WaitForEndOfFrame();Capture("facility1-drink-return"+quantity);
   Debug.Log("PASS FACILITY_DRINK quantity="+quantity+"/naturalMENU0Frow2/parent11/numeric0-noextraACK/numeric10-beforepayment/sharedgenerated2draws/onefinalpanel10/return-no-forcing");
   // Next visit navigates from the actual reopened parent selection; no selector writes.
  }
  // Observe live row4 prerequisites after the genuine connected career path;
  // never substitute init-template fields or force eligibility for the next owner.
  byte[] serviceState=city.Slot7State;int recipient=serviceState[0xaeee]|serviceState[0xaeef]<<8;
  Check(recipient>0&&recipient<=65536-19,"live row4 recipient bounds");
  byte[] record=new byte[19];Array.Copy(serviceState,recipient,record,0,19);
  int candidates=new JohnFacility1ServiceGift(serviceState,(ushort)recipient).Candidates.Length;
  int occupied=0;for(int i=0;i<20;i++)if(serviceState[0x2e57+i]!=255){occupied++;int id=serviceState[0x2e57+i];byte[] item=new byte[20];Array.Copy(serviceState,0x8248+20*id,item,0,20);Debug.Log("FACILITY_SERVICE_INVENTORY slot="+i+"/id="+id+"/record20="+BitConverter.ToString(item));}
  int player=serviceState[0xc2ce]|serviceState[0xc2cf]<<8;
  Check(player<=65536-50,"live row4 player bounds");
  Debug.Log("FACILITY_SERVICE_LIVE recipient="+recipient.ToString("X4")+"/record19="+BitConverter.ToString(record)+"/serviceCandidates="+candidates+"/inventoryOccupied="+occupied+"/actor31="+serviceState[player+49].ToString("X2")+"/D5E="+serviceState[0xd5e]+"/D5F="+serviceState[0xd5f]+"/D74="+(serviceState[0xd74]|serviceState[0xd75]<<8)+"/read-only-observation-not-service-acceptance");
  byte[] serviceAfter=city.Slot7State;for(int i=0;i<65536;i++)Check(serviceAfter[i]==serviceState[i],"service live observation fullDSimmutable");
  var services=ActualService();while(services.MoveNext())yield return services.Current;
 }
 IEnumerator ServiceRestore(){
  for(int n=0;city.ServiceOwner!=null&&city.ServiceOwner.Busy;n++){
   Check(n<300&&!city.OrdinaryKey(13)&&!city.OrdinaryClick(520,180)&&!city.OrdinaryWaitMouse(1)&&!city.TryCityIdleStep(),"service796D exclusive actual APIs");yield return null;
  }
  yield return null;
 }
 IEnumerator ServiceRow(int row){
  for(int n=0;city.ServiceOwner.Selection!=row;n++)Check(n<8&&city.OrdinaryKey(31),"service navigate real source selector");
  Check(city.OrdinaryKey(13),"service source selector Enter");var restore=ServiceRestore();while(restore.MoveNext())yield return restore.Current;
 }
 IEnumerator ActualService(){
  byte[] before=city.Slot7State;uint cash=city.Money;
  yield return null;for(int n=0;city.OrdinarySelection!=4;n++)Check(n<6&&city.OrdinaryKey(31),"service navigate actualMENU0Frow4");
  Check(city.OrdinaryKey(13),"service naturalrow4");Check(city.ParentMenuRestoring&&city.ParentMenuRestoreWaits==0&&city.ServiceOwner==null,"service actualparent796D started not stalewaitcounter");for(int n=0;city.ParentMenuRestoring;n++){Check(n<240&&city.Money==cash,"serviceparent noearlyfee");yield return null;}
  Check(city.ParentMenuRestoreWaits==11&&city.ServicePhase==JohnServiceVisit.Phase.Wait&&city.ServiceOwner.MessageId==0x92&&city.Money==cash,"service92 realentry before fee");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility1-service-entry92");
  var owner=city.ServiceOwner;Check(city.OrdinaryKey(13)&&city.Money==cash-10&&owner.Stage==JohnServiceVisit.Phase.Menu,"service entryACK pays10 once");
  foreach(int row in new[]{0}){
   var selected=ServiceRow(row);while(selected.MoveNext())yield return selected.Current;
   Check(owner.Stage==JohnServiceVisit.Phase.Wait&&owner.MessageId==(row==0?0x138:0x14a),"service realgift empty message with portrait");
   yield return new WaitForEndOfFrame();Capture("facility1-service-gift"+row);
   Check(city.OrdinaryWaitMouse(1),"service gift rightACK");var restore=ServiceRestore();while(restore.MoveNext())yield return restore.Current;
   Check(owner.Stage==JohnServiceVisit.Phase.Menu&&owner.MenuId==14&&owner.RestoreOwner.Waits==10&&city.Money==cash-10,"service gift exactlyone panel10 no secondfee");
  }
  var giftRow=ServiceRow(1);while(giftRow.MoveNext())yield return giftRow.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Inventory&&owner.InventoryOwner.Stage==JohnInventoryGiftVisit.Phase.Table&&city.Slot7State[0x2e57]==52,"service actualpositive52 TABLE8D not empty14A");
  yield return new WaitForEndOfFrame();Capture("facility1-service-inventory-table8d");
  Check(city.OrdinaryKey(13),"gift52 select realTABLE");var giftRestore=ServiceRestore();while(giftRestore.MoveNext())yield return giftRestore.Current;
  Check(owner.InventoryOwner.Stage==JohnInventoryGiftVisit.Phase.Choice&&owner.InventoryOwner.RestoreOwner.Waits==13&&city.Slot7State[0x2e57]==52,"gift52 TABLE13wait then95B0/47FC noearlyconsume");
  yield return new WaitForEndOfFrame();Capture("facility1-service-inventory-choice");
  Check(city.OrdinaryKey(27),"gift52 realNo");giftRestore=ServiceRestore();while(giftRestore.MoveNext())yield return giftRestore.Current;
  Check(owner.InventoryOwner.Stage==JohnInventoryGiftVisit.Phase.Table&&owner.InventoryOwner.RestoreOwner.Waits==4&&city.Slot7State[0x2e57]==52,"gift52 No4waitreturnsTABLE noACK-noConsume");
  Check(city.OrdinaryKey(13),"gift52 reselect");giftRestore=ServiceRestore();while(giftRestore.MoveNext())yield return giftRestore.Current;
  Check(city.OrdinaryKey(13),"gift52 realYes");giftRestore=ServiceRestore();while(giftRestore.MoveNext())yield return giftRestore.Current;
  Check(owner.InventoryOwner.Stage==JohnInventoryGiftVisit.Phase.Wait&&owner.InventoryOwner.MessageId==0x141&&owner.InventoryOwner.RestoreOwner.Waits==4&&city.Slot7State[0x2e57]==52,"gift52 Yes4wait then141+144 beforecommit");
  yield return new WaitForEndOfFrame();Capture("facility1-service-inventory-response141");Check(city.OrdinaryWaiting&&!city.OrdinaryWaitMouse(2)&&city.OrdinaryWaitMouse(1),"gift52 inventorywait rightmouseACK/middlerefusal");
  Check(owner.InventoryOwner.Stage==JohnInventoryGiftVisit.Phase.Wait&&owner.InventoryOwner.MessageId==0x145&&city.Slot7State[0x2e57]==52,"gift52 145 secondACK required beforeconsume");
  yield return new WaitForEndOfFrame();Capture("facility1-service-inventory-response145");var giftOwner=owner.InventoryOwner;Check(city.OrdinaryKey(13)&&city.Slot7State[0x2e57]==255,"gift52 finalACK consumesfirst52");giftRestore=ServiceRestore();while(giftRestore.MoveNext())yield return giftRestore.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Menu&&giftOwner.RestoreOwner.Waits==10&&city.Money==cash-10,"gift52 callbackonepanel10 noouterduplicate/noextraFee");
  var emptyGift=ServiceRow(1);while(emptyGift.MoveNext())yield return emptyGift.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Wait&&owner.MessageId==0x14a,"gift52 naturalconsumption leaves actualempty14A");Check(city.OrdinaryKey(13),"nowempty14AACK");giftRestore=ServiceRestore();while(giftRestore.MoveNext())yield return giftRestore.Current;
  var info=ServiceRow(3);while(info.MoveNext())yield return info.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Menu&&owner.MenuId==13&&owner.MessageId==0x18e&&owner.Selection==0,"service18E directlyMENU0D disabledrow0 at0");Check(!city.OrdinaryKey(13)&&owner.Stage==JohnServiceVisit.Phase.Menu,"service info row0 visible disabled");
  uint rng=city.CurrentRandomState;var first=ServiceRow(1);while(first.MoveNext())yield return first.Current;
  var expected=new JohnSourceRandom(rng);expected.Next(50);Check(owner.Stage==JohnServiceVisit.Phase.Wait&&owner.MessageId==0x198&&city.CurrentRandomState==expected.State,"service hint rand50 exact success relation100");
  Check(city.OrdinaryKey(13),"service hint1 ACK");var second=ServiceRow(2);while(second.MoveNext())yield return second.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Wait&&owner.MessageId==0x194&&city.CurrentRandomState==expected.State,"service secondhint noRNG");Check(city.OrdinaryKey(13)&&city.OrdinaryKey(27),"service hint2 ACK/infoEsc");
  var panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;Check(owner.MenuId==14&&owner.RestoreOwner.Waits==10,"service info callerpanel10");
  var appointment=ServiceRow(2);while(appointment.MoveNext())yield return appointment.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Appointment&&owner.AppointmentOwner.RowCount==7&&owner.AppointmentOwner.MessageId==0x216,"service actualrelation100 requires newappointment not215shortcut");
  yield return new WaitForEndOfFrame();Capture("facility1-service-appointment-country7");
  Check(city.OrdinaryKey(27),"service firstappointmentcancel");panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;Check(owner.Stage==JohnServiceVisit.Phase.Menu,"service firstcancel rootreturn");
  appointment=ServiceRow(2);while(appointment.MoveNext())yield return appointment.Current;
  Check(city.OrdinaryKey(13),"service appointment country0");panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;
  Check(owner.AppointmentOwner.RowCount==3&&owner.AppointmentOwner.MessageId==0x217&&owner.AppointmentOwner.RestoreOwner.Waits==13,"service country13restore beforedetail3/noACK");
  yield return new WaitForEndOfFrame();Capture("facility1-service-appointment-detail3");rng=city.CurrentRandomState;expected=new JohnSourceRandom(rng);int draw=expected.Next(3);
  Check(city.OrdinaryKey(13),"service appointment detail0");panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;
  Check(owner.AppointmentOwner.Stage==JohnServiceAppointmentVisit.Phase.Wait&&owner.AppointmentOwner.MessageId==0x218&&owner.AppointmentOwner.RestoreOwner.Waits==7&&city.CurrentRandomState==expected.State,"service detail7restore then single rand3/218");
  int recipient=before[0xaeee]|before[0xaeef]<<8;byte[] booked=city.Slot7State;int actor=before[0xc2ce]|before[0xc2cf]<<8;int delay=draw+(110-before[recipient+15])/(5*((before[actor+49]&16)+1));
  Check(booked[recipient+16]==0&&booked[recipient+17]==delay,"service sourcebooking live relation and actor/rawbit10 denominator");
  // Read-only observation for authenticated AF52..55=01,05,07,0A detail0 range.
  // Do not force wait0, initialize other fleets, or pretend the result was visited.
  for(int fleetIndex=1;fleetIndex<5;fleetIndex++){
   int f=0x2e76+133*fleetIndex,cap=0x12b6+50*booked[f+42],portAt=0x5f54+22*booked[f+28];
   string capHex="",portHex="";for(int n=0;n<37&&booked[cap+13+n]!=0;n++)capHex+=booked[cap+13+n].ToString("X2");for(int n=0;n<18&&booked[portAt+4+n]!=0;n++)portHex+=booked[portAt+4+n].ToString("X2");
   Debug.Log("FACILITY_APPOINTMENT_OBSERVE fleet="+fleetIndex+"/xy="+BitConverter.ToString(booked,f,4)+"/status="+booked[f+27]+"/port="+booked[f+28]+"/goods="+booked[f+33]+"/flags="+booked[f+41]+"/captain="+booked[f+42]+"/surname="+capHex+"/portname="+portHex);
  }
  // Observe the complete daily fleet domain, including routes/flags0D distinct
  // from active flags29. Never fabricate eligibility or advance the clock here.
  uint observationRng=city.CurrentRandomState;int activeFleets=0;
  for(int fleetIndex=0;fleetIndex<70;fleetIndex++){
   int f=0x2e76+133*fleetIndex;if((booked[f+41]&1)==0)continue;activeFleets++;
   Debug.Log("FACILITY_SLEEP_FLEET fleet="+fleetIndex+"/record="+BitConverter.ToString(booked,f,43));
  }
  // Separate private diagnostic, NEVER publishes state/RNG/routes to gameplay.
  // Replay only B41A's first CAD..69 fleet portion, not B332/weather/dayend,
  // and log the first implementation limit rather than fabricating eligibility.
  var inputs=new JohnPortDailyInputs(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-port-daily-inputs.bytes")));
  Check((booked[0xbd7e]|booked[0xbd7f]<<8)==inputs.Count,"actual host publishes original BD7E622");
  byte[] probe=(byte[])booked.Clone();var probeRng=new JohnSourceRandom(observationRng);int processed=0;
  for(int index=booked[0xcad];index<70;index++){
   probe[0xc2ea]=(byte)index;probe[0xc2eb]=0;
   try{probe=inputs.StepFleet(probe,probeRng.Next);processed++;}
   catch(NotSupportedException limit){Debug.Log("MEASURE FACILITY_SLEEP_PRIVATE_PREFIX processed="+processed+"/firstFleet="+index+"/limit="+limit.Message+"/privateCloneOnly-NOT-elapsed-day");break;}
  }
  if(processed==70-booked[0xcad])Debug.Log("MEASURE FACILITY_SLEEP_PRIVATE_PREFIX processed="+processed+"/CAD-through69/privateCloneOnly-NOT-B332-weather-dayend-or-elapsed-day");
  byte[] observationAfter=city.Slot7State;for(int i=0;i<65536;i++)Check(observationAfter[i]==booked[i],"sleep observation fullDS immutable "+i);
  Check(city.CurrentRandomState==observationRng,"sleep observation sharedRNG immutable");
  Debug.Log("FACILITY_SLEEP_CONTEXT active="+activeFleets+"/current="+(booked[0xc2d4]|booked[0xc2d5]<<8)+"/CAE="+booked[0xcae]+"/CAD="+booked[0xcad]+"/tick="+booked[0x535]+"/viewport="+BitConverter.ToString(booked,0x6c8,3)+"/mapOrigin="+BitConverter.ToString(booked,0xbda6,6)+"/read-only-no-daily-acceptance");
  yield return new WaitForEndOfFrame();Capture("facility1-service-appointment-wait218");Check(city.OrdinaryKey(13),"service218 actualACK");panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;
  Check(owner.Stage==JohnServiceVisit.Phase.Menu&&city.Money==cash-10,"service positiveappointment return not repay");
  uint pendingRng=city.CurrentRandomState;var pending=ServiceRow(2);while(pending.MoveNext())yield return pending.Current;
  Check(owner.AppointmentOwner.Stage==JohnServiceAppointmentVisit.Phase.Wait&&owner.AppointmentOwner.MessageId==0x219&&city.CurrentRandomState==pendingRng,"service actualpending219 noextraRNG/noresultclear");
  yield return new WaitForEndOfFrame();Capture("facility1-service-appointment-pending219");Check(city.OrdinaryWaitMouse(1),"service pending219 rightACK");panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;
  Check(city.Slot7State[recipient+16]==0&&city.Slot7State[recipient+17]==delay&&city.Money==cash-10,"service pending219 preservesbooking/onefee");
  Debug.Log("PASS FACILITY_SERVICE_EXTRA inventory141-rightmouse-middle-refusal/pending219-noextraRNG-booking-preserved/rightACK-onepanel10");
  Check(city.OrdinaryKey(27),"service rootMENU0EEsc");panel=ServiceRestore();while(panel.MoveNext())yield return panel.Current;
  Check(city.ServiceOwner==null&&city.OrdinaryOpen&&!city.OrdinaryNotice,"service B6E0 parentMENU0F");
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++){bool allowed=i>=0x12ae&&i<=0x12b1||i==0x538||i==0x539||i==0x2e57||i==0xa14c||i==0xa14d||i==recipient+15||i==recipient+16||i==recipient+17;Check(allowed||after[i]==before[i],"service wholeDS bounds "+i);}
  Check(city.Money==cash-10,"service fee10 once entirechain");yield return new WaitForEndOfFrame();Capture("facility1-service-return");
  Debug.Log("PASS FACILITY_SERVICE naturalMENU0Frow4/liveAEEE-relation100/92ACK-fee10once/MENU0E-fourcallbacks/gift138-positive52-TABLE8D-No-Yes-141-144-145-finalACK-consumption-then14A-onepanel10/info18E-noACK-disabled0-hints50-noRNG/newappointment7-3-firstcancel-positive13-7waits-singleRand3-218ACK/rootEsc-B6E0-MENU0F/fullDSbounds/no-state-or-eligibilityforcing");
 }
 IEnumerator CrewRestore(){ 
  var restores=new List<JohnWindowRestore>();var expectedWaits=new List<int>();
  for(int n=0;city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.TableRestore||city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.QuantityRestore||city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.PanelRestore||city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.ConfirmationRestore;n++){
   var visit=Field(city,"crewDistribution");var restore=(JohnWindowRestore)Field(visit,"restore");if(!restores.Contains(restore)){restores.Add(restore);expectedWaits.Add(city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.TableRestore?13:city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.ConfirmationRestore?4:10);}
   Check(n<240,"crew shared796D timeout");Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(520,348)&&!city.OrdinaryWaitMouse(0)&&!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"crew restoration public APIs excluded");city.OpenSystemMenu();Check(!city.SystemMenuOpen,"crew restoration F10 excluded");yield return null;
  }
  int total=0;for(int i=0;i<restores.Count;i++){Check(restores[i].Finished&&restores[i].Waits==expectedWaits[i],"actualcrew completed796D F1 waitcount "+i);total+=restores[i].Waits;}
  Debug.Log("PASS FACILITY_CREW_RESTORE measured-objects="+restores.Count+"/completedF1waits="+total+"/lastwait-before-callback");
  Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(520,348)&&!city.TryCityIdleStep(),"crew completion frame public guard");yield return null;
 }
 IEnumerator ActualCrewDistribution(){
  WalkTo(54,35);Check(city.TryCityStep(0,-1)&&city.OrdinaryOpen&&city.OrdinaryWaiting,"natural3B ordinary1 originalgreeting11");steps++;
  Check(city.OrdinaryKey(13)&&!city.OrdinaryWaiting&&city.OrdinarySelection==0,"greeting11 opens actual MENU0F");
  byte[] initial=city.Slot7State;int descriptor=0x5892+22*initial[0x2ea8];Debug.Log("JOHN_CREW_LIVE_REFERENCES player="+initial[0x12b5]+" rank="+initial[0x125a+14*initial[0x12b5]+13]+" descriptor="+descriptor.ToString("X4")+" pictureType="+initial[descriptor+15]+" captain="+initial[0x52d4+27]+" capacity="+(initial[descriptor+18]|initial[descriptor+19]<<8));Check(initial[0x2ea9]==16&&(initial[0x2ea1]|initial[0x2ea2]<<8)==0,"genuine ship10 no crew forcing");uint money=city.Money;
  Check(city.OrdinaryKey(31)&&city.OrdinarySelection==1&&city.OrdinaryKey(13)&&city.ParentMenuRestoring,"actual row1 source259CE not fifthservice/notnotice");
  for(int n=0;city.ParentMenuRestoring;n++){Check(n<240,"MENU0F source796D timeout");Check(!city.OrdinaryKey(13)&&!city.TryCityIdleStep(),"MENU0F restoration excludes input");yield return null;}
  Check(city.ParentMenuRestoreWaits==11&&city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.Table&&!city.OrdinaryNotice,"11parentF1 waits beforeTABLE87");yield return null;yield return new WaitForEndOfFrame();Capture("facility1-crew-table87");
  Check(city.OrdinaryKey(13),"source TABLE87 select actual row0");var r=CrewRestore();while(r.MoveNext())yield return r.Current;
  Check(city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.Quantity&&city.CrewDistributionMaximum==0&&city.CrewDistributionValue==0,"sourceMSG359 actual crew0 max0 withouteligibilityforcing");
  uint rng=city.CurrentRandomState;byte[] numericBefore=city.Slot7State;Check(!city.OrdinaryKey(32),"crew numeric Space ignored");yield return null;yield return null;
  Check(city.CurrentRandomState==rng,"two actual numeric idle Update frames RNGfree");byte[] numericAfter=city.Slot7State;for(int i=0;i<65536;i++)Check(numericAfter[i]==numericBefore[i],"numeric DS unchanged "+i);
  yield return new WaitForEndOfFrame();Capture("facility1-crew-quantity0");Check(city.OrdinaryKey(13),"source numeric zero confirmed");r=CrewRestore();while(r.MoveNext())yield return r.Current;
  Check(city.CrewDistributionPhase==JohnCrewDistributionVisit.Phase.Table&&city.Money==money&&!city.OrdinaryNotice,"numeric10/panel10 restore beforeTABLE rebuild nofee");
  Check(city.OrdinaryKey(27),"source TABLE87 cancel");r=CrewRestore();while(r.MoveNext())yield return r.Current;
  Check(city.CrewDistributionPhase==null&&city.OrdinaryOpen&&!city.OrdinaryNotice&&city.OrdinarySelection==0,"source5C3E returns actual MENU0F notcity");
  byte[] primitives=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-dialogue-ui.bytes")),canvas=(byte[])Field(city,"currentIndices");int repainted=0;
  for(int row=0;row<4;row++)for(int col=0;col<3;col++)for(int part=0;part<3;part++){int px=96+128*col+(part==0?0:64),py=176+64*row+(part==1?32:0),height=part==0?64:32,source=part==2?0x3da0:0x3ca0;for(int y=0;y<height;y++)for(int x=0;x<64;x++){Check(canvas[(py+y)*640+px+x]==((primitives[source+y*8+x/8]>>(7-x%8))&1),"79F9 B6E0 lower callback pattern");repainted++;}}
  Check(repainted==98304,"actual79F9 full lower98304pixels");Debug.Log("PASS FACILITY_CREW_CALLBACK_REPAINT 79F9-B6E0-B5F6/98304-independent-lowerpixels-beforeMENU0F");
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++){bool allowed=i==0x538||i==0x539||i==0x52f0;Check(allowed||after[i]==initial[i],"actualcrew sourceDS bounds "+i);}
  Check(after[0x52f0]==0&&after[0xcb0]==initial[0xcb0]&&city.Money==money,"source zero-crew detailstate cleared only on exit/no money dailyflag");yield return new WaitForEndOfFrame();Capture("facility1-crew-return-menu0f");
  Check(city.OrdinaryKey(27)&&!city.OrdinaryOpen,"MENU0F final city exit");yield return null;yield return new WaitForEndOfFrame();Capture("facility1-crew-return-city");
  Debug.Log("PASS FACILITY_CREW_DISTRIBUTION actualwalk/retained3B-ship10-crew0/MENU0Frow1-notrow4/11parentF1-beforeTABLE87/originaltitle-name17-crewcapacity26/MSG359-actor69face31/numeric0-max0/2Updateidle-RNGfree/shared796D-table13-numeric10-panel10/input-and-completionguard/5C3E-zero-state/parentMENU0F-return/DS64Kbounds-no-money-CB0-forcing; naturalzero-only-NOT-positive-reduction-Player-certification");
 }
 IEnumerator Slot8Restore(){
  for(int i=0;city.Slot8Phase==JohnSlot8Visit.Phase.MenuRestore||city.Slot8Phase==JohnSlot8Visit.Phase.QuantityRestore||city.Slot8Phase==JohnSlot8Visit.Phase.PanelRestore;i++){Check(i<180,"bank restore timeout");Check(!city.OrdinaryKey(13)&&!city.TryCityIdleStep()&&!city.TryCityStep(0,1),"bank restore exclusive");yield return null;}
  Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(490,160)&&!city.OrdinaryWaitMouse(0)&&!city.CityInput(32,100,100)&&!city.TryTalkToNpc()&&!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"bank completionframe API guard");for(int op=0;op<4;op++)Check(!city.OpenOperationMenu(op),"bank completion operation");yield return null;
 }
 IEnumerator ActualBankSuccess(){
  Check(city.Money>1000,"bank positive admission must be genuinely earned, never forced");uint cash=city.Money;
  WalkTo(31,60);Check(city.TryCityStep(0,-1)&&city.StoryOpen,"earned-money natural bank entrance");steps++;
  for(int i=0;city.StoryOpen&&i<3;i++){yield return null;Check(city.AdvanceStory(13),"positive bank entrance ACK");}
  Check(city.Slot8Phase==JohnSlot8Visit.Phase.Menu&&!city.OrdinaryNotice,"positive bank original MENU0");yield return null;
  byte[] before=city.Slot7State;Check(before[0x12b2]==0&&before[0x12b3]==0&&before[0x12b4]==0,"genuine account zero/no debt prerequisite");
  for(int operation=0;operation<2;operation++){
   if(operation==1)Check(city.OrdinaryKey(31),"bank withdraw visible row1");Check(city.OrdinaryKey(13),"bank positive submit "+operation);
   var restore=Slot8Restore();while(restore.MoveNext())yield return restore.Current;
   Check(city.Slot8Phase==JohnSlot8Visit.Phase.Wait&&city.Slot8Message==(operation==0?0x68:0x67),"positive bank current balance page");
   Check(city.OrdinaryKey(13)&&city.Slot8Phase==JohnSlot8Visit.Phase.Quantity&&city.Slot8Message==(operation==0?0x69:0x6c)&&city.Slot8Maximum>=50,"bank authentic positive numeric prompt");
   uint rng=city.CurrentRandomState;byte[] unchanged=city.Slot7State;yield return new WaitForEndOfFrame();Capture(operation==0?"natural-bank-deposit-quantity":"natural-bank-withdraw-quantity");yield return null;
   Check(city.OrdinaryKey(53)&&city.OrdinaryKey(48)&&city.Slot8Value==50&&city.OrdinaryKey(13),"bank fixed50 genuine numeric keys");restore=Slot8Restore();while(restore.MoveNext())yield return restore.Current;
   Check(city.Slot8Phase==JohnSlot8Visit.Phase.Wait&&city.Slot8Message==(operation==0?0x6a:0x6e)&&city.CurrentRandomState==rng,"bank result before economic commit noRNG");
   byte[] uncommitted=city.Slot7State;for(int i=0;i<65536;i++)Check(uncommitted[i]==unchanged[i],"positive bank quantity restore no early DScommit "+i);
   Check(city.OrdinaryWaitMouse(0)&&city.Slot8Message==0x67,"bank transaction firstACK only next balance page");
   uncommitted=city.Slot7State;for(int i=0;i<65536;i++)Check(uncommitted[i]==unchanged[i],"positive bank firstACK no early DScommit "+i);
   yield return new WaitForEndOfFrame();Capture(operation==0?"natural-bank-deposit-finalwait":"natural-bank-withdraw-finalwait");yield return null;
   Check(city.OrdinaryWaitMouse(1)&&city.Slot8Phase==JohnSlot8Visit.Phase.Menu&&city.CurrentRandomState==rng,"bank finalACK commits once noRNG");
   byte[] after=city.Slot7State;uint expectedCash=operation==0?cash-50:cash;
   Check(city.Money==expectedCash&&after[0x12b2]==0&&after[0x12b3]==0&&after[0x12b4]==(operation==0?50:0),"bank independent50 deposit/withdraw arithmetic");CheckMoneyRaster(expectedCash,operation==0?"positive-bank-deposit":"positive-bank-withdraw");
   for(int i=0;i<65536;i++)if(i<0x12ae||i>0x12b4)Check(after[i]==before[i],"positive bank fullDS write bounds "+i);
   yield return new WaitForEndOfFrame();Capture(operation==0?"natural-bank-deposit-committed":"natural-bank-withdraw-committed");yield return null;
  }
  Check(city.OrdinaryKey(27),"positive bank rootEsc");var exit=Slot8Restore();while(exit.MoveNext())yield return exit.Current;
  Check(city.Slot8Message==0xa4&&city.OrdinaryKey(13)&&!city.OrdinaryOpen&&city.PortActivityReturning,"bank originalA4 ACK enters genuine commonreturn");
  for(int n=0;city.PortActivityReturning;n++){Check(n<600&&city.PortActivityBlocker==null,"positive bank commonreturn bounded");CheckActivityInputExcluded();yield return null;}
  yield return null;Check(city.Money==cash,"bank successful roundtrip retains genuinely earned cash");CheckMoneyRaster(cash,"positive-bank-commonreturn");Capture("natural-bank-success-return");
  Debug.Log("PASS FACILITY_NATURAL_BANK_SUCCESS genuine-fixed50-blackjack-earnings/no-cash-or-account-injection/deposit50-withdraw50/69-6A-67-and6C-6E-67/finalACK-only-economicwrites/independent-arithmetic-full65536DS-exactRNG/A4-commonreturn/three-independent2560pixel-money-rasters; API mouse NOT physical OS; return economics oracle NOT independent commonreturn oracle");
 }
 IEnumerator ActualSlot8(){
  WalkTo(31,60);Check(city.TryCityStep(0,-1)&&city.StoryOpen,"natural bank revisit");steps++;for(int i=0;city.StoryOpen&&i<3;i++){yield return null;Check(city.AdvanceStory(13),"bank entrance ACK");}Check(city.Slot8Phase==JohnSlot8Visit.Phase.Menu&&!city.OrdinaryNotice,"actual bank MENU0 not notice");yield return null;yield return new WaitForEndOfFrame();Capture("facility8-menu0");byte[] before=city.Slot7State;Check(city.Money==864,"natural bank money864 after quote");
  uint pointerRng=city.CurrentRandomState;Check(city.OrdinaryClick(500,160),"bank deposit pointer submit");Check(city.CurrentRandomState==pointerRng,"bank Update-idle plus OnGUI pointer must share one rand100 poll");var r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0x64&&city.Slot8Phase==JohnSlot8Visit.Phase.Wait,"natural poorcash crew69 message64");yield return new WaitForEndOfFrame();Capture("facility8-deposit-refusal64");Check(city.OrdinaryWaitMouse(1),"bank original rightACK");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Phase==JohnSlot8Visit.Phase.Menu,"bank panel to MENU0");
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(13),"bank withdraw submit");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0x68&&city.Money==864,"natural empty deposit refusal68");Check(city.OrdinaryKey(13),"empty bank ACK");yield return null;
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(31)&&city.OrdinaryKey(13),"natural loan submit");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0x72,"loan original limit72");Check(city.OrdinaryKey(13)&&city.Slot8Phase==JohnSlot8Visit.Phase.Quantity&&city.Slot8Message==0x73,"loan numeric73");Check(city.Slot8Maximum>=100,"natural loan admits100 without injection");yield return new WaitForEndOfFrame();Capture("facility8-loan-quantity");uint quantityRng=city.CurrentRandomState;Check(city.OrdinaryKey(50)&&city.OrdinaryKey(48)&&city.OrdinaryClick(572,420),"source replacement20plus");yield return null;yield return null;Check(city.OrdinaryClick(596,348)&&city.OrdinaryKey(51)&&city.OrdinaryClick(548,420)&&city.Slot8Value==60,"idle frames preserve source consecutive plus-to-times replacement");Check(city.OrdinaryKey(62)&&city.Slot8Value==0,"source calculator clear all");Debug.Log("PASS FACILITY_SLOT8_CALCULATOR_IDLE two-real-Update-frames/no-fabricated-NUL/20plus-then-times3equals60/operator-replacement-retained/menu-idle100-unchanged");Check(city.OrdinaryKey(50)&&city.OrdinaryKey(48)&&city.OrdinaryClick(572,420),"source numeric20 then pointerplus");Check(city.OrdinaryKey(50)&&city.OrdinaryKey(48)&&city.OrdinaryClick(596,348)&&city.OrdinaryKey(52)&&city.OrdinaryClick(548,420)&&city.Slot8Value==100,"source precedence20plus20times4equals100");Check(city.CurrentRandomState==quantityRng&&city.Money==864,"calculator RNGfree no economic writes");yield return new WaitForEndOfFrame();Capture("facility8-calculator100");CheckMoneyRaster(864,"bank-calculator");Debug.Log("PASS FACILITY_SLOT8_CALCULATOR original5597-5465/20plus20times4equals100/actualGRAPH1-pointer-plus-times-equals/precedence/RNGfree/cash864-beforeconfirm");Check(city.OrdinaryKey(13),"loan calculator quantity100");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0x74&&city.Money==864,"loan ACK before cash");Check(city.OrdinaryKey(13)&&city.Slot8Message==0x75&&city.Money==864,"loan second ACK before cash");Check(city.OrdinaryKey(13)&&city.Money==964&&city.Slot8Phase==JohnSlot8Visit.Phase.Menu,"loan100 publication");CheckMoneyRaster(964,"bank-loan");yield return null;
  for(int i=0;i<3;i++)Check(city.OrdinaryKey(31),"repay row3");Check(city.OrdinaryKey(13),"repay submit");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0x95,"debt95");Check(city.OrdinaryKey(13)&&city.Slot8Message==0x77&&city.Slot8Maximum==100,"repay prompt100");uint sliderRng=city.CurrentRandomState;byte[] sliderState=city.Slot7State;Check(city.OrdinaryClick(550,296)&&city.Slot8PointerCaptured&&city.Slot8Value==25,"repay slider initial quarter");Check(!city.OrdinaryKey(13)&&!city.OrdinaryClick(620,420),"slider owns keyboard and competing click");city.OpenSystemMenu();Check(!city.SystemMenuOpen,"captured pointer blocks F10");yield return null;yield return null;Check(city.Slot8PointerCaptured&&city.Slot8Value==25,"slider held ownership across Update frames");Check(city.OrdinaryPointer(626,999,true)&&city.Slot8Value==25,"held outside X ignored not clamped");Check(city.OrdinaryPointer(525,-500,true)&&city.Slot8Value==0,"held left endpoint and Y unbounded");Check(city.OrdinaryPointer(625,999,true)&&city.Slot8Value==100,"held right endpoint and Y unbounded");Check(city.OrdinaryPointer(535,300,false)&&!city.Slot8PointerCaptured&&city.Slot8Value==100,"release exits before sampling different x");Check(city.CurrentRandomState==sliderRng&&city.Money==964,"slider RNG and cash immutable");byte[] afterSlider=city.Slot7State;for(int b=0;b<65536;b++)Check(sliderState[b]==afterSlider[b],"slider DS immutable "+b);yield return new WaitForEndOfFrame();Capture("facility8-slider100");Debug.Log("PASS FACILITY_SLOT8_SLIDER actual-repay100/halfopen-start-inclusive-held-endpoints/held-y-unbounded/outside-x-ignored/2Updateframes-input-F10-exclusion/release-before-sample/RNG-DS64K-cash-immutable/host-coordinate-API-not-OS-mouse-certification");Check(city.OrdinaryKey(13),"repay slider100");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0x78&&city.Money==964,"repay beforeACK");Check(city.OrdinaryKey(13)&&city.Slot8Message==0x75&&city.Money==964,"repay finalACK ownership");Check(city.OrdinaryKey(13)&&city.Money==864,"repay cash864");CheckMoneyRaster(864,"bank-repay");yield return null;
  byte[] after=city.Slot7State;for(int i=0;i<65536;i++)if(i<0x12ae||i>0x12b4)Check(before[i]==after[i],"actual bank DSbounds "+i);Check((short)(after[0x12b2]|after[0x12b3]<<8)==0&&after[0x12b4]==0,"debt cleared");yield return new WaitForEndOfFrame();Capture("facility8-repaid-menu0");Check(city.OrdinaryKey(27),"bank exit submit");r=Slot8Restore();while(r.MoveNext())yield return r.Current;Check(city.Slot8Message==0xa4&&city.OrdinaryOpen,"bank A4 beforeexit");Check(city.OrdinaryKey(13)&&!city.OrdinaryOpen,"bank final cityreturn");yield return null;yield return new WaitForEndOfFrame();Capture("facility8-business-cityreturn");Check(city.Money==864&&FindObjectOfType<TitleMusicPlayer>().Resource==11,"bank city money music");Debug.Log("PASS FACILITY_SLOT8_BUSINESS actualMENU0/fourrows/natural864-deposit64-actor69-withdraw68/loan100-864to964/repay100-964to864/finalACK-beforewrites/shared796D-input-completionguard/A4-city-return/DS64Kbounds/no-forced-eligibility-RNG");
 }
 IEnumerator QuoteSourcePosition(){
  WalkTo(41,60);Check(city.TryCityStep(0,-1)&&city.TradeOpen,"natural exchange after country business");steps++;
  Check(city.PollTradeMenu(false,false,13)&&city.BuyIntroWaiting,"real buy intro");
  Check(city.PollTradeMenu(false,false,27)&&city.BuyStage==JohnBuyFlowStage.Goods,"real intro wait");
  Check(city.PollTradeMenu(false,false,13)&&city.BuyStage==JohnBuyFlowStage.MarketWait,"real source market wait");
  Check(city.PollTradeMenu(false,false,27)&&city.BuyStage==JohnBuyFlowStage.PriceChoice,"real MESSAGE96 quote and choice");
  byte[] state=city.Slot7State,log=city.TradeLogState;
  Check(city.Money==900&&state[0xcd6]==0x3b,"country payment and story retained before quote");
  byte[] pixels=(byte[])Field(city,"currentIndices"),ui=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-dialogue-ui.bytes"));int checkedPixels=0;
  var presentation=(JohnBuyPresentation)Field(city,"buyPresentation");var choice=(JohnPriceChoice)Field(presentation,"choice");
  Check(choice.LogicalY==64&&choice.X==312,"source FEA4853 nonleft text cursor40 requires nextline40+24");
  byte[] catalog=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-posted-quote-catalog.bytes"));
  byte[] formatted=new JohnPostedQuote(catalog).FormatGoodWord(11,36);int lastCode=256*formatted[formatted.Length-2]+formatted[formatted.Length-1];byte[] lastGlyph=null;
  using(var reader=new BinaryReader(new MemoryStream(catalog,false))){reader.ReadBytes(8);reader.ReadBytes(reader.ReadUInt16());int names=reader.ReadUInt16();for(int i=0;i<names;i++){reader.ReadUInt16();reader.ReadBytes(reader.ReadUInt16());}int glyphCount=reader.ReadUInt16();for(int i=0;i<glyphCount;i++){int code=reader.ReadUInt16();byte[] g=reader.ReadBytes(28);if(code==lastCode)lastGlyph=g;}}
  Check(lastGlyph!=null,"actual quote terminal PAT must be present");
  for(int y=0;y<14;y++)for(int x=0;x<16;x++)Check(pixels[(80+y)*640+304+x]==(((lastGlyph[2*y+x/8]>>(7-x%8))&1)!=0?0:7),"terminal question224PATpixels not overwritten by confirmation");
  Debug.Log("PASS FACILITY_QUOTE_CONFIRMATION_CURSOR source-FEA4853/currentX40-not-left32/nextline-logical64/terminal-question224PATpixels-intact");
  // Independent DATA1 border decode at source logical8+MAIN0164 bank40.
  // PriceChoice lies below this frame; no production Tile/layout call is used.
  for(int y=48;y<176;y++)for(int x=240;x<480;x++){
   int tile=-1,row=0;
   if(y<56){tile=x<248?0x2c20:x>=472?0x2c40:0x2ca0;row=y-48;}
   else if(y>=168){tile=x<248?0x2c60:x>=472?0x2c80:0x2d00;row=y-168;}
   else if(x<248){tile=0x2cc0;row=(y-56)%8;}else if(x>=472){tile=0x2ce0;row=(y-56)%8;}
   if(tile<0)continue;int color=0;for(int p=0;p<4;p++)color|=((ui[tile+4*row+p]>>(7-x%8))&1)<<p;
   Check(pixels[y*640+x]==color,"actual quote source border "+x+","+y);checkedPixels++;
  }
  byte[] palette=(byte[])Field(city,"palette");Color32[] gpu=((Texture2D)Field(city,"image")).GetPixels32();
  for(int y=0;y<480;y++)for(int x=0;x<640;x++){int p=3*pixels[y*640+x];Color32 g=gpu[(479-y)*640+x];Check(g.r==palette[p]&&g.g==palette[p+1]&&g.b==palette[p+2]&&g.a==255,"actual quote CPU-GPU "+x+","+y);}
  yield return null;yield return new WaitForEndOfFrame();Capture("trade-quote-source-top48");
  foreach(int key in new[]{13,13,49,13})Check(city.PollTradeMenu(false,false,key),"posted quantity actual key "+key);
  Check(city.BuyStage==JohnBuyFlowStage.Goods&&city.Money==864,"real posted36 single purchase after country100");
  Check(city.Slot7State[0xcd6]==0x3b,"purchase preserves story flags");
  Check(city.PollTradeMenu(false,false,27)&&city.PollTradeMenu(false,false,27)&&!city.TradeOpen,"goods then trade Esc returns city");
  yield return null;yield return new WaitForEndOfFrame();Capture("trade-quote-purchase-return");
  Debug.Log("PASS FACILITY_QUOTE_SOURCE_POSITION actualwalk/country900-to864/posted36-qty1/source-top48-text56/border"+checkedPixels+"/CPU-GPU307200/story3B-retained/no-forced-eligibility");
 }
 IEnumerator Facility10Continuation(){
  Check(city.Slot7State==null||(city.Slot7State[0xcd6]&0x80)==0,"fresh career before natural slot10");
  var first=Visit(10,new[]{0x5a,0x5b,0x5c,0x5d,0x5e},new[]{11,11,11,11,11});while(first.MoveNext())yield return first.Current;
  Check(city.Slot7State[0xcd6]==0x80,"slot10 naturally writes flag7 only");
  var repeat=Visit(10,new[]{0x59},new[]{11});while(repeat.MoveNext())yield return repeat.Current;
  Check(city.Slot7State[0xcd6]==0x80,"repeat59 preserves flag7");
  var inn=Visit(1,new[]{0x38,0x39,0x3a,0x3b,0x3c,0x3d,0x3e},new[]{20,20,20,20,2,2,2});while(inn.MoveNext())yield return inn.Current;
  Check(city.Slot7State[0xcd6]==0x90,"source initial1 retains flag7 and adds4");
  WalkTo(69,50);Check(city.TryCityStep(0,-1)&&city.StoryOpen,"natural event07 after slot10");
  for(int i=0;i<33;i++){yield return null;Check(city.AdvanceStory(13),"event07wait after slot10");}
  Check(city.Slot7Complete&&city.Slot7State[0xcd6]==0x91,"event07 preserves flag7+4");
  int[] nine=new int[23],music9=new int[23];for(int i=0;i<23;i++){nine[i]=0x40+i;music9[i]=20;}
  var event9=Visit(1,nine,music9);while(event9.MoveNext())yield return event9.Current;
  Check(city.Event09Complete&&city.Slot7State[0xcd6]==0xb1&&city.Money==1000,"event09 preserves flag7+4 and awards1000");
  int[] ten=new int[17],music10=new int[17];for(int i=0;i<17;i++){ten[i]=1+i;music10[i]=11;}
  var event10=Visit(7,ten,music10);while(event10.MoveNext())yield return event10.Current;
  Check(city.Event10Complete&&city.Slot7State[0xcd6]==0xb3,"event10 preserves flag7+4");
  var event11=Visit(2,new[]{0x80,0x81,0x82,0x83},new[]{11,11,11,11});while(event11.MoveNext())yield return event11.Current;
  Check(city.Event11Complete&&city.Slot7State[0xcd6]==0xbb&&city.Slot7State[0x2ea9]==16,"event11 real ship10 preserves flag7+4");
  WalkTo(48,8);Check(city.TryCityStep(0,-1)&&city.Slot5BlockedOpen&&city.OrdinaryWaiting,"postship palace accepts actualBB without clearing7");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility5-postship-bb-58");
  Check(city.OrdinaryKey(13)&&!city.OrdinaryOpen&&city.Slot7State[0xcd6]==0xbb,"palace58 retainsBB");
  Debug.Log("PASS FACILITY10_CONTINUATION realwalk/5A-5E-first/59-repeat/flag80-90-91-B1-B3-BB/event07-09-10-11/ship10/postship58/no-injected-flags-time-RNG");
  WalkTo(54,35);Check(city.TryCityStep(0,-1)&&city.OrdinaryOpen&&city.OrdinaryWaiting,"naturalBB ordinary1 greeting11");steps++;
  Check(city.OrdinaryKey(13)&&!city.OrdinaryWaiting&&city.OrdinarySelection==0,"real greeting wait opens MENU0F");
  byte[] menuState=city.Slot7State;uint menuRng=city.CurrentRandomState;byte[] menuPixels=(byte[])((byte[])Field(city,"currentIndices")).Clone();
  Check(!city.OrdinaryClick(500,120)&&!city.OrdinaryClick(500,144)&&!city.OrdinaryClick(500,176)&&!city.OrdinaryClick(487,160),"MENU0F oldY/frame/gap/left-edge do not submit");
  yield return null;yield return new WaitForEndOfFrame();Capture("ordinary-menu0f-physical144");
  Check(city.OrdinaryClick(500,160)&&city.OrdinaryNotice,"MENU0F actual physical row0 text160 submits existing notice not false business");
  Check(!city.OrdinaryClick(500,184)&&!city.TryCityStep(0,1),"notice owns physical pointer/walking");
  Check(city.OrdinaryKey(27)&&!city.OrdinaryNotice&&city.OrdinaryOpen,"notice closes back to original menu");
  byte[] afterMenu=city.Slot7State,afterPixels=(byte[])Field(city,"currentIndices");
  for(int i=0;i<65536;i++)Check(afterMenu[i]==menuState[i],"MENU0F pointer immutableDS "+i);
  for(int i=0;i<307200;i++)Check(afterPixels[i]==menuPixels[i],"MENU0F notice exact fullcanvas restore "+i);
  Check(city.CurrentRandomState==menuRng&&afterMenu[0xcd6]==0xbb&&city.OrdinaryKey(27)&&!city.OrdinaryOpen,"MENU0F Esc/BB/sharedRNG retained");
  yield return null;yield return new WaitForEndOfFrame();Capture("ordinary-menu0f-return");
  Debug.Log("PASS FACILITY_MENU0F_SOURCE_POSITION actualwalk/retainedBB/greeting11/physical-top144-row0pointer160/oldY120-frame144-gap176-refused/notice-not-business/DS65536-pixels307200-restore/noRNG");
 }
 int countrySelectorWaits;
 IEnumerator CountrySelectorRestore(){
  Check(city.CountryInformationPhase==JohnCountryInformationVisit.Phase.SelectorRestore,"actual country selector must restore before callback");var owner=(JohnCountryInformationVisit)Field(city,"countryInformation");byte[] before=city.Slot7State;uint seed=city.CurrentRandomState;Check((before[0xca4]&1)!=0,"actual animation bit, never injected");
  for(int i=0;city.CountryInformationPhase==JohnCountryInformationVisit.Phase.SelectorRestore&&i<180;i++){
   Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.OrdinaryKey(13)&&!city.OrdinaryKey(27)&&!city.OrdinaryClick(490,161)&&!city.OrdinaryPointer(550,300,true)&&!city.OrdinaryPointer(550,300,false)&&!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"country796D exclusive input owner");
   byte[] pending=city.Slot7State;for(int k=0;k<65536;k++)Check(pending[k]==before[k],"country callback published before final strip wait "+k);Check(city.CurrentRandomState==seed,"restore must not consume shared RNG");yield return null;
  }
  Check(city.CountryInformationPhase!=JohnCountryInformationVisit.Phase.SelectorRestore&&owner.SelectorRestoreWaits==11,"country172height eleven mandatory waits including final overlap");countrySelectorWaits+=owner.SelectorRestoreWaits;
 }
 int countryConfirmationWaits;
 IEnumerator CountryConfirmationRestore(){
  var owner=(JohnCountryInformationVisit)Field(city,"countryInformation");Check(owner!=null&&owner.Stage==JohnCountryInformationVisit.Phase.ConfirmationRestore,"actual48F3 confirmation restore owner");byte[] before=city.Slot7State;uint seed=city.CurrentRandomState;uint money=city.Money;Check(owner.Message==0x56&&!owner.Paid,"confirmation callback must wait");
  for(int i=0;city.CountryInformationPhase==JohnCountryInformationVisit.Phase.ConfirmationRestore&&i<180;i++){
   Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.OrdinaryKey(13)&&!city.OrdinaryKey(27)&&!city.OrdinaryClick(490,161)&&!city.OrdinaryPointer(550,300,true)&&!city.OrdinaryPointer(550,300,false)&&!city.OrdinaryWaitMouse(0)&&!city.OrdinaryWaitMouse(1),"confirmation796D exclusive input");byte[] pending=city.Slot7State;for(int k=0;k<65536;k++)Check(pending[k]==before[k],"48F3 beforecallback DS "+k);Check(city.Money==money&&city.CurrentRandomState==seed,"confirmation restore no earlydebit or RNG");yield return null;
  }
  Check(city.CountryInformationPhase!=JohnCountryInformationVisit.Phase.ConfirmationRestore&&owner.ConfirmationRestoreWaits==4,"56height four confirmation waits including final overlap");countryConfirmationWaits+=owner.ConfirmationRestoreWaits;
 }
 IEnumerator CountryInformation(){
  Check(city.TryCityStep(0,-1)&&city.StoryOpen,"real reentry slot6 for information");steps++;
  for(int i=0;city.StoryOpen&&i<2;i++){Check(city.StoryMessage>=0xb9&&city.StoryMessage<=0xbc,"natural wildcard postship");Check(city.AdvanceStory(13),"real information reentry wait");}
  Check(city.OrdinaryOpen&&!city.StoryOpen,"real MENU1 service owner");byte[] before=city.Slot7State;uint seed=city.CurrentRandomState;
  Check(!city.OrdinaryClick(490,121)&&!city.OrdinaryClick(490,145)&&!city.OrdinaryClick(490,177)&&city.CountryInformationPhase==null&&city.OrdinarySelection==0,"MENU1 old logicalY/frame/gap must not submit");
  Check(city.OrdinaryClick(490,185),"MENU1 physical row1 submit");var parentPointer=ParentMenuRestore(1);while(parentPointer.MoveNext())yield return parentPointer.Current;Check(city.CountryInformationPhase==JohnCountryInformationVisit.Phase.Countries&&city.CountryInformationMessage==0xa2,"MENU1 physicalY+40 row1 pointer actual source selector");
  Debug.Log("PASS FACILITY_SPECIAL_MENU_POSITION MENU1-physical-row1-pointer185/oldY121-frame145-gap177-refused/source-bank40/no-state-injection");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility6-country-selector");
  Check(city.OrdinaryKey(27),"country selector Esc accepted");var restoreCancel=CountrySelectorRestore();while(restoreCancel.MoveNext())yield return restoreCancel.Current;Check(city.CountryInformationPhase==null,"country selector Esc returns MENU1 after796D");byte[] cancel=city.Slot7State;for(int i=0;i<65536;i++)Check(cancel[i]==before[i],"country cancel altered DS "+i);
  CheckCountryCallbackReturn(0xa2);
  // Real country0, Esc means source rejection57, not trade haggling.
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(13),"parent country submit");var parentEsc=ParentMenuRestore(1);while(parentEsc.MoveNext())yield return parentEsc.Current;Check(city.OrdinaryKey(13),"country0 selected");var restoreEsc=CountrySelectorRestore();while(restoreEsc.MoveNext())yield return restoreEsc.Current;Check(city.CountryInformationPhase==JohnCountryInformationVisit.Phase.Confirmation&&city.CountryInformationMessage==0x56,"source56 and47FC after796D");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility6-country-confirmation");
  Check(city.OrdinaryKey(27),"confirmation Esc accepted");var confirmationEsc=CountryConfirmationRestore();while(confirmationEsc.MoveNext())yield return confirmationEsc.Current;Check(city.CountryInformationMessage==0x57&&city.Money==1000,"Esc rejection no charge");Check(city.OrdinaryKey(13)&&city.CountryInformationPhase==null,"source rejection wait returns MENU1");CheckCountryCallbackReturn(0x57);
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(13),"parent repeat country submit");var parentNo=ParentMenuRestore(1);while(parentNo.MoveNext())yield return parentNo.Current;Check(city.OrdinaryKey(13),"country0 repeat confirmation");var restoreNo=CountrySelectorRestore();while(restoreNo.MoveNext())yield return restoreNo.Current;
  Check(city.OrdinaryKey(29)&&city.OrdinarySelection==1&&city.OrdinaryKey(13),"Left toggle No accepted");var confirmationNo=CountryConfirmationRestore();while(confirmationNo.MoveNext())yield return confirmationNo.Current;Check(city.CountryInformationMessage==0x57&&city.Money==1000,"Left toggle No, no payment or haggling");Check(city.OrdinaryKey(13),"No wait");
  Check(city.OrdinaryKey(31)&&city.OrdinaryKey(13),"country selector for paid path");var parentYes=ParentMenuRestore(1);while(parentYes.MoveNext())yield return parentYes.Current;
  // Actual shared selector modern pointer, translated to physical bank+40.
  Check(city.OrdinaryClick(490,161),"country0 source pointer rectangle");var restoreYes=CountrySelectorRestore();while(restoreYes.MoveNext())yield return restoreYes.Current;Check(city.CountryInformationPhase==JohnCountryInformationVisit.Phase.Confirmation,"pointer confirmation only after796D");Check(countrySelectorWaits==44,"four country selectors must complete44 sharedF1 waits");Debug.Log("PASS FACILITY_COUNTRY_SELECTOR_RESTORE actualDS-animation/keyboard-Esc-Enter-pointer/four172height-selectors/44sharedF1-waits/finalwait-before-callback/input-DS-RNG-isolation");
  Check(!city.OrdinaryClick(490,185),"confirmation must not forward pointer into MENU1");
  Check(city.OrdinaryKey(13),"Yes confirmation accepted");var confirmationYes=CountryConfirmationRestore();while(confirmationYes.MoveNext())yield return confirmationYes.Current;Check(city.CountryInformationPhase==JohnCountryInformationVisit.Phase.InformationWait&&city.Money==900,"source SUB/SBB100 and actual rendered information");Check(countryConfirmationWaits==12,"three original confirmation closes twelve mandatory waits");Debug.Log("PASS FACILITY_COUNTRY_CONFIRMATION_RESTORE actual48F3/Yes-No-Esc/three56height-GRAPH0/12sharedF1-waits/finalwait-before-callback-money1000-to900/input-DS-RNG-isolation");
  int expected=before[0x117c]<7?0x58:0x355;Check(city.CountryInformationMessage==expected,"source report branch");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility6-country-paid-information");
  var countryWait=(JohnCountryInformationVisit)Field(city,"countryInformation");Check(!city.OrdinaryKey(65)&&!city.OrdinaryKey(49)&&city.Money==900,"country59D7 rejectsletters/digit1 withoutdebit");
  for(int i=0;countryWait.WaitToggles==0&&i<180;i++)yield return null;
  Check(countryWait.WaitToggles>0&&city.CountryInformationPhase==JohnCountryInformationVisit.Phase.InformationWait&&city.Money==900,"actualcountryF124timeout toggleswithoutpageadvanceorrepayment");
  Debug.Log("PASS FACILITY_COUNTRY_WAIT original490B20B0/sharedF1-24/59D7-letter-digit1-refusal/timeout-toggle/no-repeat100debit");
  Check(city.OrdinaryKey(13)&&city.CountryInformationMessage==0x59&&city.CountryInformationPhase==JohnCountryInformationVisit.Phase.LocationWait,"source country+4 location59");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility6-country-location");
  Check(city.OrdinaryKey(13)&&city.CountryInformationPhase==null&&city.OrdinaryOpen,"information second wait returns MENU1");CheckCountryCallbackReturn(0x59);
  yield return null;yield return new WaitForEndOfFrame();Capture("facility6-country-callback-menu1");
  Check(city.OrdinaryKey(27),"country parentEsc submit");var parentExit=ParentMenuRestore(1);while(parentExit.MoveNext())yield return parentExit.Current;Check(!city.OrdinaryOpen&&city.Money==900,"city retains actual debit");
  CheckMoneyRaster(900,"country-return");byte[] after=city.Slot7State;for(int i=0;i<65536;i++){if((i>=0x12ae&&i<0x12b2)||i==0xbb3a||i==0xbb3b)continue;Check(after[i]==before[i],"D321 unexpected business write "+i);}
  Check(city.CurrentRandomState==seed&&after[0xcd6]==0x3b&&after[0x2ea9]==16,"no story, ship, RNG forcing");
  yield return null;yield return new WaitForEndOfFrame();Capture("facility6-country-return-city");
  Debug.Log("PASS FACILITY_COUNTRY_INFORMATION actualwalk/MENU1-row1/B5CE-sixrows/cancel-DS64K/47FC-Esc-and-No-reject/Yes-single100debit/GRAPH22-D18E/report58-or355/location59/two-waits/citymoney900/source-writebounds/no-forced-story-or-RNG");
 }
}}
