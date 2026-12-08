using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Sea2.Prototype
{
    // Modern Player integration test, not native keyboard/IME or original execution.
    public sealed class JohnCityHandoffValidation : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2JohnHandoff")>=0)
                new GameObject("John frontend handoff validation").AddComponent<JohnCityHandoffValidation>();
        }
        private static void Call(SeaPrototype front,string method,params object[] args)
        {
            typeof(SeaPrototype).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(front,args);
        }
        private static void Check(bool value,string message)
        {if(!value)throw new InvalidOperationException(message);}
        private IEnumerator Start()
        {
            yield return null;
            bool good=true;
            SeaPrototype front=FindObjectOfType<SeaPrototype>();
            try
            {
                Check(front!=null && front.enabled,"frontend missing");
                Call(front,"ChangeFrontIndex",1);Call(front,"ActivateFront");
                Call(front,"ActivateFront");Call(front,"ActivateFront");Call(front,"ActivateFront");
                Check(FindObjectOfType<OriginalJohnCityPlayer>()==null,"entered before name review");
                Call(front,"ReviewManualName");Call(front,"ResolveManualName",true);
                Check(front.PendingNewGame!=null && front.PendingNewGame.CharacterSlot==0,"wrong selection");
                var city=FindObjectOfType<OriginalJohnCityPlayer>();
                Check(city!=null && object.ReferenceEquals(city.Selection,front.PendingNewGame),"handoff lost identity");
                Call(front,"ResolveManualName",true);
                Check(FindObjectsOfType<OriginalJohnCityPlayer>().Length==1,"duplicate confirm created city twice");
            }
            catch(Exception e){good=false;Debug.LogError("JOHN_HANDOFF_FAILED "+e);}
            if(!good){Application.Quit(1);yield break;}
            yield return null;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();
            try
            {
                var city=FindObjectOfType<OriginalJohnCityPlayer>();
                Check(city!=null && city.IsReady && !front.enabled,"city did not take frontend ownership");
                Check(front.PendingNewGame.InitializationState==NewGameInitializationState.Uninitialized,"falsely marked runtime initialization complete");
                Check(Screen.width==640 && Screen.height==480,"test dimensions");
                var image=new Texture2D(640,480,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,640,480),0,0,false);image.Apply();
                byte[] bank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-start-city.bytes"));
                // Product now includes baseline NPC sprites. Keep no-NPC source pixel regression
                // in Test-JohnCityWalking; here compare actual GPU to the populated composition.
                byte[] initial=new byte[307200];Array.Copy(bank,8,initial,0,initial.Length);
                var oracle=new JohnCityWalking(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-walking.bytes")));
                var people=new JohnCityPeople(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-npcs.bytes")));
                oracle.PaintPeople=people.Paint;
                byte[] populated=oracle.Render(initial);int npcChanged=0;
                for(int i=0;i<initial.Length;i++)if(initial[i]!=populated[i])npcChanged++;
                Check(npcChanged>0,"NPC layer made no visible change");
                Color32[] actual=image.GetPixels32();int different=0;
                for(int y=0;y<480;y++)for(int x=0;x<640;x++)
                {
                    int p=8+307200+3*populated[y*640+x];Color32 c=actual[(479-y)*640+x];
                    if(c.r!=bank[p] || c.g!=bank[p+1] || c.b!=bank[p+2])different++;
                }
                if(different!=0){Directory.CreateDirectory("Builds/JohnCityDialogueValidation");File.WriteAllBytes("Builds/JohnCityDialogueValidation/failed-initial-gpu.png",image.EncodeToPNG());}
                Check(different==0,"GPU mismatch count="+different);
                string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-sea2JohnHandoffCapture");
                string folder=at>=0?Path.GetFullPath(args[at+1]):Path.GetFullPath("Builds/JohnCityHandoffValidation");
                Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,"john-handoff-player.png"),image.EncodeToPNG());Destroy(image);
                Debug.Log("PASS JOHN_CITY_HANDOFF normal menu methods -> John details -> name review/confirm -> one city; immutable request identity/ownership; 307200 GPU RGB exact; not native input or complete playable city");
            }
            catch(Exception e){good=false;Debug.LogError("JOHN_HANDOFF_FAILED "+e);}
            if(!good){Application.Quit(1);yield break;}
            byte[] movedIndices=null;
            try
            {
                var city=FindObjectOfType<OriginalJohnCityPlayer>();
                byte[] walkingBank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-walking.bytes"));
                var oracle=new JohnCityWalking(walkingBank);
                var people=new JohnCityPeople(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-npcs.bytes")));
                oracle.PaintPeople=people.Paint;
                Check(oracle.Move(0,-1) && city.TryCityStep(0,-1),"initial up step rejected");
                Check(oracle.X==54 && oracle.Y==67 && oracle.Facility==3,"source facility3 entrance not detected");
                Check(!city.TryCityStep(2,0),"invalid long step accepted");
                byte[] bank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-start-city.bytes"));
                byte[] initial=new byte[307200];Array.Copy(bank,8,initial,0,initial.Length);
                movedIndices=oracle.Render(initial);
                int changed=0;for(int i=0;i<initial.Length;i++)if(initial[i]!=movedIndices[i])changed++;
                Check(changed>0,"movement did not change rendered pixels");
            }
            catch(Exception e){good=false;Debug.LogError("JOHN_WALK_FAILED "+e);}
            if(!good){Application.Quit(1);yield break;}
            yield return null;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();
            try
            {
                var image=new Texture2D(640,480,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,640,480),0,0,false);image.Apply();
                Color32[] pixels=image.GetPixels32();
                byte[] bank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-start-city.bytes"));
                int different=0;
                for(int y=0;y<480;y++)for(int x=0;x<640;x++)
                {
                    int p=307208+3*movedIndices[y*640+x];Color32 c=pixels[(479-y)*640+x];
                    if(c.r!=bank[p] || c.g!=bank[p+1] || c.b!=bank[p+2])different++;
                }
                Check(different==0,"moved GPU mismatch="+different);
                string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-sea2JohnHandoffCapture");
                string folder=at>=0?Path.GetFullPath(args[at+1]):Path.GetFullPath("Builds/JohnCityHandoffValidation");
                File.WriteAllBytes(Path.Combine(folder,"john-walking-player.png"),image.EncodeToPNG());Destroy(image);
                Debug.Log("PASS JOHN_CITY_WALK actual Player step54,68->54,67 facility3 detected; invalid long step refused; changed pixels and307200GPU RGB exact; method-driven not native-key certification");
            }
            catch(Exception e){good=false;Debug.LogError("JOHN_WALK_FAILED "+e);}
            if(!good){Application.Quit(1);yield break;}
            var dialogueTest=JohnCityDialogueValidation.Run(FindObjectOfType<OriginalJohnCityPlayer>());
            while(good)
            {
                bool more=false;
                try{more=dialogueTest.MoveNext();}
                catch(Exception e){good=false;Debug.LogError("JOHN_DIALOGUE_FAILED "+e);}
                if(!good || !more)break;
                yield return dialogueTest.Current;
            }
            if(!good){Application.Quit(1);yield break;}
            var tradeTest=JohnFirstTradeValidation.Run(FindObjectOfType<OriginalJohnCityPlayer>());
            while(good)
            {
                bool more=false;
                try{more=tradeTest.MoveNext();}
                catch(Exception e){good=false;Debug.LogError("JOHN_FIRST_TRADE_FAILED "+e);}
                if(!good || !more)break;
                yield return tradeTest.Current;
            }
            if(!good){Application.Quit(1);yield break;}
            var slot7Test=JohnSlot7Validation.Run(FindObjectOfType<OriginalJohnCityPlayer>());
            while(good)
            {
                bool more=false;
                try{more=slot7Test.MoveNext();}
                catch(Exception e){good=false;Debug.LogError("JOHN_SLOT7_FAILED "+e);}
                if(!good || !more)break;
                yield return slot7Test.Current;
            }
            if(!good){Application.Quit(1);yield break;}
            var event09Test=JohnEvent09Validation.Run(FindObjectOfType<OriginalJohnCityPlayer>());
            while(good)
            {
                bool more=false;try{more=event09Test.MoveNext();}
                catch(Exception e){good=false;Debug.LogError("JOHN_EVENT09_FAILED "+e);}
                if(!good || !more)break;yield return event09Test.Current;
            }
            Application.Quit(good?0:1);
        }
    }
}
