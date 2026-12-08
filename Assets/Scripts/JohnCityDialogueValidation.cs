using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Sea2.Prototype
{
    public static class JohnCityDialogueValidation
    {
        private static void Check(bool condition,string why){if(!condition)throw new InvalidDataException(why);}
        private static Texture2D Capture(){var t=new Texture2D(640,480,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,640,480),0,0,false);t.Apply();return t;}
        public static IEnumerator Run(OriginalJohnCityPlayer city)
        {
            byte[] bank=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-walking.bytes"));
            var layered=new JohnCityWalking(bank);
            layered.PaintPeople=delegate(byte[] canvas,int vx,int vy)
            {for(int y=272;y<304;y++)for(int x=288;x<320;x++)canvas[y*640+x]=15;};
            byte[] overlap=layered.Render(new byte[307200]);int preserved=0;
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                int block=2*(y/16)+x/16,atSprite=39972+160*block;
                int pos=2*(y%16)+(x%16)/8,bit=7-x%8;
                int keep=(bank[atSprite+128+pos]>>bit)&1,want=0;
                for(int plane=0;plane<4;plane++)want|=(((bank[atSprite+32*plane+pos]>>bit)&1)|keep)<<plane;
                Check(overlap[(272+y)*640+288+x]==want,"Main sprite erased prior NPC VRAM");
                preserved+=keep;
            }
            Check(preserved>0,"Overlap test measured no transparent pixels");
            Debug.Log("PASS JOHN_SPRITE_OVERLAP 1024 independent pixels, preserved prior VRAM at "+preserved+" transparent pixels");
            var people=new JohnCityPeople(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-npcs.bytes")));
            var queue=new Queue<int>();var previous=new Dictionary<int,int>();int start=city.PlayerY*96+city.PlayerX,goal=-1;
            int[] dx={0,1,0,-1},dy={-1,0,1,0};queue.Enqueue(start);previous.Add(start,-1);
            while(queue.Count>0 && goal<0)
            {
                int cell=queue.Dequeue(),x=cell%96,y=cell/96;
                for(int d=0;d<4;d++)
                {
                    int nx=x+dx[d],ny=y+dy[d];if(nx<0 || nx>=95 || ny<0 || ny>=94)continue;
                    int next=ny*96+nx;if(previous.ContainsKey(next))continue;
                    int contact=people.Contact(nx,ny,24);
                    if(contact==1){previous.Add(next,cell);goal=next;break;}
                    if(contact!=0)continue;
                    int a=bank[8+96*(ny+1)+nx],b=bank[8+96*(ny+1)+nx+1];
                    if(a>=bank[9250] || (b>=bank[9249] && b<bank[9250]) || b>=bank[9251])continue;
                    previous.Add(next,cell);queue.Enqueue(next);
                }
            }
            Check(goal>=0,"No source terrain path to NPC1");
            var path=new List<int>();for(int c=goal;c!=start;c=previous[c])path.Add(c);path.Reverse();
            for(int i=0;i<path.Count-1;i++)Check(city.TryCityStep(path[i]%96-city.PlayerX,path[i]/96-city.PlayerY),"Rejected path step "+i);
            yield return null;yield return new WaitForEndOfFrame();
            var before=Capture();Color32[] baseline=before.GetPixels32();int oldX=city.PlayerX,oldY=city.PlayerY;
            int last=path[path.Count-1];
            Check(!city.TryCityStep(last%96-city.PlayerX,last/96-city.PlayerY) && city.DialogueOpen,"Contact failed to open NPC frame");
            Check(city.PlayerX==oldX && city.PlayerY==oldY,"Dialogue contact moved player");
            Check(!city.TryCityStep(0,1),"Moved during dialogue");Check(!city.CloseDialogue(0),"NUL incorrectly closes");
            yield return null;yield return new WaitForEndOfFrame();
            var open=Capture();Color32[] pixels=open.GetPixels32();int changed=0,outside=0;
            for(int y=0;y<480;y++)for(int x=0;x<640;x++)
            {
                int i=(479-y)*640+x;bool different=pixels[i].r!=baseline[i].r || pixels[i].g!=baseline[i].g || pixels[i].b!=baseline[i].b;
                if(different){changed++;if(x<128 || x>=424 || y<200 || y>=332)outside++;}
            }
            Check(changed>0 && outside==0,"Dialogue modified outside saved rectangle");
            string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-sea2JohnHandoffCapture");
            string folder=at>=0?Path.GetFullPath(args[at+1]):Path.GetFullPath("Builds/JohnCityHandoffValidation");
            File.WriteAllBytes(Path.Combine(folder,"john-npc-dialogue-player.png"),open.EncodeToPNG());
            Check(city.CloseDialogue(32) && !city.DialogueOpen,"Source3FC5 Space->Enter failed to restore background");
            yield return null;yield return new WaitForEndOfFrame();
            var restored=Capture();Color32[] after=restored.GetPixels32();
            for(int i=0;i<after.Length;i++)Check(after[i].r==baseline[i].r && after[i].g==baseline[i].g && after[i].b==baseline[i].b,"GPU background restore mismatch "+i);
            UnityEngine.Object.Destroy(before);UnityEngine.Object.Destroy(open);UnityEngine.Object.Destroy(restored);
            Debug.Log("PASS JOHN_NPC_DIALOGUE source terrain route steps="+path.Count+"; contact1 MESSAGE282 opens without movement; modal movement blocked; NUL rejected/Space translated to Enter accepted; changed pixels="+changed+" confined296x132; restored307200GPU RGB exact; native input/wait blink pending");
        }
    }
}
