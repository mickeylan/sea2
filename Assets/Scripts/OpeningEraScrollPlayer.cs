using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Sea2.Prototype
{
    // Normal startup plays the12 source-derived callbacks; opt-in flags retain bounded diagnostics.
    public sealed class OpeningEraScrollPlayer : MonoBehaviour
    {
        private sealed class Event { public int Irq, Frame; public byte[] Palette; }
        private readonly List<Event> events = new List<Event>();
        private readonly Stopwatch watch = new Stopwatch();
        private OriginalOpeningEraScroll model;
        private byte[] raw = new byte[640 * 480], palette;
        private Texture2D texture;
        private int cursor = -1, duration, captured;
        private string smoke;
        private bool capturePending, tailSmoke;
        private int tailStage, iconStage, paletteStage;
        private bool iconSmoke, endingSmoke;
        private int endingPaletteStage;
        private bool sawEndingA7Wait, sawEndingFirstFade;
        private byte[] ending;
        private bool continuous, normalStartup, openingFinished;
        private string menuSmoke;
        private OriginalOpeningEraPage eraPage;
        private int pageCaptured;
        private OriginalOpeningCharacter character;
        private int characterCaptured;
        private OriginalOpeningCharacterOne characterOne;
        private OriginalOpeningCharacterTwo characterTwo;
        private OriginalOpeningCharacterThree characterThree;
        private OriginalOpeningCharacterFour characterFour;
        private OriginalOpeningSceneEight sceneEight;
        private OriginalOpeningSceneNine sceneNine;
        private OriginalOpeningSceneTen sceneTen;
        private OriginalOpeningSceneEleven sceneEleven;
        private int ContinuousEnd { get { return sceneEleven!=null?48934:sceneTen!=null?41746:sceneNine!=null?36527:sceneEight!=null?34124:characterFour!=null?31224:characterThree!=null?27811:characterTwo!=null?24067:characterOne!=null?20694:character!=null?17464:eraPage==null?8319:14972; } }
        private OpeningPreviewSequence prefix;
        private AudioSource music;
        private AudioClip musicClip;
        private double musicStart;
        private long mixerSamples, mixerNonzero;
        private readonly object mixerLock = new object();
        private readonly int[] captures = { 0, 20, 50, 89, 105 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            string[] args=Environment.GetCommandLineArgs();
            if (!IsNormalStartup(args) && Array.IndexOf(args,"-sea2EraScroll")<0 && Array.IndexOf(args,"-sea2OpeningContinuous")<0) return;
            GameObject go = new GameObject("Bounded era scroll diagnostic");
            DontDestroyOnLoad(go); go.AddComponent<OpeningEraScrollPlayer>();
        }
        private static bool IsNormalStartup(string[] args)
        {
            foreach(string arg in args)
                if(arg.StartsWith("-sea2",StringComparison.Ordinal) && arg!="-sea2OpeningMenuSmokeDir" && arg!="-sea2OpeningInputTest")return false;
            return true;
        }
        private void DisableFrontend(Scene scene, LoadSceneMode mode)
        {
            if(openingFinished)return;
            foreach (SeaPrototype front in FindObjectsOfType<SeaPrototype>()) front.enabled = false;
        }
        private void Awake()
        {
            try
            {
                SceneManager.sceneLoaded += DisableFrontend;
                string builds = Application.isEditor ? Path.Combine(Application.dataPath,"..","Builds")
                    : Path.Combine(Application.dataPath,"..","..");
                normalStartup=IsNormalStartup(Environment.GetCommandLineArgs());
                string folder = normalStartup?Path.Combine(Application.streamingAssetsPath,"Opening"):
                    Path.GetFullPath(Path.Combine(builds,"OriginalUiEvidence"));
                model = new OriginalOpeningEraScroll(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))));
                byte[] timeline = File.ReadAllBytes(Path.Combine(folder,"opening-era-scroll-timeline.bytes"));
                using (SHA256 hash = SHA256.Create())
                    if (BitConverter.ToString(hash.ComputeHash(timeline)).Replace("-","").ToLowerInvariant() !=
                        "12a4020523975bad7b3805b83b83831c2bb9b7bc10c06f1a7e7095b5305c413e")
                        throw new InvalidDataException("Era timeline source identity mismatch.");
                using (BinaryReader reader = new BinaryReader(new MemoryStream(timeline)))
                {
                    if (System.Text.Encoding.ASCII.GetString(reader.ReadBytes(8)) != "S2ERA001") throw new InvalidDataException("Era magic.");
                    int count = reader.ReadInt32(); duration = reader.ReadInt32();
                    if (count != 107 || duration != 2734) throw new InvalidDataException("Era budget.");
                    for (int i=0;i<count;i++) events.Add(new Event { Irq=reader.ReadInt32(), Frame=reader.ReadInt32(), Palette=reader.ReadBytes(48) });
                }
                string[] args=Environment.GetCommandLineArgs();
                continuous=normalStartup || Array.IndexOf(args,"-sea2OpeningContinuous")>=0;
                int menuArg=Array.IndexOf(args,"-sea2OpeningMenuSmokeDir");
                if(menuArg>=0){menuSmoke=Path.GetFullPath(args[menuArg+1]);Directory.CreateDirectory(menuSmoke);}
                bool includeSceneEleven=normalStartup || Array.IndexOf(args,"-sea2OpeningSceneEleven")>=0;
                bool includeSceneTen=includeSceneEleven || Array.IndexOf(args,"-sea2OpeningSceneTen")>=0;
                bool includeSceneNine=includeSceneTen || Array.IndexOf(args,"-sea2OpeningSceneNine")>=0;
                bool includeSceneEight=includeSceneNine || Array.IndexOf(args,"-sea2OpeningSceneEight")>=0;
                bool includeCharacterFour=includeSceneEight || Array.IndexOf(args,"-sea2OpeningCharacterFour")>=0;
                bool includeCharacterThree=includeCharacterFour || Array.IndexOf(args,"-sea2OpeningCharacterThree")>=0;
                bool includeCharacterTwo=includeCharacterThree || Array.IndexOf(args,"-sea2OpeningCharacterTwo")>=0;
                bool includeCharacterOne=includeCharacterTwo || Array.IndexOf(args,"-sea2OpeningCharacterOne")>=0;
                bool includeCharacter=includeCharacterOne || Array.IndexOf(args,"-sea2OpeningCharacter")>=0;
                if(includeCharacter || Array.IndexOf(args,"-sea2OpeningEraPage")>=0)
                {
                    if(!continuous)throw new ArgumentException("Era page requires continuous opening.");
                    eraPage=new OriginalOpeningEraPage(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-era-page-timeline.bytes")));
                }
                if(includeCharacter)
                    character=new OriginalOpeningCharacter(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-character0-timeline.bytes")));
                if(includeCharacterOne)
                    characterOne=new OriginalOpeningCharacterOne(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-character1-timeline.bytes")));
                if(includeCharacterTwo)
                    characterTwo=new OriginalOpeningCharacterTwo(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-character2-timeline.bytes")));
                if(includeCharacterThree)
                    characterThree=new OriginalOpeningCharacterThree(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-character3-timeline.bytes")));
                if(includeCharacterFour)
                    characterFour=new OriginalOpeningCharacterFour(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-character4-timeline.bytes")));
                if(includeSceneEight)
                    sceneEight=new OriginalOpeningSceneEight(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-scene8-timeline.bytes")));
                if(includeSceneNine)
                    sceneNine=new OriginalOpeningSceneNine(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-scene9-timeline.bytes")));
                if(includeSceneTen)
                    sceneTen=new OriginalOpeningSceneTen(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-scene10-timeline.bytes")));
                if(includeSceneEleven)
                    sceneEleven=new OriginalOpeningSceneEleven(new OpeningPictureBank(File.ReadAllBytes(Path.Combine(folder,"opening-picture-bank.bytes"))),
                        new OpeningTextBank(File.ReadAllBytes(Path.Combine(folder,"opening-text.bytes"))),
                        File.ReadAllBytes(Path.Combine(folder,"opening-scene11-timeline.bytes")));
                int arg=Array.IndexOf(args,continuous?"-sea2OpeningContinuousSmokeDir":"-sea2EraSmokeDir");
                if (arg>=0) { smoke=Path.GetFullPath(args[arg+1]); Directory.CreateDirectory(smoke); }
                endingSmoke=continuous || Array.IndexOf(args,"-sea2EraEndingSmoke")>=0;
                ending=File.ReadAllBytes(Path.Combine(folder,"opening-cb1-ending.bytes"));
                iconSmoke=endingSmoke || Array.IndexOf(args,"-sea2EraIconSmoke")>=0;
                tailSmoke=iconSmoke || Array.IndexOf(args,"-sea2EraTailSmoke")>=0;
                if(tailSmoke && smoke==null && !continuous) throw new ArgumentException("Tail smoke requires capture directory.");
                texture=new Texture2D(640,480,TextureFormat.RGB24,false); texture.filterMode=FilterMode.Point;
                Application.targetFrameRate=60;
                model.DrawInitial(raw);
                if(continuous)
                {
                    TextAsset asset=Resources.Load<TextAsset>("OriginalUi/OpeningPreview");
                    if(asset==null)throw new InvalidDataException("Opening prefix missing.");
                    prefix=new OpeningPreviewSequence(asset.bytes);
                    LoadContinuousMusic(normalStartup?folder:Path.Combine(builds,"OpeningAudio"));
                }
                watch.Start();
                Debug.Log("Era preview:cb1 57ce..58e1 only;107events/106frames;threeplane scroll;raw+40 buffer offset NOT visible origin;silent NOT full intro");
            }
            catch(Exception error) { Debug.LogException(error); Application.Quit(1); }
        }
        private void Update()
        {
            if(model==null || openingFinished) return;
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(normalStartup)OpeningKey(27);else Application.Quit(0);
                return;
            }
            bool tailEnabled=smoke==null || tailSmoke;
            double elapsed=continuous?Math.Max(0,AudioSettings.dspTime-musicStart):watch.Elapsed.TotalSeconds;
            int absolute=(int)Math.Floor(elapsed*1193182/4096);
            int irq=Math.Min(tailEnabled?(endingSmoke || smoke==null ?4094:iconSmoke?3680:3149):duration,
                Math.Max(0,absolute-(continuous?4225:0)));
            bool changed=false;
            bool inPrefix=continuous && absolute<4225;
            if(continuous && prefix.ElapsedInterrupts<4225)
            {
                prefix.AdvanceInterrupts(Math.Min(4225,absolute)-prefix.ElapsedInterrupts);
                raw=prefix.CopyRawIndices();palette=prefix.CopyPalette();changed=true;
                if(!inPrefix)model.DrawInitial(raw);
            }
            if(!inPrefix)
            {
            while(cursor+1<events.Count && events[cursor+1].Irq<=irq)
            {
                Event e=events[++cursor];
                if(e.Frame>=0) model.DrawFrame(raw,e.Frame);
                palette=e.Palette; changed=true;
            }
            // Tail offsets derive from the same F1 model: A4=20IRQs,
            // unchanged P216 still waits5, A60=290, each A4 shift=20.
            if(tailEnabled)
            {
                if(tailStage==0 && irq>=2734){model.DrawSecondTitle(raw,false);tailStage=1;changed=true;}
                while(tailStage>=1 && tailStage<=5 && irq>=3049+(tailStage-1)*20)
                {model.ShiftTitleLeft(raw);tailStage++;changed=true;}
                if(tailStage==6 && irq>=3149)
                {model.DrawSecondTitle(raw,true);model.DrawSidePicture(raw);tailStage=7;changed=true;}
                if(iconSmoke || smoke==null)
                {
                    // 5a80 drains pending A56;5a8a P276 first update at3420,
                    // last unchanged wait ends3500. Exact source48-nibble target.
                    byte[] target={0,0,0,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,15,
                        0,0,0,0,0,0,6,0,0,7,0,1,10,0,2,13,0,4,15,0,10,15,15,15};
                    while(paletteStage<16 && irq>=3420+paletteStage*5)
                    {
                        for(int p=0;p<48;p++) palette[p]=(byte)(palette[p]+Math.Sign(target[p]-palette[p]));
                        paletteStage++;changed=true;
                    }
                    while(iconStage<18 && irq>=3500+iconStage*10)
                    {model.DrawIconFrame(raw,iconStage++);changed=true;}
                    if(iconStage==18 && irq>=3680)
                    {model.DrawSidePicture(raw);model.FillOuterPlaneThree(raw);iconStage++;changed=true;}
                    if(endingSmoke || smoke==null)
                    {
                        if(iconStage==19){model.DrawEnding(raw,ending);iconStage++;changed=true;}
                        // 5ce2 drains A7 first:local3680..3714;516d first palette mutation at3714.
                         // Each changed step then waits internalT1=5 and inputT4=20 IRQs.
                        byte[] finish={0,0,0,0,8,0,0,9,0,1,12,4,1,14,7,3,15,10,8,15,14,15,15,15,
                            0,0,0,0,8,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0};
                        while(iconStage==20 && endingPaletteStage<16 &&
                            irq>=3714+endingPaletteStage*25)
                        {
                            for(int p=0;p<48;p++) palette[p]=(byte)(palette[p]+Math.Sign(finish[p]-palette[p]));
                            endingPaletteStage++;changed=true;
                        }
                    }
                }
            }
            }
            if(smoke!=null && endingSmoke && eraPage==null && iconStage==20 && irq>=3680)
            {
                int expectedStage=irq<3714?0:Math.Min(16,1+(irq-3714)/25);
                if(endingPaletteStage!=expectedStage)
                    throw new InvalidDataException("cb1 5ce2 A7 must drain before516d palette step:irq="+irq+" stage="+endingPaletteStage+" expected="+expectedStage);
                if(irq<3714 && !sawEndingA7Wait)
                {sawEndingA7Wait=true;Debug.Log("CB1_A7_WAIT irq="+irq+" paletteStage=0");}
                if(irq>=3714 && irq<3739 && !sawEndingFirstFade)
                {sawEndingFirstFade=true;Debug.Log("CB1_FIRST_FADE irq="+irq+" paletteStage=1");}
            }
            if(eraPage!=null && absolute>=8319)
            {
                if(eraPage.Advance(raw,Math.Min(OriginalOpeningEraPage.Duration,absolute-8319)))
                {palette=eraPage.Palette;changed=true;}
            }
            if(character!=null && absolute>=14972)
            {
                if(character.Advance(raw,Math.Min(OriginalOpeningCharacter.Duration,absolute-14972)))
                {palette=character.Palette;changed=true;}
            }
            if(characterOne!=null && absolute>=17464)
            {
                if(characterOne.Advance(raw,Math.Min(OriginalOpeningCharacterOne.Duration,absolute-17464)))
                {palette=characterOne.Palette;changed=true;}
            }
            if(characterTwo!=null && absolute>=20694)
            {
                if(characterTwo.Advance(raw,Math.Min(OriginalOpeningCharacterTwo.Duration,absolute-20694)))
                {palette=characterTwo.Palette;changed=true;}
            }
            if(characterThree!=null && absolute>=24067)
            {
                if(characterThree.Advance(raw,Math.Min(OriginalOpeningCharacterThree.Duration,absolute-24067)))
                {palette=characterThree.Palette;changed=true;}
            }
            if(characterFour!=null && absolute>=27811)
            {
                if(characterFour.Advance(raw,Math.Min(OriginalOpeningCharacterFour.Duration,absolute-27811)))
                {palette=characterFour.Palette;changed=true;}
            }
            if(sceneEight!=null && absolute>=31224)
            {
                if(sceneEight.Advance(raw,Math.Min(OriginalOpeningSceneEight.Duration,absolute-31224)))
                {palette=sceneEight.Palette;changed=true;}
            }
            if(sceneNine!=null && absolute>=34124)
            {
                if(sceneNine.Advance(raw,Math.Min(OriginalOpeningSceneNine.Duration,absolute-34124)))
                {palette=sceneNine.Palette;changed=true;}
            }
            if(sceneTen!=null && absolute>=36527)
            {
                if(sceneTen.Advance(raw,Math.Min(OriginalOpeningSceneTen.Duration,absolute-36527)))
                {palette=sceneTen.Palette;changed=true;}
            }
            if(sceneEleven!=null && absolute>=41746)
            {
                if(sceneEleven.Advance(raw,Math.Min(OriginalOpeningSceneEleven.Duration,absolute-41746)))
                {palette=sceneEleven.Palette;changed=true;}
            }
            if(changed)
            {
                Color32[] pixels=new Color32[raw.Length];
                for(int y=0;y<480;y++) for(int x=0;x<640;x++)
                {
                    int p=raw[y*640+x]*3;
                    // FILE BRG nibble to DAC<<2 then six-bit VGA to eight-bit RGB.
                    int r=palette[p+1]*4,g=palette[p+2]*4,b=palette[p]*4;
                    pixels[(479-y)*640+x]=new Color32((byte)((r*255+31)/63),(byte)((g*255+31)/63),(byte)((b*255+31)/63),255);
                }
                texture.SetPixels32(pixels); texture.Apply(false);
            }
            if(smoke!=null && !capturePending && captured<captures.Length && cursor>=0 && events[cursor].Frame>=captures[captured])
                StartCoroutine(Capture());
            if(eraPage==null && tailSmoke && tailStage==7 && (endingSmoke?irq==4094:!iconSmoke || iconStage==19) && captured==captures.Length && !capturePending)
                StartCoroutine(CaptureTail());
            if(character==null && eraPage!=null && smoke!=null && !capturePending && pageCaptured<3 &&
                absolute>=8319+(pageCaptured==0?1110:pageCaptured==1?3000:6653))
                StartCoroutine(CaptureEraPage(Math.Min(6653,absolute-8319)));
            if(characterOne==null && character!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=14972+(characterCaptured==0?400:characterCaptured==1?800:characterCaptured==2?1700:2492))
                StartCoroutine(CaptureCharacter(Math.Min(2492,absolute-14972)));
            if(characterTwo==null && characterOne!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=17464+(characterCaptured==0?900:characterCaptured==1?1250:characterCaptured==2?2000:3230))
                StartCoroutine(CaptureCharacter(Math.Min(3230,absolute-17464)));
            if(characterThree==null && characterTwo!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=20694+(characterCaptured==0?1000:characterCaptured==1?1450:characterCaptured==2?2200:3373))
                StartCoroutine(CaptureCharacter(Math.Min(3373,absolute-20694)));
            if(characterFour==null && characterThree!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=24067+(characterCaptured==0?1000:characterCaptured==1?1600:characterCaptured==2?2500:3744))
                StartCoroutine(CaptureCharacter(Math.Min(3744,absolute-24067)));
            if(sceneEight==null && characterFour!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=27811+(characterCaptured==0?1050:characterCaptured==1?1500:characterCaptured==2?2500:3413))
                StartCoroutine(CaptureCharacter(Math.Min(3413,absolute-27811)));
            if(sceneNine==null && sceneEight!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=31224+(characterCaptured==0?1050:characterCaptured==1?1300:characterCaptured==2?2000:2900))
                StartCoroutine(CaptureCharacter(Math.Min(2900,absolute-31224)));
            if(sceneTen==null && sceneNine!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=34124+(characterCaptured==0?1050:characterCaptured==1?1250:characterCaptured==2?1800:2403))
                StartCoroutine(CaptureCharacter(Math.Min(2403,absolute-34124)));
            if(sceneEleven==null && sceneTen!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=36527+(characterCaptured==0?2650:characterCaptured==1?2900:characterCaptured==2?4000:5219))
                StartCoroutine(CaptureCharacter(Math.Min(5219,absolute-36527)));
            if(sceneEleven!=null && smoke!=null && !capturePending && characterCaptured<4 &&
                absolute>=41746+(characterCaptured==0?1050:characterCaptured==1?3000:characterCaptured==2?5300:7188))
                StartCoroutine(CaptureCharacter(Math.Min(7188,absolute-41746)));
            if(normalStartup && absolute>=48934 && sceneEleven.InternalStopReached && !music.isPlaying)
            {
                openingFinished=true;SceneManager.sceneLoaded-=DisableFrontend;
                foreach(SeaPrototype front in FindObjectsOfType<SeaPrototype>())front.enabled=true;
                Debug.Log("OPENING_TO_MENU callbacks=12 irq=48934 musicFrames="+musicClip.samples+" loop="+music.loop+" stopped="+!music.isPlaying);
                if(menuSmoke!=null)StartCoroutine(CaptureMenuAfterOpening());
            }
            if(smoke!=null && !tailSmoke && irq==duration && captured==captures.Length && !capturePending)
            { Debug.Log("PASS bounded era Player:2734IRQs/106frames/5freshcaptures;NOT full intro or native origin proof"); Application.Quit(0); }
        }
        // Normal startup Escape transfers ownership to the existing start menu.
        // Stop scheduled audio as well; do not execute the remaining intro callbacks.
        public bool OpeningKey(int ascii)
        {
            if(!normalStartup || openingFinished || ascii!=27)return false;
            openingFinished=true;watch.Stop();SceneManager.sceneLoaded-=DisableFrontend;
            if(music!=null)music.Stop();
            foreach(SeaPrototype front in FindObjectsOfType<SeaPrototype>())front.enabled=true;
            Debug.Log("OPENING_ESC_TO_MENU stopped="+(music==null || !music.isPlaying));
            return true;
        }
        private System.Collections.IEnumerator CaptureMenuAfterOpening()
        {
            yield return null;yield return null;yield return new WaitForEndOfFrame();
            Texture2D shot=ScreenCapture.CaptureScreenshotAsTexture();
            try{File.WriteAllBytes(Path.Combine(menuSmoke,"menu.png"),shot.EncodeToPNG());}
            finally{Destroy(shot);}
            long samples,nonzero;lock(mixerLock){samples=mixerSamples;nonzero=mixerNonzero;}
            bool passed=openingFinished && musicClip.samples==8063155 && !music.isPlaying && !music.loop && samples>8000000 && nonzero>7000000;
            Debug.Log((passed?"PASS":"FAIL")+" portable normal opening-to-menu:12callbacks/48934IRQ/8063155WAVframes/oneDSP/stopped/mixerSamples="+samples+"/nonzero="+nonzero);
            Application.Quit(passed?0:1);
        }
        private System.Collections.IEnumerator Capture()
        {
            capturePending=true; yield return new WaitForEndOfFrame();
            Texture2D shot=ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(smoke,"era"+captured+".png"),shot.EncodeToPNG());
                using(SHA256 hash=SHA256.Create()) Debug.Log("ERA_CAPTURE frame="+events[cursor].Frame+" rawSha="+BitConverter.ToString(hash.ComputeHash(raw)).Replace("-","").ToLowerInvariant());
                captured++;
            } finally { Destroy(shot); capturePending=false; }
        }
        private System.Collections.IEnumerator CaptureTail()
        {
            capturePending=true;yield return new WaitForEndOfFrame();
            Texture2D shot=ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                File.WriteAllBytes(Path.Combine(smoke,endingSmoke?"ending.png":iconSmoke?"icons.png":"tail.png"),shot.EncodeToPNG());
                using(SHA256 hash=SHA256.Create()) Debug.Log((endingSmoke?"PASS cb1 ending:4094IRQs/1713/rawSha=":iconSmoke?"PASS cb1 icons:18frames/outerplane3/rawSha=":"PASS cb1 tail:5shifts/pic6thenpic8/rawSha=")+
                    BitConverter.ToString(hash.ComputeHash(raw)).Replace("-","").ToLowerInvariant()+";partial silent NOT complete intro");
            }
            finally {Destroy(shot);}
            if(continuous)
            {
                long samples,nonzero;lock(mixerLock){samples=mixerSamples;nonzero=mixerNonzero;}
                bool passed=prefix.ElapsedInterrupts==4225 && samples>100000 && nonzero>100000 && sawEndingA7Wait && sawEndingFirstFade;
                Debug.Log((passed?"PASS":"FAIL")+" continuous opening subset:8319IRQs/prefixThenCb1/noAudioRestart/mixerSamples="+
                    samples+"/nonzero="+nonzero+";NOT era/character/full-opening completion");
                Application.Quit(passed?0:1);yield break;
            }
            Application.Quit(0);
        }
        private System.Collections.IEnumerator CaptureEraPage(int irq)
        {
            capturePending=true;yield return new WaitForEndOfFrame();
            Texture2D shot=ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                File.WriteAllBytes(Path.Combine(smoke,"page"+pageCaptured+".png"),shot.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(smoke,"page"+pageCaptured+".indices"),raw);
                File.WriteAllBytes(Path.Combine(smoke,"page"+pageCaptured+".palette"),palette);
                Debug.Log("ERA_PAGE_CAPTURE irq="+irq+" index="+pageCaptured);
                pageCaptured++;
            }
            finally{Destroy(shot);capturePending=false;}
            if(pageCaptured==3)
            {
                long samples,nonzero;lock(mixerLock){samples=mixerSamples;nonzero=mixerNonzero;}
                bool passed=nonzero>100000 && samples>100000;
                Debug.Log((passed?"PASS":"FAIL")+" continuous era page:14972IRQs/oneDSP/WAV/page8originalglyphs/mixerSamples="+
                    samples+"/nonzero="+nonzero+";traditionaldiagnostic NOT full intro");
                Application.Quit(passed?0:1);
            }
        }
        private System.Collections.IEnumerator CaptureCharacter(int irq)
        {
            capturePending=true;yield return new WaitForEndOfFrame();
            Texture2D shot=ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                string name="character"+characterCaptured;
                File.WriteAllBytes(Path.Combine(smoke,name+".png"),shot.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(smoke,name+".indices"),raw);
                File.WriteAllBytes(Path.Combine(smoke,name+".palette"),palette);
                File.WriteAllText(Path.Combine(smoke,name+".irq"),irq.ToString());
                characterCaptured++;
            }
            finally{Destroy(shot);capturePending=false;}
            if(characterCaptured==4)
            {
                long samples,nonzero;lock(mixerLock){samples=mixerSamples;nonzero=mixerNonzero;}
                bool passed=samples>100000 && nonzero>100000 && (sceneEleven==null || (sceneEleven.InternalStopReached && !music.isPlaying && musicClip.samples==8063155));
                Debug.Log((passed?"PASS":"FAIL")+(sceneEleven!=null?" continuous scene11:48934IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    sceneTen!=null?" continuous scene10:41746IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    sceneNine!=null?" continuous scene9:36527IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    sceneEight!=null?" continuous scene8:34124IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    characterFour!=null?" continuous character4:31224IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    characterThree!=null?" continuous character3:27811IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    characterTwo!=null?" continuous character2:24067IRQs/oneDSP/WAV/originalglyphs/mixerSamples=":
                    characterOne==null?" continuous character0:17464IRQs/oneDSP/WAV/originalglyphs/mixerSamples=": 
                    " continuous character1:20694IRQs/oneDSP/WAV/originalglyphs/mixerSamples=")+
                    samples+"/nonzero="+nonzero+";NOT complete intro");
                Application.Quit(passed?0:1);
            }
        }
        private void OnGUI()
        {
            if(texture==null || openingFinished) return;
            if(!normalStartup)GUI.Label(new Rect(10,10,1200,25),continuous?
                (sceneEleven!=null?"开场全段＋原字形＋条件WAV · 诊断入口，非原版运行1:1认证／生产打包":
                "已核验开场连续播放＋条件WAV · 剩余场景尚未完成，非完整交付"):
                "cb1标题动画及已核验尾段 · 静音诊断，非时代／人物介绍完成，非完整开场");
            int scale=Math.Max(1,Math.Min(Screen.width/640,(Screen.height-60)/480));
            GUI.DrawTexture(new Rect((Screen.width-640*scale)/2,40,640*scale,480*scale),texture,ScaleMode.StretchToFill,false);
        }
        private void LoadContinuousMusic(string audioFolder)
        {
            byte[] wav=File.ReadAllBytes(Path.GetFullPath(Path.Combine(audioFolder,"opening-scene-lifetime-conditional-ym3812.wav")));
            using(SHA256 hash=SHA256.Create())
                if(BitConverter.ToString(hash.ComputeHash(wav)).Replace("-", "").ToLowerInvariant()!=
                    "aa5070a99366caf5c614ba80a5c6b6c478fb47bebf48dfffd64c9235527a840b")
                    throw new InvalidDataException("Continuous music source identity.");
            // One start across callbacks, engineering cut at end of verified visuals.
            int frames=sceneEleven!=null?(wav.Length-44)/2:(int)Math.Ceiling(ContinuousEnd*4096.0/1193182*48000);
            float[] samples=new float[frames];
            for(int i=0;i<frames;i++)samples[i]=unchecked((short)(wav[44+2*i]|wav[45+2*i]<<8))/32768f;
            musicClip=AudioClip.Create("Conditional continuous subset",frames,1,48000,false);
            if(!musicClip.SetData(samples,0))throw new InvalidOperationException("Music upload failed.");
            music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=false;
            music.spatialBlend=0;music.clip=musicClip;
            if(FindObjectOfType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            musicStart=AudioSettings.dspTime+.1;music.PlayScheduled(musicStart);
            music.SetScheduledEndTime(musicStart+(sceneEleven!=null?frames/48000.0:ContinuousEnd*4096.0/1193182));
        }
        private void OnAudioFilterRead(float[] data,int channels)
        {
            long nonzero=0;foreach(float sample in data)if(sample!=0)nonzero++;
            lock(mixerLock){mixerSamples+=data.Length;mixerNonzero+=nonzero;}
        }
        private void OnDestroy()
        {
            SceneManager.sceneLoaded-=DisableFrontend;
            if(music!=null)music.Stop();if(musicClip!=null)Destroy(musicClip);
            if(texture!=null) Destroy(texture);
        }
    }
}
