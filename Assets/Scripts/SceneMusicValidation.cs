using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace Sea2.Prototype {
// Opt-in assertions around the existing real-career full-state/texture route.
// Does not change input ownership, game state, RNG, score, or AudioSource.
public static class SceneMusicValidation {
 static readonly HashSet<int> heard=new HashSet<int>();
 static int last=-1, starts; static object score;
 public static bool Enabled {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-sceneMusicTest")>=0;}}
 static void Check(bool b,string s){if(!b)throw new InvalidDataException("SCENE_MUSIC "+s);}
 static object Score(TitleMusicPlayer p){return typeof(TitleMusicPlayer).GetField("score",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p);}
 public static IEnumerator Checkpoint(OriginalJohnCityPlayer city){
  if(!Enabled||city==null||!city.MusicReady||city.AutomaticWalkingInput)yield break;
  // Fleet/weather/palette continuation owns autonomous DS writes. The route checks
  // every byte and exact RNG at its endpoint; do not insert a one-second audio wait inside it.
  if(city.PortActivityReturning||(bool)typeof(OriginalJohnCityPlayer).GetProperty("ParentMenuInputBlocked",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(city,null))yield break;
  // Trade menu polls consume the real common RNG even without a key.
  // Never add observer frames to that live owner: legacy route already checks
  // its full DS/RNG. Observe inherited resource synchronously instead.
  if(city.TradeOpen){var trade=UnityEngine.Object.FindObjectOfType<TitleMusicPlayer>();Check(trade!=null&&trade.Fault==null&&trade.Resource==11&&trade.Starts==starts&&object.ReferenceEquals(score,Score(trade)),"trade must inherit city without restart");yield break;}
  // Initial SNR1 C4 before MSG3C switches logical4 -> resource2 through MSG3E.
  // This is a story override, not the facility1 selector20, and must be heard too.
  int f=city.MusicFacility, expected=f==1&&city.StoryOpen&&city.StoryMessage>=0x3c&&city.StoryMessage<=0x3e?2:f==1?20:f==5?16:11;
  if(last!=expected)yield return null; // only settled non-polling owner transitions
  var p=UnityEngine.Object.FindObjectOfType<TitleMusicPlayer>();Check(p!=null,"production player missing");
  byte[] before=city.Slot7State??city.InitialBusinessState;
  Check(before!=null&&before.Length==65536&&before[0xcae]==0&&before[0x6aa1]==0,"natural port0/culture0 fixture");
  Check(p.Fault==null&&p.Playing&&p.Resource==expected,"visible owner actual="+p.Resource+" expected="+expected+" fault="+p.Fault);
  if(last==expected){Check(starts==p.Starts&&object.ReferenceEquals(score,Score(p)),"same owner/resource restarted score/chip");yield break;}
  long n=p.NonzeroSamples, mixed=p.MixerNonzero,samples=p.Samples;
  yield return new WaitForSecondsRealtime(1);
  Check(p.Fault==null&&p.Playing&&p.Resource==expected,"live owner interrupted");
  Check(p.Samples>samples+10000&&p.NonzeroSamples>n+1000&&p.MixerNonzero>mixed+1000,"fresh nonzero source AND Unity mixer audio");
  byte[] after=city.Slot7State??city.InitialBusinessState;Check(after.Length==before.Length,"DS length");for(int i=0;i<before.Length;i++)Check(before[i]==after[i],"audio changed DS at "+i);
  Check(heard.Count==0||p.Starts>starts,"new resource must start fresh interpreter");
  last=expected;starts=p.Starts;score=Score(p);heard.Add(expected);
  Debug.Log("PASS SCENE_MUSIC_OWNER resource="+expected+" facility="+f+" starts="+starts+" stops="+p.Stops+" samples="+p.Samples+" nonzero="+p.NonzeroSamples+" mixer="+p.MixerNonzero+"/65536DSunchanged/no-forced-state");
 }
 public static void Complete(){if(!Enabled)return;Check(heard.Contains(11)&&heard.Contains(20)&&heard.Contains(16)&&heard.Contains(2),"all city/tavern/palace resources and initialC4 story override must be heard");Debug.Log("PASS SCENE_MUSIC_PLAYER actual-career/city11/facility1-20/facility5-16/inherit-other-facilities/story-trade-NPC-menu/return/no-same-track-restart/actual-nonzero-mixer/65536DSunchanged");}
}}
