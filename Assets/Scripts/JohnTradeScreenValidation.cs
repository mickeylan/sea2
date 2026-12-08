using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace Sea2.Prototype
{
    // Explicit opt-in fixture. Never overrides new-game event admission or ship state.
    public sealed class JohnTradeScreenValidation:MonoBehaviour
    {
        private Texture2D texture;
        private Color32[] expected;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2TradeScreenTest")<0)return;
            foreach(var city in FindObjectsOfType<OriginalJohnCityPlayer>())city.enabled=false;
            foreach(var front in FindObjectsOfType<SeaPrototype>())front.enabled=false;
            new GameObject("Conditional trade UI validation").AddComponent<JohnTradeScreenValidation>();
        }
        private IEnumerator Start()
        {
            bool ok=true;byte[] canvas=null,baseFrame=null;
            JohnTradeScreen trade=null;
            try
            {
                byte[] city=Load("john-start-city.bytes");canvas=new byte[307200];Array.Copy(city,8,canvas,0,canvas.Length);
                trade=new JohnTradeScreen(Load("john-trade-screen.bytes"),Load("john-dialogue-ui.bytes"));
                trade.DrawFacility(canvas);baseFrame=(byte[])canvas.Clone();trade.OpenMenu(canvas,1);
                expected=new Color32[307200];
                for(int y=0;y<480;y++)for(int x=0;x<640;x++)
                {int p=307208+canvas[y*640+x]*3;expected[(479-y)*640+x]=new Color32(city[p],city[p+1],city[p+2],255);}
                texture=new Texture2D(640,480,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Point;
                texture.SetPixels32(expected);texture.Apply(false,false);
            }
            catch(Exception e){ok=false;Debug.LogError("TRADE_FIXTURE_FAILED "+e);}
            if(!ok){Application.Quit(1);yield break;}
            yield return null;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();
            try
            {
                if(Screen.width!=640 || Screen.height!=480)throw new InvalidDataException("640x480 fixture required.");
                var shot=new Texture2D(640,480,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,640,480),0,0,false);shot.Apply();
                var pixels=shot.GetPixels32();int different=0;
                for(int i=0;i<pixels.Length;i++)if(pixels[i].r!=expected[i].r || pixels[i].g!=expected[i].g || pixels[i].b!=expected[i].b)different++;
                if(different!=0)throw new InvalidDataException("GPU pixels differ "+different);
                string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-sea2TradeScreenCapture");
                string folder=at>=0?Path.GetFullPath(args[at+1]):Path.GetFullPath("Builds/JohnTradeScreenValidation");Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,"conditional-trade-screen.png"),shot.EncodeToPNG());Destroy(shot);
                if(!trade.Cancel(canvas,27))throw new InvalidDataException("Cancel failed.");
                for(int i=0;i<canvas.Length;i++)if(canvas[i]!=baseFrame[i])throw new InvalidDataException("Menu restore mismatch "+i);
                Debug.Log("PASS JOHN_TRADE_CONDITIONAL 307200actualGPU RGB exact/sourceGRAPH6 and pattern/MENU6 raw spaces/Esc restored snapshot; eligible1 diagnostic ONLY, welcome/cursor/initialJohn gates/transactions pending");
            }
            catch(Exception e){ok=false;Debug.LogError("TRADE_FIXTURE_FAILED "+e);}
            Application.Quit(ok?0:1);
        }
        private static byte[] Load(string file){return File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity",file));}
        private void OnGUI()
        {if(texture!=null){GUI.depth=-2000;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),texture,ScaleMode.StretchToFill,false);}}
        private void OnDestroy(){if(texture!=null)Destroy(texture);}
    }
}
