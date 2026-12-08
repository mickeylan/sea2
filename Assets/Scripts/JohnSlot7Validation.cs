using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Sea2.Prototype
{
    public static class JohnSlot7Validation
    {
        private static void Check(bool b,string why){if(!b)throw new InvalidDataException(why);}
        private static Texture2D Shot(){var t=new Texture2D(640,480,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,640,480),0,0,false);t.Apply();return t;}
        public static IEnumerator Run(OriginalJohnCityPlayer city)
        {
            string root=Path.Combine(Application.streamingAssetsPath,"OriginalCity");
            byte[] bank=File.ReadAllBytes(Path.Combine(root,"john-city-walking.bytes"));
            var people=new JohnCityPeople(File.ReadAllBytes(Path.Combine(root,"john-city-npcs.bytes")));
            int start=city.PlayerY*96+city.PlayerX,target=50*96+69;
            var previous=new Dictionary<int,int>();var q=new Queue<int>();previous.Add(start,-1);q.Enqueue(start);
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            while(q.Count>0 && !previous.ContainsKey(target))
            {
                int at=q.Dequeue(),x=at%96,y=at/96;
                for(int d=0;d<4;d++)
                {
                    int nx=x+dx[d],ny=y+dy[d];if(nx<0 || nx>=95 || ny<0 || ny>=94 || people.Contact(nx,ny,24)!=0)continue;
                    int next=96*ny+nx;if(previous.ContainsKey(next))continue;
                    int a=bank[8+96*(ny+1)+nx],b=bank[8+96*(ny+1)+nx+1];
                    if(a>=bank[9250] || (b>=bank[9249] && b<bank[9250]) || b>=bank[9251])continue;
                    bool facility=false;for(int i=0;i<12;i++)if(bank[9224+2*i]==nx && bank[9225+2*i]==ny)facility=true;
                    if(facility)continue;previous.Add(next,at);q.Enqueue(next);
                }
            }
            Check(previous.ContainsKey(target),"No source route to slot7 doorstep");
            var path=new List<int>();for(int at=target;at!=start;at=previous[at])path.Add(at);path.Reverse();
            foreach(int step in path)Check(city.TryCityStep(step%96-city.PlayerX,step/96-city.PlayerY),"Slot7 route blocked");
            yield return null;yield return new WaitForEndOfFrame();
            // Preserve the actual pre-entry viewport in a separate walking oracle.
            // Source upward entry may scroll; CBA++ does not undo that scroll.
            var live=(JohnCityWalking)typeof(OriginalJohnCityPlayer).GetField("walking",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(city);
            var oracle=new JohnCityWalking(bank);oracle.PaintPeople=people.Paint;
            foreach(string property in new[]{"X","Y","ViewX","ViewY"})typeof(JohnCityWalking).GetProperty(property).SetValue(oracle,typeof(JohnCityWalking).GetProperty(property).GetValue(live,null),null);
            Check(oracle.Move(0,-1) && oracle.Facility==7,"Oracle entry");oracle.MoveBelowFacility(7);
            byte[] cityBank=File.ReadAllBytes(Path.Combine(root,"john-start-city.bytes"));
            var baseMap=new byte[307200];Array.Copy(cityBank,8,baseMap,0,307200);byte[] expected=oracle.Render(baseMap);
            Check(city.TryCityStep(0,-1) && city.StoryOpen && city.StoryMessage==0x16,"Slot7 first message");
            Check(city.PlayerX==69 && city.PlayerY==50,"Slot7 source Y+1");
            string[] args=Environment.GetCommandLineArgs();int ai=Array.IndexOf(args,"-sea2JohnHandoffCapture");
            string folder=ai>=0?Path.GetFullPath(args[ai+1]):Path.GetFullPath("Builds/JohnCityHandoffValidation");
            for(int id=0x16;id<=0x36;id++)
            {
                Check(city.StoryMessage==id && !city.Slot7Complete,"Slot7 message/order");
                byte[] state=city.Slot7State;Check((state[0xcd6]&1)==0 && state[0x2e1b]==255,"Premature flag/join");
                Check((state[0x2ea9]&48)==(id>=0x32?32:0),"Ship must appear after28waits only");
                Check(!city.AdvanceStory(32) && !city.TryCityStep(0,1),"Story modal input");
                yield return null;yield return new WaitForEndOfFrame();
                var frame=Shot();File.WriteAllBytes(Path.Combine(folder,"john-slot7-"+id.ToString("x2")+".png"),frame.EncodeToPNG());UnityEngine.Object.Destroy(frame);
                Check(city.AdvanceStory(id%2==0?27:13),"C7 accepted key refused");
            }
            Check(city.Slot7Complete && !city.StoryOpen,"Slot7 did not return");
            var final=city.Slot7State;Check((final[0xcd6]&1)==1 && final[0x2ea9]==32 && final[0x2e1b]==69 && final[0x205e]==6,"Slot7 final effects");
            yield return null;yield return new WaitForEndOfFrame();
            var after=Shot();var restored=after.GetPixels32();
            Check(live.ViewX==oracle.ViewX && live.ViewY==oracle.ViewY,"Source entry scroll was lost");
            for(int y=0;y<480;y++)for(int x=0;x<640;x++)
            {
                int p=307208+expected[y*640+x]*3;Color32 actual=restored[(479-y)*640+x];
                Check(actual.r==cityBank[p] && actual.g==cityBank[p+1] && actual.b==cityBank[p+2],"Slot7 source city RGB redraw "+(y*640+x));
            }
            File.WriteAllBytes(Path.Combine(folder,"john-slot7-return.png"),after.EncodeToPNG());UnityEngine.Object.Destroy(after);
            Check(oracle.Move(0,-1) && oracle.Facility==7,"Revisit oracle entry");oracle.MoveBelowFacility(7);expected=oracle.Render(baseMap);
            Check(city.TryCityStep(0,-1) && city.StoryOpen && city.StoryMessage==0 && city.Slot7Complete,"Revisit must show only message0000, not initial story");
            Check(!city.AdvanceStory(32) && !city.TryCityStep(0,1),"Revisit modal/Space");
            yield return null;yield return new WaitForEndOfFrame();
            var revisit=Shot();File.WriteAllBytes(Path.Combine(folder,"john-slot7-revisit-00.png"),revisit.EncodeToPNG());UnityEngine.Object.Destroy(revisit);
            Check(city.AdvanceStory(27) && !city.StoryOpen && !city.AdvanceStory(13),"Revisit must end after exactly one C7");
            byte[] retained=city.Slot7State;for(int i=0;i<65536;i++)Check(retained[i]==final[i],"Business state changed on revisit");
            Check(retained[0xcd6]==1 && retained[0x2ea9]==32 && city.PlayerX==69 && city.PlayerY==50,"Revisit flags/ship/cell");
            yield return null;yield return new WaitForEndOfFrame();
            var revisitReturn=Shot();var rgb=revisitReturn.GetPixels32();
            for(int y=0;y<480;y++)for(int x=0;x<640;x++){int p=307208+3*expected[y*640+x];Color32 a=rgb[(479-y)*640+x];Check(a.r==cityBank[p] && a.g==cityBank[p+1] && a.b==cityBank[p+2],"Revisit source redraw");}
            File.WriteAllBytes(Path.Combine(folder,"john-slot7-revisit-return.png"),revisitReturn.EncodeToPNG());UnityEngine.Object.Destroy(revisitReturn);
            Debug.Log("PASS JOHN_SLOT7 actual normalcity walk"+path.Count+"steps->69,49->33realframes/C7->shipafter28/join69+flagafter33/return0->69,50;307200GPU RGB restore;65536business state retained; method-driven not native OS input");
            Debug.Log("PASS JOHN_SLOT7_REVISIT actual message0000/portrait6/slot1/oneC7 Esc/Space refused/F8F2return0;65536business state unchanged/flag01/ship20;307200GPU source redraw;no normalhandler admission");
        }
    }
}
