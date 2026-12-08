using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Sea2.Prototype
{
    // Continues the normal frontend+NPC test; no teleport or fake handler admission.
    public static class JohnFirstTradeValidation
    {
        private static void Check(bool b,string why){if(!b)throw new InvalidDataException(why);}
        private static Texture2D Shot(){var t=new Texture2D(640,480,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,640,480),0,0,false);t.Apply();return t;}
        public static IEnumerator Run(OriginalJohnCityPlayer city)
        {
            byte[] bank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-walking.bytes"));
            var people=new JohnCityPeople(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-npcs.bytes")));
            int start=city.PlayerY*96+city.PlayerX,target=60*96+41;
            var previous=new Dictionary<int,int>();var q=new Queue<int>();previous.Add(start,-1);q.Enqueue(start);
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            while(q.Count>0 && !previous.ContainsKey(target))
            {
                int at=q.Dequeue(),x=at%96,y=at/96;
                for(int d=0;d<4;d++)
                {
                    int nx=x+dx[d],ny=y+dy[d];if(nx<0 || nx>=95 || ny<0 || ny>=94 || people.Contact(nx,ny,24)!=0)continue;
                    int next=96*ny+nx;if(previous.ContainsKey(next) || next==59*96+41)continue;
                    int a=bank[8+96*(ny+1)+nx],b=bank[8+96*(ny+1)+nx+1];
                    if(a>=bank[9250] || (b>=bank[9249] && b<bank[9250]) || b>=bank[9251])continue;
                    bool facility=false;for(int i=0;i<12;i++)if(bank[9224+2*i]==nx && bank[9225+2*i]==ny)facility=true;
                    if(facility)continue;previous.Add(next,at);q.Enqueue(next);
                }
            }
            Check(previous.ContainsKey(target),"No original terrain route to exchange doorstep");
            var path=new List<int>();for(int at=target;at!=start;at=previous[at])path.Add(at);path.Reverse();
            foreach(int step in path)Check(city.TryCityStep(step%96-city.PlayerX,step/96-city.PlayerY),"Rejected real doorstep step");
            Check(city.PlayerX==41 && city.PlayerY==60 && !city.StoryOpen,"Doorstep state");
            yield return null;yield return new WaitForEndOfFrame();
            var baseline=Shot();Color32[] original=baseline.GetPixels32();
            Check(city.TryCityStep(0,-1) && city.StoryOpen && city.StoryMessage==0xa7,"First direct trade entry failed A7");
            Check(city.PlayerX==41 && city.PlayerY==60,"Source CBA++/return position not retained");
            Check(!city.TryCityStep(0,1) && !city.AdvanceStory(32),"Story modal/Space guard failed");
            string[] args=Environment.GetCommandLineArgs();int aIndex=Array.IndexOf(args,"-sea2JohnHandoffCapture");
            string folder=aIndex>=0?Path.GetFullPath(args[aIndex+1]):Path.GetFullPath("Builds/JohnCityHandoffValidation");
            foreach(int id in new[]{0xa7,0xa8,0xa9,0xaa})
            {
                Check(city.StoryMessage==id,"Unexpected C8 ID; a wait skipped or replayed");
                yield return null;yield return new WaitForEndOfFrame();
                var frame=Shot();File.WriteAllBytes(Path.Combine(folder,"john-first-trade-"+id.ToString("x2")+".png"),frame.EncodeToPNG());UnityEngine.Object.Destroy(frame);
                Check(city.AdvanceStory(id==0xa7?27:id==0xa8?48:13),"C7 original key refused");
                if(id<0xaa)Check(city.StoryOpen,"Esc incorrectly cancelled entire story");
            }
            Check(!city.StoryOpen && city.StoryMessage==-1 && city.PlayerX==41 && city.PlayerY==60,"F8/F2 did not return to correct city cell");
            yield return null;yield return new WaitForEndOfFrame();
            var after=Shot();Color32[] restored=after.GetPixels32();
            for(int i=0;i<original.Length;i++)Check(original[i].r==restored[i].r && original[i].g==restored[i].g && original[i].b==restored[i].b,"Outer city redraw differs from doorstep at "+i);
            File.WriteAllBytes(Path.Combine(folder,"john-first-trade-return.png"),after.EncodeToPNG());
            UnityEngine.Object.Destroy(baseline);UnityEngine.Object.Destroy(after);
            Debug.Log("PASS JOHN_FIRST_TRADE normal city path->slot0(41,59)->sourceY+1(41,60); public33/no text/return1; A7A8A9AA4realPlayerframes; Esc advances not cancels/Space rejected; F8F2return0/no trade-menu bypass; outer city redraw307200GPU RGB exact; wait blink/native input pending");
        }
    }
}
