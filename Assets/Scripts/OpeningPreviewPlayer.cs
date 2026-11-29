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
                int index = Array.IndexOf(args, "-sea2OpeningPreviewSmokeDir");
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
                Restart();
                Debug.Log("Sea2 explicit silent opening preview: FILE palettes/NORMAL,raw640x480,nominal PIT1193182/4096; NOT full intro/display/music/native-input proof");
            }
            catch (Exception error) { Debug.LogException(error); Application.Quit(1); }
        }

        private void Restart()
        {
            sequence = new OpeningPreviewSequence(bundle);
            clock = new OpeningPreviewClock();
            RefreshPixels();
            watch.Restart();
        }

        private void Update()
        {
            if (sequence == null) return;
            if (smokeDirectory == null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { Application.Quit(0); return; }
                if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
            }
            int count = clock.AdvanceTo(watch.Elapsed.TotalSeconds);
            if (sequence.AdvanceInterrupts(count) != count)
                throw new InvalidOperationException("Preview clock exceeded modeled fragment budget");
            if (count != 0) RefreshPixels();
            if (smokeDirectory != null && !capturing && captureIndex < checkpoints.Length &&
                sequence.ElapsedInterrupts >= checkpoints[captureIndex]) StartCoroutine(CaptureLiveCheckpoint());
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
            GUI.Label(new Rect(20, 10, Screen.width - 40, 36), text.Get(TextIds.OpeningPreviewTitle), titleStyle);
            GUI.Label(new Rect(20, 50, Screen.width - 40, 64), text.Get(TextIds.OpeningPreviewNotice), noticeStyle);
            GUI.DrawTexture(PreviewRect(), image, ScaleMode.StretchToFill, false);
            GUI.Label(new Rect(20, Screen.height - 80, Screen.width - 40, 32), text.Get(TextIds.OpeningPreviewControls), noticeStyle);
            if (sequence.Segment == OpeningPreviewSegment.Complete)
                GUI.Label(new Rect(20, Screen.height - 44, Screen.width - 40, 38), text.Get(TextIds.OpeningPreviewFinished), noticeStyle);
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
            if (image != null) Destroy(image);
            if (font != null) Destroy(font);
        }
    }
}
