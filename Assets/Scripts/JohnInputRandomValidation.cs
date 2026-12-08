using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace Sea2.Prototype
{
    // Real Player Update consumption, method-driven navigation; no native-input or
    // full CRT helper coverage certification. Does not inject a city RNG seed.
    public sealed class JohnInputRandomValidation:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2InputRandomTest")>=0)
                new GameObject("Covered input RNG validation").AddComponent<JohnInputRandomValidation>();
        }
        private static void Call(SeaPrototype f,string name,params object[] args)
        {typeof(SeaPrototype).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,args);}
        private static void Check(bool b,string message){if(!b)throw new InvalidDataException(message);}
        private static void CheckState(SeaPrototype f)
        {
            uint state=0;
            for(long i=0;i<f.CoveredInputDraws;i++)state=unchecked(state*1103515245u+12345u);
            Check(state==f.CoveredInputRandomState,"Live shared input state differs from independent draw-count oracle");
        }
        private static IEnumerator Frames(SeaPrototype f,bool consume)
        {
            for(int i=0;i<4;i++)
            {
                long before=f.CoveredInputDraws;
                yield return null;
                Check(f.CoveredInputDraws==before+(consume?1:0),"Unexpected input owner consumption or reset");CheckState(f);
            }
        }
        private static void VerifyConfirmationCursor(SeaPrototype f)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var original=(Texture2D)typeof(SeaPrototype).GetField("originalConfirmationChoices",flags).GetValue(f);
            var variants=(Texture2D[])typeof(SeaPrototype).GetField("selectedConfirmationChoices",flags).GetValue(f);
            // Fixed local indexed-PNG NORMAL palette, independent of production
            // PNG chunk parser and selection transformer.
            const string hex="0000000041d2d24100d261a200a26100a2f3f3a261f3e3d20000920020b28261200061f32082f3a2824161c2f3e3c261";
            var palette=new Color32[16];for(int i=0;i<16;i++)palette[i]=new Color32(Convert.ToByte(hex.Substring(i*6,2),16),Convert.ToByte(hex.Substring(i*6+2,2),16),Convert.ToByte(hex.Substring(i*6+4,2),16),255);
            Color32[] source=original.GetPixels32();int checkedPixels=0;
            for(int choice=0;choice<2;choice++)
            {
                Color32[] actual=variants[choice].GetPixels32();int changed=0;
                for(int y=0;y<56;y++)for(int x=0;x<144;x++)
                {
                    int at=y*144+x;Color32 expected=source[at];
                    if(55-y>=22&&55-y<42&&x>=20+64*choice&&x<68+64*choice)
                    {
                        int index=Array.FindIndex(palette,p=>p.Equals(source[at]));Check(index>=0,"Source choice palette lookup");
                        expected=palette[index^7];changed++;
                    }
                    Check(actual[at].Equals(expected),"Full source choice XOR rectangle pixel "+choice+"/"+x+"/"+y);checkedPixels++;
                }
                Check(changed==960,"Exact48x20 highlight footprint");
            }
            Call(f,"ChangeFrontIndex",1);Check((int)typeof(SeaPrototype).GetField("confirmationIndex",flags).GetValue(f)==1,"Navigation selects visible No variant");
            Call(f,"ChangeFrontIndex",-1);Check((int)typeof(SeaPrototype).GetField("confirmationIndex",flags).GetValue(f)==0,"Navigation restores visible Yes variant");
            Check(checkedPixels==16128,"Full two bitmap count");
            Debug.Log("PASS JOHN_CONFIRMATION_CURSOR_PLAYER16128pixels/two48x20sourceXOR7/PNGpalette/keyboardselectiontoggles; texture pixels not native-input or OS screenshot certification");
        }

        private static void CaptureConfirmation(SeaPrototype f,string choice)
        {
            var capture=ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                string folder=Path.GetFullPath("Builds/JohnInputRandomValidation");Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,"confirmation-"+choice+".png"),capture.EncodeToPNG());
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                int selected=(int)typeof(SeaPrototype).GetField("confirmationIndex",flags).GetValue(f);
                int slot=(int)typeof(SeaPrototype).GetField("characterIndex",flags).GetValue(f);
                var choices=(Texture2D[])typeof(SeaPrototype).GetField("selectedConfirmationChoices",flags).GetValue(f);
                var viewport=new GameViewport(capture.width,capture.height,640,400,true);
                Check(viewport.Scale==1,"This screen oracle requires640x480 test output");
                Color32[] actual=capture.GetPixels32(),expected=choices[selected].GetPixels32();
                int mismatches=0,left=368+(int)Math.Floor(viewport.X),top=OriginalFrontEnd.ConfirmationY(slot)+40+(int)Math.Floor(viewport.Y);
                for(int y=0;y<56;y++)for(int x=0;x<144;x++)
                    if(!actual[(capture.height-1-top-y)*capture.width+left+x].Equals(expected[(55-y)*144+x]))mismatches++;
                Check(mismatches==0,"Rendered choice screenshot mismatch "+choice+" pixels="+mismatches);
                Debug.Log("PASS JOHN_CONFIRMATION_SCREEN_"+choice+" 8064pixels/sourcebitmap/GUIviewport/readback; not OS screenshot or native-input certification");
            }
            finally{Destroy(capture);}
        }

        private IEnumerator Run()
        {
            yield return null;
            var f=FindObjectOfType<SeaPrototype>();Check(f!=null && f.enabled,"Frontend missing");CheckState(f);
            yield return Frames(f,true); // Normal main-menu empty polls.
            Call(f,"ChangeFrontIndex",1);Call(f,"ActivateFront");
            yield return Frames(f,true); // Character selection, same owner.
            Call(f,"ActivateFront");yield return Frames(f,false); // Detail display is not13D80.
            Call(f,"ActivateFront");yield return Frames(f,true); // Yes/no confirmation.
            VerifyConfirmationCursor(f);
            yield return new WaitForEndOfFrame();CaptureConfirmation(f,"yes");
            Call(f,"ChangeFrontIndex",1);
            yield return new WaitForEndOfFrame();CaptureConfirmation(f,"no");
            Call(f,"ChangeFrontIndex",-1);
            long before=f.CoveredInputDraws;
            Call(f,"ResolveDetailConfirmation",false);Check(f.CoveredInputDraws==before,"Cancel reset RNG");
            yield return Frames(f,true);
            Call(f,"ActivateFront");Call(f,"ActivateFront");Call(f,"ResolveDetailConfirmation",true);
            yield return Frames(f,false); // Authorized modern naming is not original poll.
            Check(f.PendingNewGame==null,"Unconfirmed naming unexpectedly created game");
            Debug.Log("PASS JOHN_INPUT_RANDOM_PLAYER24frames/menu+character+confirmation/sharedowner/noresetoncancel/manualname-nodraw; coverage=known input owners only, helper coverage pending; NOT city RNG certification");
        }
        private IEnumerator Start()
        {
            var run=Run();bool good=true;
            while(true)
            {
                bool more=false;try{more=run.MoveNext();}catch(Exception e){good=false;Debug.LogError("JOHN_INPUT_RANDOM_FAILED "+e);}
                if(!good || !more)break;yield return run.Current;
            }
            Application.Quit(good?0:1);
        }
    }
}
