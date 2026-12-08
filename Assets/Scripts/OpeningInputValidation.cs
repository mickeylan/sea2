using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace Sea2.Prototype
{
    // Production byte handlers, not injected OS keyboard events.
    public sealed class OpeningInputValidation : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2OpeningInputTest")>=0)
                new GameObject("Opening and menu input validation").AddComponent<OpeningInputValidation>();
        }
        static object Field(object owner,string name)
        {return owner.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);}
        static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static void Capture(string name)
        {
            Directory.CreateDirectory("Builds/OpeningInputValidation");
            Texture2D shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes("Builds/OpeningInputValidation/"+name+".png",shot.EncodeToPNG());Destroy(shot);
        }
        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1);
            yield return new WaitForEndOfFrame();
            bool good=true;
            var intro=FindObjectOfType<OpeningEraScrollPlayer>();var front=FindObjectOfType<SeaPrototype>();
            try
            {
                Check(intro!=null&&front!=null&&!front.enabled,"Normal startup must own animation, not menu");
                Check(!(bool)Field(intro,"openingFinished")&&(bool)Field(intro,"normalStartup"),"Not the normal startup path");
                Capture("opening");Check(!intro.OpeningKey(32),"Space must not be invented as intro skip");
                Check(intro.OpeningKey(27),"Esc did not skip");
                Check(!intro.OpeningKey(27),"Duplicate skip accepted");
            }
            catch(Exception e){Debug.LogError("OPENING_INPUT_FAILED "+e);good=false;}
            if(!good){Application.Quit(1);yield break;}
            yield return null;yield return new WaitForEndOfFrame();
            try
            {
                Check(front.enabled&&Field(front,"front").ToString()=="Menu","Esc must go directly to start menu");
                var audio=(AudioSource)Field(intro,"music");Check(audio==null||!audio.isPlaying,"Intro music continued after skip");
                Check(FindObjectOfType<OriginalJohnCityPlayer>()==null,"Esc skipped to gameplay instead of menu");Capture("menu");
                Check(!front.FrontKey(0),"NUL confirms menu");
                // Initial selection is Load, not New Voyage. Exercise the real
                // navigation method once rather than assuming a different default.
                Check((int)Field(front,"menuIndex")==0,"Unexpected default menu row");
                typeof(SeaPrototype).GetMethod("ChangeFrontIndex",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(front,new object[]{1});
                Check(front.FrontKey(32)&&Field(front,"front").ToString()=="Characters","Space did not confirm start-menu selection");
                Check(front.FrontKey(32)&&Field(front,"front").ToString()=="Details","Space did not confirm selected character");
                Debug.Log("PASS OPENING_INPUT normal-startup/animation/Esc-direct-menu/audio-stop/no-gameplay/duplicate-refused/Space-menu-and-character-confirm; production byte handlers NOT OS keyboard");
            }
            catch(Exception e){Debug.LogError("OPENING_INPUT_FAILED "+e);good=false;}
            yield return new WaitForEndOfFrame();
            if(good)Capture("details");
            Application.Quit(good?0:1);
        }
    }
}
