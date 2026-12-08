using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace Sea2.Prototype
{
    // Explicit original-asset widget fixture, NOT normal-career progression or full-screen gate.
    public sealed class JohnPriceWidgetsValidation:MonoBehaviour
    {
        Texture2D texture;byte[] canvas,city;int frames;string folder;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2PriceWidgetsTest")<0)return;
            foreach(var player in FindObjectsOfType<OriginalJohnCityPlayer>())player.enabled=false;
            foreach(var front in FindObjectsOfType<SeaPrototype>())front.enabled=false;
            new GameObject("Source22 price widget validation").AddComponent<JohnPriceWidgetsValidation>();
        }
        static byte[] Load(string file){return File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity",file));}
        void Capture(string name)
        {
            var expected=new Color32[307200];
            for(int y=0;y<480;y++)for(int x=0;x<640;x++){int p=307208+3*canvas[y*640+x];expected[(479-y)*640+x]=new Color32(city[p],city[p+1],city[p+2],255);}
            texture.SetPixels32(expected);texture.Apply(false,false);
            var cpu=texture.GetPixels32();for(int i=0;i<307200;i++)if(!cpu[i].Equals(expected[i]))throw new InvalidDataException("Widget CPU texture "+i);
            var target=RenderTexture.GetTemporary(640,480,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var previous=RenderTexture.active;
            Texture2D read=null;
            try
            {
                Graphics.CopyTexture(texture,0,0,target,0,0);RenderTexture.active=target;
                read=new Texture2D(640,480,TextureFormat.RGBA32,false,true);read.ReadPixels(new Rect(0,0,640,480),0,0,false);read.Apply();
                var gpu=read.GetPixels32();for(int i=0;i<307200;i++)if(!gpu[i].Equals(expected[i]))throw new InvalidDataException("Widget GPU texture "+i);
                File.WriteAllBytes(Path.Combine(folder,name+"-texture.png"),read.EncodeToPNG());frames++;
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);if(read!=null)Destroy(read);}
        }
        IEnumerator Start()
        {
            yield return null;bool ok=true;
            try
            {
                folder=Path.GetFullPath("Builds/JohnPriceWidgetsValidation");Directory.CreateDirectory(folder);
                city=Load("john-start-city.bytes");canvas=new byte[307200];Array.Copy(city,8,canvas,0,307200);byte[] original=(byte[])canvas.Clone();
                texture=new Texture2D(640,480,TextureFormat.RGBA32,false,true);texture.filterMode=FilterMode.Point;
                var comment=new JohnMarketComment(Load("john-dialogue-ui.bytes"),Load("john-market-comment.bytes"));
                comment.OpenCurrentComment19(canvas,52,69);Capture("market19-kao31");
                if(comment.CompleteWait(canvas,32)||!comment.CompleteWait(canvas,27))throw new InvalidDataException("147AB wait");Capture("market19-restored");
                for(int i=0;i<307200;i++)if(canvas[i]!=original[i])throw new InvalidDataException("Comment restore "+i);
                var choice=new JohnPriceChoice(Load("john-price-choice.bytes"));choice.Open(canvas,639,399,32,56,32,16);Capture("price-choice-yes");
                if(!choice.Key(canvas,28)||choice.Selection!=1)throw new InvalidDataException("Choice right");Capture("price-choice-no");
                if(!choice.Key(canvas,13)||choice.Outcome!=JohnPriceChoice.Result.HagglingPending)throw new InvalidDataException("No must haggling");Capture("price-choice-restored");
                for(int i=0;i<307200;i++)if(canvas[i]!=original[i])throw new InvalidDataException("Choice restore "+i);
                if(frames!=5)throw new InvalidDataException("Widget frame count");
                Debug.Log("PASS JOHN_PRICE_WIDGETS frames5 each307200CPU+GPU/source22GRAPH0/source21MESSAGE19KAO31/waitEsc0RNG/NoHaggling/restores; explicit fixture NOT normal purchase or strict screen");
            }
            catch(Exception e){ok=false;Debug.LogError("PRICE_WIDGETS_FAILED "+e);}
            Application.Quit(ok?0:1);
        }
        void OnGUI(){if(texture!=null){GUI.depth=-2000;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),texture,ScaleMode.StretchToFill,false);}}
        void OnDestroy(){if(texture!=null)Destroy(texture);}
    }
}
