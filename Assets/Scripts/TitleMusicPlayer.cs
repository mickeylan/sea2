using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
namespace Sea2.Prototype {
// Authorized runtime YMFM, real score FF->FE. Entry phases are compatibility
// initialization, not a claim to captured DOS driver state or IRQ CPU timing.
public sealed class TitleMusicPlayer:MonoBehaviour {
 [DllImport("Sea2TitleOpl",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sea2_opl_create();
 [DllImport("Sea2TitleOpl",CallingConvention=CallingConvention.Cdecl)] static extern void sea2_opl_delete(IntPtr p);
 [DllImport("Sea2TitleOpl",CallingConvention=CallingConvention.Cdecl)] static extern int sea2_opl_write(IntPtr p,int r,int v);
 [DllImport("Sea2TitleOpl",CallingConvention=CallingConvention.Cdecl)] static extern int sea2_opl_sample(IntPtr p);
 readonly object gate=new object(); IntPtr chip; TitleMusicSequencer score; AudioSource source; AudioClip clip; SeaPrototype front;
 int rate;long phase,generated;int previous,current;string fault;OriginalSceneMusic selectors;OriginalJohnCityPlayer city;
 public int Resource {get;private set;}
 public int Logical {get;private set;}
 public bool Playing {get;private set;} public int Starts {get;private set;} public int Stops {get;private set;}
 public long Samples {get;private set;} public long NonzeroSamples {get;private set;} public long RegisterWrites {get;private set;}
 long mixerSamples,mixerNonzero;
 public long MixerSamples {get{return System.Threading.Interlocked.Read(ref mixerSamples);}}
 public long MixerNonzero {get{return System.Threading.Interlocked.Read(ref mixerNonzero);}}
 void OnAudioFilterRead(float[] data,int channels){long nonzero=0;for(int i=0;i<data.Length;i++)if(data[i]!=0)nonzero++;System.Threading.Interlocked.Add(ref mixerSamples,data.Length);System.Threading.Interlocked.Add(ref mixerNonzero,nonzero);}
 public int Repeats {get{lock(gate)return score==null?0:score.RepeatCount;}}
 public string Fault {get{lock(gate)return fault;}}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){
  foreach(string a in Environment.GetCommandLineArgs())if(a.StartsWith("-sea2",StringComparison.Ordinal)&&a!="-sea2OpeningInputTest"&&a!="-sea2OpeningMenuSmokeDir"&&a!="-sea2JohnEvent09Texture"&&a!="-sea2JohnEvent09TextureCapture"&&a!="-sea2JohnStage21")return;
  new GameObject("Original title score runtime YM3812").AddComponent<TitleMusicPlayer>();
 }
 void Start(){try{selectors=new OriginalSceneMusic(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/scene-music-routing.bytes")));rate=AudioSettings.outputSampleRate;source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.volume=1;source.ignoreListenerPause=true;}catch(Exception e){Fail(e);}}
 void Update(){
  if(front==null||!front.TitleMusicRequested){front=null;foreach(var f in FindObjectsOfType<SeaPrototype>())if(f.TitleMusicRequested){front=f;break;}}
  if(Fault!=null){if(Playing){Debug.LogError("TITLE_MUSIC_FAILED "+Fault);StopMusic();}return;}
  try{
  if(city==null)city=FindObjectOfType<OriginalJohnCityPlayer>();
  int logical=-1;
  if(city!=null&&city.MusicReady){byte[] state=city.Slot7State??city.InitialBusinessState;int facility=city.MusicFacility;logical=city.ScriptMusicLogical>=0?city.ScriptMusicLogical:facility>=0?selectors.FacilityLogical(facility):-1;if(logical<0)logical=selectors.CityLogical(state);}
  else if(front!=null&&front.TitleMusicRequested)logical=selectors.TitleLogical;
  int resource=logical<0?0:selectors.DriverResource(logical);
  if(resource==0){if(Playing)StopMusic();return;}
  // Same logical/resource requests from NPC/dialogue/menu repaint never restart.
  if(!Playing||Resource!=resource){if(Playing)StopMusic();StartMusic(resource,logical);}else Logical=logical;
  }catch(Exception e){Fail(e);}
 }
 void StartMusic(int resource,int logical){try{
  byte[] bank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/"+(resource==18?"title-music-score.bytes":"scene-music-"+resource+".bytes")));
  lock(gate){score=new TitleMusicSequencer(bank);if(score.ResourceId!=resource)throw new InvalidDataException("scene music resource identity");Resource=resource;Logical=logical;chip=sea2_opl_create();if(chip==IntPtr.Zero)throw new InvalidOperationException("YM3812 create failed");phase=generated=0;previous=current=0;Samples=NonzeroSamples=RegisterWrites=0;}
  // Unity loops the streaming transport only. Every callback creates new samples
  // from advancing score+chip state; no cached PCM or register segment is looped.
  clip=AudioClip.Create("D2 resource"+resource+" continuous score (compatibility entry)",rate,1,rate,true,ReadAudio);
  source.clip=clip;source.Play();Playing=true;Starts++;Debug.Log("TITLE_MUSIC_START resource"+resource+" logical"+logical+"/runtimeYM3812/scoreFF-FE/compatibility-entry/noPCMloop");
 }catch(Exception e){Fail(e);}}
 void Fail(Exception e){lock(gate)fault=e.ToString();StopMusic();Debug.LogError("TITLE_MUSIC_FAILED "+e);}
 void WriteRegister(int r,int v){if(sea2_opl_write(chip,r,v)!=1)throw new InvalidDataException("YM3812 register refused");RegisterWrites++;}
 void ReadAudio(float[] data){lock(gate){try{
  if(chip==IntPtr.Zero||fault!=null){Array.Clear(data,0,data.Length);return;}
  long denominator=24L*rate;
  for(int i=0;i<data.Length;i++){
   long target=phase/denominator;
   while(generated<=target+1){score.AdvanceTo(generated,WriteRegister);previous=current;current=sea2_opl_sample(chip);if(current<short.MinValue||current>short.MaxValue)throw new InvalidDataException("YM3812 sample overflow; no silent clipping");generated++;}
   double fraction=(phase%denominator)/(double)denominator;
   float value=(float)((previous+(current-previous)*fraction)/32768.0);
   data[i]=value;Samples++;if(value!=0)NonzeroSamples++;phase+=TitleMusicSequencer.PitClock;
  }
 }catch(Exception e){fault=e.ToString();Array.Clear(data,0,data.Length);}}}
 void StopMusic(){if(source!=null){source.Stop();source.clip=null;}lock(gate){if(chip!=IntPtr.Zero){sea2_opl_delete(chip);chip=IntPtr.Zero;}}if(clip!=null){Destroy(clip);clip=null;}if(Playing){Playing=false;Stops++;Debug.Log("TITLE_MUSIC_STOP owner-transition");}}
 void OnDisable(){StopMusic();} void OnDestroy(){StopMusic();}
}
}
