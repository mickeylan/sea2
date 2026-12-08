using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Sea2.Prototype
{
    // Opt-in diagnostic PLAYER, not ordinary startup or the complete original intro.
    // R/Esc and badges are engineering UI; never claim original skip/menu semantics.
    public sealed class OpeningPreviewPlayer : MonoBehaviour
    {
        private readonly UiText text = new UiText();
        private readonly Stopwatch watch = new Stopwatch();
        private OpeningPreviewSequence sequence;
        private OpeningPreviewClock clock;
        private Texture2D image;
        private readonly Color32[] pixels = new Color32[640 * 480];
        private readonly Color32[] colors = new Color32[16];
        private Font font;
        private GUIStyle titleStyle, noticeStyle;
        private string smokeDirectory;
        private bool capturing;
        private int captureIndex;
        private readonly int[] checkpoints = { 330, 1000, 2100, 3500, 4225 };
        private readonly string[] captureNames = { "logo", "logo-signature", "production", "series", "finished" };
        private byte[] bundle;
        private AudioSource conditionalAudio;
        private AudioClip conditionalClip;
        private double audioStart;
        private bool audioSmoke, audioSmokeFinished;
        private readonly object audioProbeLock = new object();
        private long audioSamples, audioNonzero;
        private float audioPeak;
        private const string ConditionalAudioFlag = "-sea2OpeningConditionalAudio";
        private const string ConditionalWavSha = "aa5070a99366caf5c614ba80a5c6b6c478fb47bebf48dfffd64c9235527a840b";
        private static double PreviewSeconds
        {
            get { return OpeningPreviewSequence.TotalInterrupts * 4096.0 / OpeningPreviewClock.NominalPitInput; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallExplicitPreview()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sea2OpeningPreview") < 0) return;
            GameObject host = new GameObject("ExplicitSilentOpeningPreview");
            DontDestroyOnLoad(host);
            host.AddComponent<OpeningPreviewPlayer>();
        }

        private void Awake() { SceneManager.sceneLoaded += DisableOrdinaryFrontend; }

        private void DisableOrdinaryFrontend(Scene scene, LoadSceneMode mode)
        {
            // sceneLoaded is before Start: no normal menu/world/IME initializer runs.
            foreach (SeaPrototype frontend in FindObjectsOfType<SeaPrototype>()) frontend.enabled = false;
        }

        private void Start()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                bool withAudio = Array.IndexOf(args, ConditionalAudioFlag) >= 0;
                audioSmoke = Array.IndexOf(args, "-sea2OpeningAudioSmoke") >= 0;
                if (audioSmoke && !withAudio)
                    throw new ArgumentException("Audio smoke requires explicit conditional audio flag.");
                int index = Array.IndexOf(args, "-sea2OpeningPreviewSmokeDir");
                // The existing smoke contract proves silent pixels only, not audio.
                if (withAudio && index >= 0)
                    throw new ArgumentException("Conditional audio requires a separate audio validation; silent smoke mode is incompatible.");
                if (index >= 0)
                {
                    if (index + 1 >= args.Length) throw new ArgumentException("Missing preview smoke directory");
                    smokeDirectory = Path.GetFullPath(args[index + 1]);
                    Directory.CreateDirectory(smokeDirectory);
                }
                TextAsset asset = Resources.Load<TextAsset>("OriginalUi/OpeningPreview");
                if (asset == null) throw new InvalidOperationException("Audited preview resource missing");
                bundle = asset.bytes;
                image = new Texture2D(640, 480, TextureFormat.RGBA32, false);
                image.filterMode = FilterMode.Point;
                image.wrapMode = TextureWrapMode.Clamp;
                font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 20);
                Camera camera = gameObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.cullingMask = 0;
                Application.targetFrameRate = 60;
                if (withAudio) LoadConditionalAudio();
                Restart();
                Debug.Log(withAudio
                    ? "Sea2 conditional audio fragment preview: SHA-locked offline YM3812 WAV prefix; scheduled DSP clock; engineering cut at4225IRQs; NOT full intro/original-runtime/audio-output proof"
                    : "Sea2 explicit silent opening preview: FILE palettes/NORMAL,raw640x480,nominal PIT1193182/4096; NOT full intro/display/music/native-input proof");
            }
            catch (Exception error) { Debug.LogException(error); Application.Quit(1); }
        }

        private void LoadConditionalAudio()
        {
            // Reuse the delivered artifact, never execute a renderer or original at runtime.
            // Windows layout: Builds/Windows/Sea2_Data -> Builds/OpeningAudio.
            string builds = Application.isEditor
                ? Path.Combine(Application.dataPath, "..", "Builds")
                : Path.Combine(Application.dataPath, "..", "..");
            string path = Path.GetFullPath(Path.Combine(builds, "OpeningAudio",
                "opening-scene-lifetime-conditional-ym3812.wav"));
            if (new FileInfo(path).Length != 16126354)
                throw new InvalidDataException("Conditional opening WAV length mismatch.");
            byte[] wav = File.ReadAllBytes(path);
            if (Sha(wav) != ConditionalWavSha)
                throw new InvalidDataException("Conditional opening WAV identity mismatch.");
            // Exact SHA pins the Python wave writer's 44-byte PCM16 mono header,
            // 48000Hz and 8063155 frames. This is not a general WAV decoder.
            int frames = (int)Math.Ceiling(PreviewSeconds * 48000);
            float[] samples = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                int offset = 44 + 2 * i;
                samples[i] = unchecked((short)(wav[offset] | (wav[offset + 1] << 8))) / 32768f;
            }
            conditionalClip = AudioClip.Create("Conditional opening fragment NOT full intro", frames, 1, 48000, false);
            if (!conditionalClip.SetData(samples, 0))
                throw new InvalidOperationException("Conditional opening PCM upload failed.");
            conditionalAudio = gameObject.AddComponent<AudioSource>();
            conditionalAudio.playOnAwake = false;
            conditionalAudio.loop = false;
            conditionalAudio.spatialBlend = 0;
            conditionalAudio.clip = conditionalClip;
            if (FindObjectOfType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        private void Restart()
        {
            sequence = new OpeningPreviewSequence(bundle);
            clock = new OpeningPreviewClock();
            RefreshPixels();
            watch.Restart();
            if (conditionalAudio != null)
            {
                conditionalAudio.Stop();
                audioStart = AudioSettings.dspTime + 0.1;
                conditionalAudio.PlayScheduled(audioStart);
                conditionalAudio.SetScheduledEndTime(audioStart + PreviewSeconds);
            }
        }

        private void Update()
        {
            if (sequence == null) return;
            if (smokeDirectory == null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { Application.Quit(0); return; }
                if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
            }
            double elapsed = conditionalAudio == null ? watch.Elapsed.TotalSeconds
                : Math.Max(0, AudioSettings.dspTime - audioStart);
            int count = clock.AdvanceTo(elapsed);
            if (sequence.AdvanceInterrupts(count) != count)
                throw new InvalidOperationException("Preview clock exceeded modeled fragment budget");
            if (count != 0) RefreshPixels();
            if (audioSmoke && !audioSmokeFinished && elapsed >= PreviewSeconds + 0.5)
            {
                audioSmokeFinished = true;
                long samples, nonzero; float peak;
                lock (audioProbeLock) { samples = audioSamples; nonzero = audioNonzero; peak = audioPeak; }
                bool passed = sequence.ElapsedInterrupts == 4225 && samples > 48000 &&
                    nonzero > 48000 && peak > 0.001f && peak < 1 && !conditionalAudio.isPlaying;
                Debug.Log((passed ? "PASS" : "FAIL") + " Sea2 conditional opening audio smoke: irq=" +
                    sequence.ElapsedInterrupts + " dspSamples=" + samples + " nonzero=" + nonzero +
                    " peak=" + peak.ToString("R", System.Globalization.CultureInfo.InvariantCulture) +
                    " stopped=" + !conditionalAudio.isPlaying +
                    "; sourceSha=" + ConditionalWavSha + "; mixer callback evidence only, NOT speaker capture/full intro");
                Application.Quit(passed ? 0 : 1);
            }
            if (smokeDirectory != null && !capturing && captureIndex < checkpoints.Length &&
                sequence.ElapsedInterrupts >= checkpoints[captureIndex]) StartCoroutine(CaptureLiveCheckpoint());
        }

        // Unity audio thread: inspect the actual source mixer buffer without changing it.
        // Do not call Unity APIs, allocate buffers, or claim this measures speakers.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            long nonzero = 0; float peak = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float value = Math.Abs(data[i]);
                if (value > 0) nonzero++;
                if (value > peak) peak = value;
            }
            lock (audioProbeLock)
            {
                audioSamples += data.Length;
                audioNonzero += nonzero;
                if (peak > audioPeak) audioPeak = peak;
            }
        }

        private static string Sha(byte[] data)
        {
            using (SHA256 hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        private void RefreshPixels()
        {
            byte[] raw = sequence.CopyRawIndices(), palette = sequence.CopyPalette();
            for (int i = 0; i < 16; i++)
            {
                // Original NORMAL nibble->6bitDAC=v<<2 (15->60, NOT63), then digitalRGB.
                int b = palette[3 * i], r = palette[3 * i + 1], g = palette[3 * i + 2];
                colors[i] = new Color32(Digital(r), Digital(g), Digital(b), 255);
            }
            for (int y = 0; y < 480; y++)
                for (int x = 0; x < 640; x++) pixels[(479 - y) * 640 + x] = colors[raw[y * 640 + x]];
            image.SetPixels32(pixels);
            image.Apply(false, false);
        }

        private static byte Digital(int value)
        {
            int dac = value << 2;
            return (byte)((dac * 255 + 31) / 63);
        }

        private static Rect PreviewRect()
        {
            int scale = Math.Max(1, Math.Min(Screen.width / 640, (Screen.height - 214) / 480));
            return new Rect((Screen.width - 640 * scale) / 2, 118 + (Screen.height - 214 - 480 * scale) / 2,
                            640 * scale, 480 * scale);
        }

        private void OnGUI()
        {
            if (sequence == null || font == null) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 22, wordWrap = true };
                titleStyle.normal.textColor = Color.white;
                noticeStyle = new GUIStyle(titleStyle) { fontSize = 17 };
            }
            GUI.Label(new Rect(20, 10, Screen.width - 40, 36), conditionalAudio == null
                ? text.Get(TextIds.OpeningPreviewTitle) : "开场片段预览 · 条件合成音乐 · 非完整1:1", titleStyle);
            GUI.Label(new Rect(20, 50, Screen.width - 40, 64), conditionalAudio == null
                ? text.Get(TextIds.OpeningPreviewNotice)
                : "仅三段原图；使用已交付条件YM3812音频的开头，画面结束即工程截断。共用DSP时钟，不证明原机入口、显示比例或完整开场。", noticeStyle);
            GUI.DrawTexture(PreviewRect(), image, ScaleMode.StretchToFill, false);
            GUI.Label(new Rect(20, Screen.height - 80, Screen.width - 40, 32), text.Get(TextIds.OpeningPreviewControls), noticeStyle);
            if (sequence.Segment == OpeningPreviewSegment.Complete)
                GUI.Label(new Rect(20, Screen.height - 44, Screen.width - 40, 38), conditionalAudio == null
                    ? text.Get(TextIds.OpeningPreviewFinished)
                    : "三段预览结束，条件音乐已工程截断；后续画面、自然收尾与菜单衔接未验收。", noticeStyle);
        }

        private bool WriteRenderedCheckpoint(string path)
        {
            Texture2D capture = null;
            try
            {
                // Called at end-of-frame: capture pixels synchronously, before any
                // subsequent Update can advance the state described by its metadata.
                capture = ScreenCapture.CaptureScreenshotAsTexture();
                byte[] png = capture.EncodeToPNG();
                if (png == null || png.Length < 1024) throw new IOException("Preview PNG encoding failed");
                File.WriteAllBytes(path, png); // Return only after the complete PNG is written.
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("FAIL opening preview capture write: " + path);
                Debug.LogException(error);
                Application.Quit(1);
                return false;
            }
            finally { if (capture != null) Destroy(capture); }
        }

        private IEnumerator CaptureLiveCheckpoint()
        {
            capturing = true;
            yield return new WaitForEndOfFrame();
            string name = captureNames[captureIndex];
            Rect rect = PreviewRect();
            Debug.Log("PREVIEW_CAPTURE name=" + name + " irq=" + sequence.ElapsedInterrupts +
                " elapsedMs=" + watch.ElapsedMilliseconds + " requests=" + sequence.RequestedCounts +
                " rawSha=" + Sha(sequence.CopyRawIndices()) +
                " palette=" + BitConverter.ToString(sequence.CopyPalette()).Replace("-", "").ToLowerInvariant() +
                " rect=" + (int)rect.x + "," + (int)rect.y + "," + (int)rect.width + "," + (int)rect.height);
            string path = Path.Combine(smokeDirectory, name + ".png");
            if (!WriteRenderedCheckpoint(path)) yield break;
            captureIndex++;
            capturing = false;
            if (captureIndex == checkpoints.Length)
            {
                Debug.Log("PASS Sea2 silent partial opening preview: real-time clock reached4225IRQs/863requests;5freshcaptures;no audio/full-intro/native-input claim");
                yield return null;
                Application.Quit(0);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= DisableOrdinaryFrontend;
            if (conditionalAudio != null) conditionalAudio.Stop();
            if (conditionalClip != null) Destroy(conditionalClip);
            if (image != null) Destroy(image);
            if (font != null) Destroy(font);
        }
    }
}
