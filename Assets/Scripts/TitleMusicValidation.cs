using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace Sea2.Prototype {
// Exercises production owners/Unity audio, not OS key injection or DOS timing.
public sealed class TitleMusicValidation:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-titleMusicTest")>=0)new GameObject("Title music production validation").AddComponent<TitleMusicValidation>();}
 static void Check(bool b,string s){if(!b)throw new InvalidOperationException(s);}
 static object Field(object o,string n){return o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 static void Capture(string n){Directory.CreateDirectory("Builds/TitleMusicValidation");var t=ScreenCapture.CaptureScreenshotAsTexture();try{File.WriteAllBytes("Builds/TitleMusicValidation/"+n+".png",t.EncodeToPNG());}finally{Destroy(t);}}
 IEnumerator Start(){var run=Run();bool good=true;while(true){bool more=false;try{more=run.MoveNext();}catch(Exception e){Debug.LogError("TITLE_MUSIC_VALIDATION_FAILED "+e);good=false;}if(!good||!more)break;yield return run.Current;}Application.Quit(good?0:1);}
 static void Call(SeaPrototype front,string method,params object[] args){typeof(SeaPrototype).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(front,args);}
 long inheritedSamples;
 void CheckInherited(SeaPrototype front,TitleMusicPlayer title,object score,string screen){
  Check(Field(front,"front").ToString()==screen,"expected frontend owner "+screen);
  Check(front.enabled&&front.TitleMusicRequested&&title.Playing&&title.Resource==18&&title.Logical==3&&title.Fault==null,"frontend inherits original18: "+screen);
  Check(title.Starts==1&&title.Stops==0&&object.ReferenceEquals(score,Field(title,"score")),"frontend must retain score/chip lifecycle: "+screen);
  Check(title.Samples>inheritedSamples,"frontend audio must keep advancing: "+screen);
  inheritedSamples=title.Samples;
 }
 IEnumerator Run(){
  yield return new WaitForSecondsRealtime(1);
  Check(Screen.width==1920&&Screen.height==1080,"music validation requires 1920x1080");
  var intro=FindObjectOfType<OpeningEraScrollPlayer>();var front=FindObjectOfType<SeaPrototype>();var title=FindObjectOfType<TitleMusicPlayer>();
  Check(intro!=null&&front!=null&&title!=null&&!front.enabled&&!title.Playing&&title.Starts==0,"normal opening must not overlap title");
  Check(intro.OpeningKey(27),"normal Esc skip");
  // Batch mode isolates automated audio testing from desktop key events;
  // it does not disable any production input handler or claim visual proof.
  Debug.Log("TITLE_TEST menu wait entered");yield return new WaitForSecondsRealtime(2);
  Check(front.TitleMusicRequested&&title.Playing&&title.Starts==1&&title.Fault==null,"menu starts original score");
  var openingAudio=(AudioSource)Field(intro,"music");Check(openingAudio==null||!openingAudio.isPlaying,"opening music must stop");
  if(!Application.isBatchMode){yield return new WaitForEndOfFrame();Capture("title-playing");}
  float deadline=Time.realtimeSinceStartup+100;while(title.Repeats<3&&Time.realtimeSinceStartup<deadline){Check(title.Fault==null,"audio callback fault "+title.Fault);Check(title.Playing&&front.TitleMusicRequested,"menu owner interrupted during audio test");yield return new WaitForSecondsRealtime(1);}
  Check(title.Repeats>=3&&title.Starts==1,"three actual FF transitions without chip restart");
  Check(title.NonzeroSamples>100000&&title.MixerNonzero>100000&&title.MixerSamples>100000,"actual Unity source audio output nonzero");
  Debug.Log("PASS TITLE_MUSIC_CONTINUOUS resource18/repeats="+title.Repeats+" samples="+title.Samples+" nonzero="+title.NonzeroSamples+" mixer="+title.MixerSamples+" mixerNonzero="+title.MixerNonzero+" writes="+title.RegisterWrites+" starts="+title.Starts+"/real-score-state/noPCMloop/compatibility-entry");
  object score=Field(title,"score");inheritedSamples=title.Samples;
  Call(front,"ChangeFrontIndex",1);Check(front.FrontKey(32),"Space newvoyage");yield return new WaitForSecondsRealtime(0.5f);
  CheckInherited(front,title,score,"Characters");if(!Application.isBatchMode){yield return new WaitForEndOfFrame();Capture("characters-inherited");}
  Check(front.FrontKey(13),"Enter details");yield return new WaitForSecondsRealtime(0.5f);CheckInherited(front,title,score,"Details");
  Check(front.FrontKey(13),"Enter detail confirmation");yield return new WaitForSecondsRealtime(0.5f);
  Check((bool)Field(front,"detailConfirmation"),"detail confirmation visible");CheckInherited(front,title,score,"Details");
  Check(front.FrontKey(13),"accept detail confirmation");yield return new WaitForSecondsRealtime(0.5f);
  var name=(ManualNameEntry)Field(front,"nameEntry");Check(name!=null&&!name.Reviewing,"manual naming visible");CheckInherited(front,title,score,"Details");
  Call(front,"ReviewManualName");yield return new WaitForSecondsRealtime(0.5f);
  Check(name.Reviewing,"manual name review visible");CheckInherited(front,title,score,"Details");
  Call(front,"ResolveManualName",false);yield return new WaitForSecondsRealtime(0.5f);CheckInherited(front,title,score,"Characters");
  Check(front.PendingNewGame==null&&FindObjectOfType<OriginalJohnCityPlayer>()==null,"cancel naming must not start career");
  Call(front,"BackFromFront");yield return new WaitForSecondsRealtime(0.5f);CheckInherited(front,title,score,"Menu");
  Call(front,"ChangeFrontIndex",2);Check(front.FrontKey(13),"open exit confirmation");yield return new WaitForSecondsRealtime(0.5f);CheckInherited(front,title,score,"Exit");
  Call(front,"BackFromFront");yield return new WaitForSecondsRealtime(0.5f);CheckInherited(front,title,score,"Menu");
  if(!Application.isBatchMode){yield return new WaitForEndOfFrame();Capture("menu-inherited");}
  Debug.Log("PASS TITLE_MUSIC_PLAYER normal-opening/no-overlap/Esc-menu/original18/3FF-continuous/frontend-inherit/characters-details-confirm-name-review-cancel-exit-return/no-restart; production methods NOT OS input or DOS-init equivalence");
 }
}
}
