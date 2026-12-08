using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Sea2.Prototype
{
    // Opt-in texture-layer test. Does NOT replace/relax JohnCityHandoffValidation's
    // full-screen GPU gate. Source compositors are shared, not independent DOS evidence.
    public sealed class JohnEvent09TextureValidation : MonoBehaviour
    {
        [Serializable]
        private sealed class Result
        {
            public string scope="event09 Player game texture only; shared source compositors; method-driven, not native input";
            public bool texturePassed, screenPassed;
            public int pages, pixelsPerFrame=307200, textureFrames, walkSteps, c4NegativePixels;
            public int initialScreenDifferences=-1, returnScreenDifferences=-1;
            public string screenStatus="NOT_RUN", error="";
            public string pending="Exact BIOS-ROM money UI and audio13 remain pending; no license/watermark changes; not host-gate approval";
        }
        private readonly Result result=new Result();
        private string folder, root;
        private byte[] cityBank, baseMap, expectedPalette;
        private JohnCityWalking oracle;
        private JohnCityPeople people;
        private JohnRandomTimeline randomOracle;
        private OriginalJohnCityPlayer city;
        private int lastEntryDraw;
        private byte[] expectedDS;
        private JohnPortDailyInputs persistentStepFleet;
        private byte[] rawDailyInputs;
        private byte oracleTime=24;
        private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private bool Stage21Only {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2JohnStage21")>=0;}}
        private static readonly int[] Slots={1,1,2,2,1,1,1,1,1,1,2,1,1,2,1,1,2,1,2,1,1,1,2};
        private static readonly int[] Faces={97,98,0,0,98,97,97,31,97,97,0,97,97,0,31,31,0,98,0,98,31,98,0};

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2JohnEvent09Texture")>=0)
                new GameObject("Independent event09 texture validation").AddComponent<JohnEvent09TextureValidation>();
        }
        private static void Check(bool value,string why)
        {if(!value)throw new InvalidDataException(why);}
        private byte[] Bank(string name){return File.ReadAllBytes(Path.Combine(root,name));}
        private static void Call(SeaPrototype front,string method,params object[] args)
        {typeof(SeaPrototype).GetMethod(method,Private).Invoke(front,args);}
        private static Dictionary<int,byte[]> ReadFacilityMessages(byte[] bank)
        {
            var messages=new Dictionary<int,byte[]>();using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {r.ReadBytes(8);int n=r.ReadUInt16();for(int i=0;i<n;i++){r.ReadUInt16();r.ReadBytes(15232);}n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16();messages[id]=r.ReadBytes(r.ReadUInt16());}}
            return messages;
        }
        private IEnumerator AwaitExpectedReturn(int start,int duration,int completed,string label)
        {
            Check(city.PortActivityReturning&&!city.StoryOpen&&city.CompletedFacilityActivities==completed,"Expected commonreturn starts "+label);
            Check(city.PendingFacilityActivityDuration==duration&&city.ActivityCityRedraws==2&&city.ActivityFirstRedrawTick==start&&city.ActivitySecondRedrawTick==start+duration,"Expected retainedduration/twoB303 "+label);
            int to=start+duration;Check(start==oracleTime&&to<70,"Bounded persistent same-day oracle "+label);expectedDS[0x535]=(byte)to;
            for(int cursor=start;cursor<to;cursor++){expectedDS[0xc2ea]=(byte)cursor;expectedDS=persistentStepFleet.StepFleet(expectedDS,randomOracle.Next);}
            int fleet=expectedDS[0xc2d4]|expectedDS[0xc2d5]<<8,wx=unchecked((short)(expectedDS[fleet]|expectedDS[fleet+1]<<8)),wy=unchecked((short)(expectedDS[fleet+2]|expectedDS[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=rawDailyInputs[12310+cell];
            if((expectedDS[0xcb3]&15)!=0)expectedDS[0xcb1]=(byte)((expectedDS[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+randomOracle.Next(2),7),turn=randomOracle.Next(3)-1,quarter=randomOracle.Next(5)/4;expectedDS[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}expectedDS[0xcb2]=rawDailyInputs[12760+cell];expectedDS[0xcb3]&=240;
            byte[] pb=Bank("john-port-palettes.bytes"),goal=new byte[48];Array.Copy(pb,16+48*pb[8+to/12],goal,0,48);bool changed=false;for(int i=0;i<48;i++){changed|=expectedDS[0xbcd6+i]!=goal[i];expectedDS[0x8c36+i]=expectedDS[0xbcd6+i]=goal[i];}expectedDS[0xa4aa]=(byte)(changed?1:0);
            for(int polls=0;city.PortActivityReturning;polls++){Check(polls<600&&city.PortActivityBlocker==null,"Expected commonreturn bounded "+label+" "+city.PortActivityBlocker);CheckReturnInputExcluded();yield return null;}CheckReturnInputExcluded();
            CheckState(expectedDS,"Expected commonreturn fullDS "+label);Check(city.CurrentRandomState==randomOracle.State&&city.CompletedFacilityActivities==completed+1&&city.DailyFleetCursor==to&&city.CityTime==to&&city.DailyCyclePhase==JohnPortDayCycle.Phase.Activity,"Expected persistent time/RNG/phase "+label);
            oracleTime=(byte)to;PaintOracleClock(oracleTime);int[] channels={1,2,0};for(int i=0;i<16;i++)for(int ch=0;ch<3;ch++)expectedPalette[3*i+ch]=(byte)((expectedDS[0xbcd6+3*i+channels[ch]]*4*255+31)/63);oracle.FaceAfterFacilityReturn();oracle.FaceAfterFacilityReturn();yield return null;
        }
        private IEnumerator AwaitGenuineOvernight()
        {
            byte[] walk=Bank("john-city-walking.bytes");WalkTo(walk[9232],walk[9233]+1);
            int start=oracleTime,day=expectedDS[0x534],completed=city.CompletedFacilityActivities;
            var entry=new JohnFirstTradeEvent(Bank("john-first-trade-event.bytes"),expectedDS);entry.ExecutePublic();byte[] incoming=entry.State();
            int visits=(incoming[0xcba]|incoming[0xcbb]<<8)+1;incoming[0xcba]=(byte)visits;incoming[0xcbb]=(byte)(visits>>8);incoming[0xb876]=4;
            // Composed source-backed child script, but retained DS and RNG never taken from the Player.
            var script=new JohnWildcardEntrance(incoming,oracleTime);
            Step(0,-1);oracle.MoveBelowFacility(4);int duration=lastEntryDraw+2;
            Check(city.StoryOpen&&city.PendingFacilityActivityDuration==duration,"Real accommodation retained entrance");CheckState(script.State(),"Sleep entrance retained fullDS");
            while(!script.Finished){Check(city.StoryOpen&&city.StoryMessage==script.Message,"Sleep exact wildcard MSG");yield return null;Check(city.AdvanceStory(13),"Sleep strict entrance ACK");script.CompleteWait();expectedDS=script.State();if(script.Finished){int word=randomOracle.Next(0x3fff)|0xc000;expectedDS[0xbdc6]=(byte)word;expectedDS[0xbdc7]=(byte)(word>>8);}CheckState(expectedDS,"Sleep entrance ACK fullDS");Check(city.CurrentRandomState==randomOracle.State,"Sleep entrance continuousRNG");}
            Check(city.OrdinaryOpen&&city.OrdinarySelection==0&&!city.PortActivityReturning,"Real MENU4 parent");
            Check(city.OrdinaryKey(31)&&city.OrdinaryKey(31)&&city.OrdinarySelection==2&&city.OrdinaryKey(13),"Real MENU4 row2 sleep");
            for(int polls=0;city.ParentMenuRestoring;polls++){Check(polls<180,"Sleep parent796D bounded");yield return null;}
            FieldInfo black=typeof(OriginalJohnCityPlayer).GetField("accommodationBlack",Private);Check(black.GetValue(city)!=null&&!city.OrdinaryNotice,"Real99F2 black owner");expectedDS[0xcb0]|=128;
            for(int polls=0;black.GetValue(city)!=null;polls++){Check(polls<300,"Sleep99F2 bounded");CheckReturnInputExcluded();yield return null;}
            Check(city.PortActivityReturning&&city.CurrentRandomState==randomOracle.State&&city.ActivityCityRedraws==2&&city.ActivityFirstRedrawTick==start&&city.ActivitySecondRedrawTick==start+duration,"Sleep twoB303 retained duration/no fade RNG");
            expectedDS[0x535]=72;for(int i=0;i<48;i++)expectedDS[0xbcd6+i]=0;expectedDS[0xa4aa]=1; /* Sleep stackblack leaves target8C36 intact. */CheckState(expectedDS,"Sleep black endpoint fullDS beforefleets");
            for(int cursor=start;cursor<72;cursor++)if(cursor<70){expectedDS[0xc2ea]=(byte)cursor;expectedDS=persistentStepFleet.StepFleet(expectedDS,randomOracle.Next);}
            expectedDS=JohnPortDayEnd.Apply(expectedDS,randomOracle.Next);Check(expectedDS[0xcad]==24,"Sleep dayend CAD24");
            for(int cursor=0;cursor<expectedDS[0xcad];cursor++){expectedDS[0xc2ea]=(byte)cursor;expectedDS=persistentStepFleet.StepFleet(expectedDS,randomOracle.Next);}
            expectedDS[0x534]++;expectedDS[0x535]=24;
            int fleet=expectedDS[0xc2d4]|expectedDS[0xc2d5]<<8,wx=unchecked((short)(expectedDS[fleet]|expectedDS[fleet+1]<<8)),wy=unchecked((short)(expectedDS[fleet+2]|expectedDS[fleet+3]<<8)),cell=(wy/24/3)*30+wx/24/3,wind=rawDailyInputs[12310+cell];
            if((expectedDS[0xcb3]&15)!=0)expectedDS[0xcb1]=(byte)((expectedDS[0xcb1]&63)|(wind&192));else{int low=Math.Min((wind&7)+randomOracle.Next(2),7),turn=randomOracle.Next(3)-1,quarter=randomOracle.Next(5)/4;expectedDS[0xcb1]=(byte)((((wind&248)+turn*quarter*8)&56)+low);}expectedDS[0xcb2]=rawDailyInputs[12760+cell];expectedDS[0xcb3]&=240;
            byte[] pb=Bank("john-port-palettes.bytes");for(int i=0;i<48;i++)expectedDS[0x8c36+i]=expectedDS[0xbcd6+i]=pb[16+48*pb[10]+i];expectedDS[0xa4aa]=1;
            for(int polls=0;city.PortActivityReturning;polls++){Check(polls<1000&&city.PortActivityBlocker==null,"Sleep nextday bounded "+city.PortActivityBlocker);CheckReturnInputExcluded();yield return null;}CheckReturnInputExcluded();
            CheckState(expectedDS,"Sleep orderedfleet-dayend-tail-calendar-weather-palette fullDS");Check(city.CurrentRandomState==randomOracle.State&&city.CompletedFacilityActivities==completed+1&&city.CityTime==24&&city.DailyFleetCursor==24&&city.DailyCyclePhase==JohnPortDayCycle.Phase.Activity&&expectedDS[0x534]==day+1,"Sleep one day persistent RNG/cursor");
            oracleTime=24;PaintOracleClock(24);int[] channels={1,2,0};for(int i=0;i<16;i++)for(int ch=0;ch<3;ch++)expectedPalette[3*i+ch]=(byte)((expectedDS[0xbcd6+3*i+channels[ch]]*4*255+31)/63);oracle.FaceAfterFacilityReturn();oracle.FaceAfterFacilityReturn();yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"slot5-overnight-nextday-texture");
            Debug.Log("PASS JOHN_SLOT5_OVERNIGHT realMENU4row2/99F2/twoB303/continuousIndependentDS-RNG-inputs/onecalendar-day/cursor24/full65536DS/CPU-GPU; childscript and dailyhelpers shared not DOS independent");
        }
        private void CheckReturnInputExcluded()
        {
            uint rng=city.CurrentRandomState;byte[] before=city.Slot7State;
            Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.TryTalkToNpc()&&!city.AdvanceStory(13)&&!city.PollTradeMenu(false,false,13)&&!city.OrdinaryKey(13)&&!city.OpenOperationMenu(0),"Common return excludes walking/idle/talk/story/trade/ordinary/operation including completionframe");
            Check(city.CurrentRandomState==rng,"Common return input cannot draw RNG");byte[] after=city.Slot7State;for(int i=0;i<65536;i++)Check(before[i]==after[i],"Common return input DS immutable "+i);
        }
        private IEnumerator Start()
        {
            string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-sea2JohnEvent09TextureCapture");
            folder=Path.GetFullPath(at>=0 && at+1<args.Length?args[at+1]:"Builds/JohnEvent09TextureValidation");
            Directory.CreateDirectory(folder);
            WriteResult(); // Invalidate any previous run's PASS before validation starts.
            var run=Run();bool good=true;
            while(good)
            {
                bool more=false;
                try{more=run.MoveNext();}
                catch(Exception e){good=false;result.error=e.ToString();Debug.LogError("JOHN_EVENT09_TEXTURE_FAILED "+e);}
                if(!good || !more)break;
                yield return run.Current;
                if(SceneMusicValidation.Enabled)
                {
                    var audio=SceneMusicValidation.Checkpoint(city);
                    while(good)
                    {
                        bool next=false;
                        try{next=audio.MoveNext();}catch(Exception e){good=false;result.error=e.ToString();Debug.LogError("SCENE_MUSIC_FAILED "+e);}
                        if(!good||!next)break;
                        yield return audio.Current;
                    }
                }
            }
            try
            {
                if(good)
                {
                    SceneMusicValidation.Complete();
                    bool quitPath=city.OpenOperationMenu(3)&&city.OperationKey(30)&&city.OperationKey(13)&&city.OperationMenuId==0x14&&city.OperationKey(30)&&city.OperationKey(13)&&city.SystemMenuOpen;
                    Check(quitPath,"original rightmenu quit path");
                    Check(city.SystemKey(89),"original rightmenu quit confirmation refused");
                    Debug.Log("PASS JOHN_SYSTEM_EXIT_PLAYER originalright4->MENU14row3->confirmed through production menu owner; method-driven not OS keyboard");
                }
                result.texturePassed=good;
                WriteResult();
                if(good)Debug.Log("PASS JOHN_EVENT09_TEXTURE pages="+result.pages+" frames="+result.textureFrames+" all307200RGB/CPU+GPU; walkSteps="+result.walkSteps+"; C4negativePixels="+result.c4NegativePixels+"; all65536business bytes checked per page+return; texture-only exit, screenStatus="+result.screenStatus);
            }
            catch(Exception e)
            {
                good=false;result.texturePassed=false;result.error=e.ToString();
                WriteResult();
                Debug.LogError("JOHN_EVENT09_TEXTURE_FAILED "+e);
            }
            if(!good)Application.Quit(1);
        }
        private void WriteResult()
        {
            File.WriteAllText(Path.Combine(folder,"result.txt"),"texturePassed="+result.texturePassed+"\nscreenPassed="+result.screenPassed+"\npages="+result.pages+"\nframes="+result.textureFrames+"\ninitialScreenDifferences="+result.initialScreenDifferences+"\nreturnScreenDifferences="+result.returnScreenDifferences+"\nscreenStatus="+result.screenStatus+"\npending="+result.pending+"\nerror="+result.error);
        }
        private void PaintOracleMoney(byte[] target,uint money)
        {
            byte[] ascii=Bank("windows-information-ascii.bytes");int signed=unchecked((int)money);
            string[] bands={unchecked((short)(signed%10000)).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5),unchecked((ushort)(signed/10000)).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5)};
            Check(bands[0].Length==5&&bands[1].Length==5,"Bounded money width");
            string[] rows={"38444C5464443800","1030101010103800","3844040810207C00","7804043804047800","081828487C080800","7C40407804047800","3840407844443800","7C04081020202000","3844443844443800","3844443C04043800"};
            for(int row=0;row<2;row++)for(int col=0;col<5;col++)for(int y=0;y<16;y++)for(int x=0;x<8;x++)
            {char ch=bands[row][col];int bits=0;if(ch!=' ')bits=Convert.ToByte(rows[ch-'0'].Substring(y/2*2,2),16);else{int at=-1;for(int g=0;g<17;g++)if(ascii[9+9*g]==32)at=10+9*g;Check(at>=0,"Raw money space glyph");bits=ascii[at+y/2];}target[(360+40*row+y)*640+40+8*col+x]=(byte)(((bits>>(7-x))&1)==0?7:0);}
        }
        private void PaintOracleClock(byte time)
        {
            // Independent formula and direct raw-bank raster; do not call production clock/loader.
            string text=String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0,2}:{1:00} {2}.M",1+((time+33)%36)/3,20*(time-3*(time/3)),time<36?'A':'P');
            byte[] bank=Bank("windows-information-ascii.bytes");
            // Independent literal readability specification, not production Glyph().
            // Only decimal digits changed; all old non-digit raw-bank oracles stay.
            string[] digitRows={"38444C5464443800","1030101010103800","3844040810207C00","7804043804047800","081828487C080800","7C40407804047800","3840407844443800","7C04081020202000","3844443844443800","3844443C04043800"};
            for(int d=0;d<10;d++)for(int g=0;g<17;g++)if(bank[9+9*g]==48+d)
                for(int y=0;y<8;y++)bank[10+9*g+y]=Convert.ToByte(digitRows[d].Substring(y*2,2),16);
            for(int i=0;i<text.Length;i++)
            {
                int at=-1;for(int g=0;g<17;g++)if(bank[9+9*g]==text[i])at=10+9*g;
                Check(at>=0,"Independent information clock glyph");
                for(int y=0;y<16;y++)for(int x=0;x<8;x++)baseMap[(184+y)*640+8+8*i+x]=(byte)(((bank[at+y/2]>>(7-x))&1)==0?7:0);
            }
            // DS month/day are zero based; retained calendar advances only through real sleep.
            // DS8BAF="%s.%2d", logical(3,40), Y40 once.
            string calendar=String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0,3}.{1,2}",expectedDS==null?5:expectedDS[0x533]+1,expectedDS==null?17:expectedDS[0x534]+1);
            for(int i=0;i<calendar.Length;i++)
            {
                int at=-1;for(int g=0;g<17;g++)if(bank[9+9*g]==calendar[i])at=10+9*g;
                Check(at>=0,"Independent calendar glyph");
                for(int y=0;y<16;y++)for(int x=0;x<8;x++)baseMap[(80+y)*640+24+8*i+x]=(byte)(((bank[at+y/2]>>(7-x))&1)==0?7:0);
            }
            PaintOracleMoney(baseMap,expectedDS==null?0u:BitConverter.ToUInt32(expectedDS,0x12ae));
            // Fixed original MESSAGE181 and descriptor port0 name fixture.
            // Decode serialized PAT directly, never the production name renderer.
            byte[] portBank=Bank("john-information-port0.bytes");
            for(int y=64;y<80;y++)for(int x=488;x<632;x++)baseMap[y*640+x]=7;
            for(int g=0;g<7;g++)for(int y=0;y<14;y++)for(int x=0;x<16;x++)
            {
                int at=10+30*g+2*y+x/8,left=488+16*(g<3?g:g-3),top=g<3?48:64;
                baseMap[(top+y)*640+left+x]=(byte)((portBank[at]&(128>>(x%8)))==0?7:0);
            }
            // Fixed source numeric fixture for this complete career trace. Independent
            // of production Text()/Draw(); all live DS bytes are checked separately.
            string[] numbers={"1522","    0","  780","    0","  770","    0"," 100"};
            for(int j=0;j<numbers.Length;j++)for(int i=0;i<numbers[j].Length;i++)
            {
                int at=-1;for(int g=0;g<17;g++)if(bank[9+9*g]==numbers[j][i])at=10+9*g;
                Check(at>=0,"Independent information numeric glyph");
                int left=j<2?48:560,top=j==0?56:j==1?288:136+32*(j-2);
                for(int y=0;y<16;y++)for(int x=0;x<8;x++)baseMap[(top+y)*640+left+8*i+x]=(byte)(((bank[at+y/2]>>(7-x))&1)==0?7:0);
            }
        }
        private IEnumerator Run()
        {
            Check(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2JohnHandoff")<0 && Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2JohnCity")<0,"Conflicting validation modes");
            root=Path.Combine(Application.streamingAssetsPath,"OriginalCity");
            yield return null;
            var front=FindObjectOfType<SeaPrototype>();Check(front!=null && front.enabled,"Frontend missing");
            Call(front,"ChangeFrontIndex",1);Call(front,"ActivateFront");
            Call(front,"ActivateFront");Call(front,"ActivateFront");Call(front,"ActivateFront");
            Check(FindObjectOfType<OriginalJohnCityPlayer>()==null,"City entered before name review");
            Call(front,"ReviewManualName");Call(front,"ResolveManualName",true);
            city=FindObjectOfType<OriginalJohnCityPlayer>();
            Check(city!=null && object.ReferenceEquals(city.Selection,front.PendingNewGame),"Normal confirmation identity lost");
            city.AutomaticWalkingInput=false; // Deterministic replay submits explicit polls; wall-clock idle is tested below.
            Check(city.Selection.GivenName=="约翰" && city.Selection.Surname=="法雷尔","Use source-supported default names, no OS-font exclusions");
            Call(front,"ResolveManualName",true);Check(FindObjectsOfType<OriginalJohnCityPlayer>().Length==1,"Duplicate city");
            yield return null;yield return new WaitForEndOfFrame();
            Check(city.IsReady && !front.enabled && Screen.width==640 && Screen.height==480,"City ownership/dimensions");
            Check(city.Selection.InitializationState==NewGameInitializationState.Uninitialized,"Incomplete world falsely initialized");
            cityBank=Bank("john-start-city.bytes");baseMap=new byte[307200];Array.Copy(cityBank,8,baseMap,0,baseMap.Length);PaintOracleClock(24);
            oracle=new JohnCityWalking(Bank("john-city-walking.bytes"));oracle.LoadDirectionalSprites(Bank("john-directional-sprites.bytes"));people=new JohnCityPeople(Bank("john-city-npcs.bytes"));oracle.PaintPeople=people.Paint;
            randomOracle=JohnRandomTimeline.AtExplicitEntry(city.InitializationEntryRandom);
            var initialState=new JohnSlot7Event(Bank("john-slot7-event.bytes")).State();
            // Independent literal John fixture for newly recovered 6444/6AA9 writes.
            // Do NOT call the production entry helper to produce its own expectation.
            Check(initialState[0x12b5]==0 && initialState[0x12e2]==0 && initialState[0x2e9c]==0,"John initial actor/fleet/port fixture");
            byte[] dailyBank=Bank("john-port-daily-inputs.bytes");
            initialState[0xbd7e]=dailyBank[12292];initialState[0xbd7f]=dailyBank[12293];
            initialState[0xc2ce]=0xb6;initialState[0xc2cf]=0x12;
            initialState[0xc2d4]=0x76;initialState[0xc2d5]=0x2e;
            initialState[0x2e9f]|=1;initialState[0xcae]=0;initialState[0x5f69]|=0x50;
            int initDraws=JohnNewGameRandomization.Apply(initialState,randomOracle);
            // 697A copies saved clock;869F publishes initial city detail pointer.
            for(int i=0;i<4;i++)initialState[0x532+i]=initialState[0xcaa+i];
            initialState[0xc2dc]=0x80;initialState[0xc2dd]=0x6a;
            // City-ready now includes the first B41A weather and B332 endpoint.
            // Independent raw450-cell/ordered2-3-5 oracle; do not skip shared draws.
            int actor=initialState[0xc2d4]|initialState[0xc2d5]<<8;
            int wx=unchecked((short)(initialState[actor]|initialState[actor+1]<<8)),wy=unchecked((short)(initialState[actor+2]|initialState[actor+3]<<8));
            int cell=(wy/24/3)*30+wx/24/3;Check(cell>=0&&cell<450,"Initial weather cell");
            int wind=dailyBank[12310+cell],expectedWind;
            if((initialState[0xcb3]&15)!=0)expectedWind=(initialState[0xcb1]&63)|(wind&192);
            else{int low=Math.Min((wind&7)+randomOracle.Next(2),7),turn=randomOracle.Next(3)-1,quarter=randomOracle.Next(5)/4;expectedWind=(((wind&248)+turn*quarter*8)&56)+low;}
            initialState[0xcb1]=(byte)expectedWind;initialState[0xcb2]=dailyBank[12760+cell];initialState[0xcb3]&=240;
            byte[] paletteBank=Bank("john-port-palettes.bytes");initialState[0xc2d6]=0;
            for(int i=0;i<48;i++){initialState[0x8c36+i]=paletteBank[112+i];initialState[0xbcd6+i]=paletteBank[112+i];}
            Check(initialState[0xa4aa]==0&&initialState[0x535]==24,"Initial B332 entry");initialState[0xa4aa]=1;
            Check(initDraws==city.InitializationDraws && randomOracle.State==city.CurrentRandomState,"Same owner init handoff");
            var actualInitial=city.InitialBusinessState;for(int i=0;i<65536;i++)Check(actualInitial[i]==initialState[i],"Original random initialization byte"+i);
            expectedPalette=new byte[48];int[] channelOrder={1,2,0};
            for(int i=0;i<16;i++)for(int ch=0;ch<3;ch++)expectedPalette[3*i+ch]=(byte)((initialState[0xbcd6+3*i+channelOrder[ch]]*4*255+31)/63);
            byte[] initial=oracle.Render(baseMap);CaptureTexture(initial,"initial-texture");
            result.initialScreenDifferences=CaptureScreen(initial,"initial-screen");

            // First genuine source entrance: derive the independent DS fixture from
            // the public script and literal John seed writes, never from the live visit.
            expectedDS=(byte[])initialState.Clone();
            var initialPublic=new JohnFirstTradeEvent(Bank("john-first-trade-event.bytes"),expectedDS);initialPublic.ExecutePublic();expectedDS=initialPublic.State();
            int initialCounter=((expectedDS[0xcba]|expectedDS[0xcbb]<<8)+1)&65535;expectedDS[0xcba]=(byte)initialCounter;expectedDS[0xcbb]=(byte)(initialCounter>>8);
            expectedDS[0x535]=24;expectedDS[0xde6]=expectedDS[0xde7]=0;
            uint initialSeed=unchecked((uint)((expectedDS[0x532]*(long)expectedDS[0x533]*((short)(expectedDS[0x12dc]|expectedDS[0x12dd]<<8)+(long)expectedDS[0x12da])+expectedDS[0x534]+24)*256L));
            for(int i=0;i<4;i++)expectedDS[0xb890+i]=(byte)(initialSeed>>(8*i));
            expectedDS[0xd5c]=1;expectedDS[0xd5d]=0;expectedDS[0xb876]=1;expectedDS[0xb87a]=0xc7;
            rawDailyInputs=dailyBank;persistentStepFleet=new JohnPortDailyInputs(rawDailyInputs);
            int initialSequence=city.FacilityActivitySequence,initialCompleted=city.CompletedFacilityActivities;
            WalkTo(54,35);Step(0,-1);Check(oracle.Facility==1&&city.StoryOpen&&city.StoryMessage==0x38,"Initial slot1 actual38 entry");oracle.MoveBelowFacility(1);
            Check(city.PendingFacilityActivityDuration==lastEntryDraw+2&&city.FacilityActivitySequence==initialSequence+1,"Initial slot1 retained entry draw+2");
            var initialScreen=new JohnTradeScreen(Bank("john-trade-screen.bytes"),Bank("john-dialogue-ui.bytes"));byte[] initialCanvas=oracle.Render(baseMap);initialScreen.DrawFacility(initialCanvas);
            var initialWindow=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));byte[] entranceBank=Bank("john-facility-entrances.bytes");var initialMessages=ReadFacilityMessages(entranceBank);initialWindow.LoadFacilityEntrance(entranceBank,1);initialWindow.DrawPicture(initialCanvas);
            int[] initialSlots={1,1,1,2,1,2,1},initialFaces={97,98,97,0,97,0,98};
            for(int page=0;page<7;page++)
            {
                int id=0x38+page;Check(city.StoryOpen&&city.StoryMessage==id,"Initial slot1 pages38..3E");CheckState(expectedDS,"initial slot1 page"+id.ToString("x2"));
                Check(!city.AdvanceStory(0)&&!city.TryCityStep(0,1),"Initial slot1 NUL rejected/modal guard; Space adapter is supported");
                if(id==0x3c)initialWindow.Finish(initialCanvas); // source C4 occurs before 3C
                initialWindow.Print(initialCanvas,initialSlots[page],initialFaces[page],initialMessages[id],"约翰","法雷尔");
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(initialCanvas,"initial-slot1-"+id.ToString("x2")+"-texture");
                Check(city.AdvanceStory(page%2==0?13:27),"Initial slot1 C7");
            }
            expectedDS[0xcd6]|=0x10;expectedDS[0xd5c]=expectedDS[0xd5d]=0;expectedDS[0xb87a]=0xf2;
            Check(city.PortActivityReturning&&!city.StoryOpen&&city.CompletedFacilityActivities==initialCompleted,"Initial slot1 enters common return");
            Check(city.ActivityCityRedraws==2&&city.ActivityFirstRedrawTick==24&&city.ActivitySecondRedrawTick==24+lastEntryDraw+2,"Initial slot1 two B303 boundaries");
            var returnOracle=randomOracle;int returnTo=24+lastEntryDraw+2;
            for(int cursor=24;cursor<returnTo;cursor++){expectedDS[0xc2ea]=(byte)cursor;expectedDS=persistentStepFleet.StepFleet(expectedDS,returnOracle.Next);}expectedDS[0x535]=(byte)returnTo;
            int initialFleet=expectedDS[0xc2d4]|expectedDS[0xc2d5]<<8,iwx=unchecked((short)(expectedDS[initialFleet]|expectedDS[initialFleet+1]<<8)),iwy=unchecked((short)(expectedDS[initialFleet+2]|expectedDS[initialFleet+3]<<8)),initialCell=(iwy/24/3)*30+iwx/24/3,initialWind=rawDailyInputs[12310+initialCell];
            if((expectedDS[0xcb3]&15)!=0)expectedDS[0xcb1]=(byte)((expectedDS[0xcb1]&63)|(initialWind&192));else{int low=Math.Min((initialWind&7)+returnOracle.Next(2),7),turn=returnOracle.Next(3)-1,quarter=returnOracle.Next(5)/4;expectedDS[0xcb1]=(byte)((((initialWind&248)+turn*quarter*8)&56)+low);}expectedDS[0xcb2]=rawDailyInputs[12760+initialCell];expectedDS[0xcb3]&=240;
            byte[] initialGoal=new byte[48];Array.Copy(paletteBank,16+48*paletteBank[8+returnTo/12],initialGoal,0,48);
            bool initialPaletteChanged=false;for(int i=0;i<48;i++){initialPaletteChanged|=expectedDS[0xbcd6+i]!=initialGoal[i];expectedDS[0x8c36+i]=initialGoal[i];expectedDS[0xbcd6+i]=initialGoal[i];}expectedDS[0xa4aa]=(byte)(initialPaletteChanged?1:0);
            int returnPolls=0;while(city.PortActivityReturning){Check(++returnPolls<600&&city.PortActivityBlocker==null,"Initial slot1 common return blocker "+city.PortActivityBlocker);CheckReturnInputExcluded();yield return null;}CheckReturnInputExcluded();
            Check(city.CompletedFacilityActivities==initialSequence+1&&city.DailyFleetCursor==returnTo&&city.CityTime==returnTo,"Initial slot1 persistent cursor/time");
            CheckState(expectedDS,"Initial commonreturn fullDS including palette/A4AA");
            Check(city.CurrentRandomState==returnOracle.State&&city.DailyCyclePhase==JohnPortDayCycle.Phase.Activity,"Initial commonreturn exact RNG/phase");oracleTime=(byte)returnTo;
            PaintOracleClock(oracleTime);for(int i=0;i<16;i++)for(int ch=0;ch<3;ch++)expectedPalette[3*i+ch]=(byte)((expectedDS[0xbcd6+3*i+channelOrder[ch]]*4*255+31)/63);
            oracle.FaceAfterFacilityReturn();oracle.FaceAfterFacilityReturn();yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"initial-slot1-return-texture");
            Debug.Log("PASS JOHN_INITIAL_SLOT1_PLAYER actual7pages38..3E/C4before3C/faces97,98,97,0,97,0,98/finalCD6OR10-D5Czero-B87AF2/twoB303/persistentfleet-weather-palette/full65536DS-exactRNG-cursor-time");
            // Real source walking and real slot7 execution; never inject completed state or teleport.
            WalkTo(69,50);int slot7Start=oracleTime,slot7Completed=city.CompletedFacilityActivities;
            var slot7Public=new JohnFirstTradeEvent(Bank("john-first-trade-event.bytes"),expectedDS);slot7Public.ExecutePublic();expectedDS=slot7Public.State();expectedDS[0x12e2]=expectedDS[0x12e3]=0;
            Step(0,-1);Check(oracle.Facility==7 && city.StoryMessage==0x16,"Slot7 entry");oracle.MoveBelowFacility(7);
            for(int id=0x16;id<=0x36;id++)
            {
                Check(city.StoryOpen && city.StoryMessage==id && !city.Slot7Complete,"Slot7 33-page order");
                Check(!city.AdvanceStory(32) && !city.TryCityStep(0,1),"Slot7 modal guard");
                yield return null;yield return new WaitForEndOfFrame();Check(city.AdvanceStory(13),"Slot7 C7");
            }
            Check(city.Slot7Complete && !city.StoryOpen,"Slot7 unfinished");
            // Literal source F9(5,5), FB45 and flag0 writes; no live-state seed.
            Array.Copy(new byte[]{0,0,27,27,90,75,0,0,32},0,expectedDS,0x2ea1,9);for(int i=0;i<8;i++)expectedDS[0x52d4+i]=0;expectedDS[0x52dc]=0x19;expectedDS[0x52dd]=0x32;for(int i=10;i<=21;i++)expectedDS[0x52d4+i]=0;for(int i=22;i<=26;i++)expectedDS[0x52d4+i]=255;expectedDS[0x52ef]=0x80;
            byte[] ship07={5,0x52,10,30,0,80,0};Array.Copy(ship07,0,expectedDS,0x58a1,7);expectedDS[0x6aa3]=0;expectedDS[0x2e1b]=0x45;expectedDS[0x205c]=expectedDS[0x12e2];expectedDS[0x205d]=expectedDS[0x12e3];expectedDS[0x205e]=6;expectedDS[0xcd6]|=1;
            var slot7Return=AwaitExpectedReturn(slot7Start,lastEntryDraw+2,slot7Completed,"Slot7");while(slot7Return.MoveNext())yield return slot7Return.Current;
            byte[] post07=(byte[])expectedDS.Clone();Check(post07[0xcd6]==0x11 && post07[0x2ea9]==32 && post07[0x2e1b]==69 && post07[0x205e]==6,"Slot7 preserves initialbit4 prerequisites");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"slot7-return-texture");

            WalkTo(54,35);byte[] before=(byte[])expectedDS.Clone();
            for(int i=0;i<65536;i++)Check(before[i]==post07[i],"Walking changed post07 business "+i);
            Step(0,-1);Check(oracle.Facility==1 && city.StoryMessage==0x40,"Event09 source entry54,34");oracle.MoveBelowFacility(1);
            byte[] expected=oracle.Render(baseMap);
            var facility=new JohnTradeScreen(Bank("john-trade-screen.bytes"),Bank("john-dialogue-ui.bytes"));facility.DrawFacility(expected);
            var window=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));
            var withoutC4=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));
            byte[] eventBank=Bank("john-slot1-event09.bytes");window.LoadEvent09(eventBank);withoutC4.LoadEvent09(eventBank);window.DrawPicture(expected);
            byte[] negative=(byte[])expected.Clone();var messages=ReadMessages(eventBank);
            for(int page=0;page<23;page++)
            {
                int id=0x40+page;Check(city.StoryMessage==id && city.StoryOpen && !city.Event09Complete,"Event09 23-page order");
                byte[] state=ExpectedState(before,id,false);CheckState(state,"page"+id.ToString("x2"));
                if(id==0x4e){PaintOracleMoney(expected,1000);PaintOracleMoney(negative,1000);PaintOracleMoney(baseMap,1000);} // E6/5785 refresh on the4D ACK, same C4 negative fixture
                Check(city.Money==(id>=0x4e?1000u:0u),"Money must change only after4D");
                Check(!city.AdvanceStory(32) && !city.TryCityStep(0,1),"Event09 modal guard");
                // The fixed source sequence drives this oracle, not live event09 pc/slot/window state.
                if(id==0x53)window.Finish(expected);
                window.Print(expected,Slots[page],Faces[page],messages[id],"约翰","法雷尔");
                withoutC4.Print(negative,Slots[page],Faces[page],messages[id],"约翰","法雷尔");
                yield return null;yield return new WaitForEndOfFrame();
                CaptureTexture(expected,"event09-"+id.ToString("x2")+"-texture");result.pages++;
                if(id==0x53)
                {
                    result.c4NegativePixels=Differences(negative,expected);Check(result.c4NegativePixels>0,"C4 negative control is insensitive");
                    Check(TextureDifferences(negative)>0,"Missing-C4 pixels unexpectedly match actual texture");
                    SaveIndices(negative,"event09-53-without-c4-expected.png");
                    Debug.Log("JOHN_EVENT09_C4 before53 negative-control mismatch="+result.c4NegativePixels);
                }
                Check(city.AdvanceStory(page%2==0?27:13),"Event09 C7 refused");
            }
            Check(city.Event09Complete && !city.StoryOpen && city.PlayerX==54 && city.PlayerY==35 && !city.AdvanceStory(13),"Event09 return/extra C7");
            expectedDS=ExpectedState(before,0x56,true); // Final ACK has already published B390; compare fullDS at completed return below, not obsolete instant child endpoint.
            var event09Return=AwaitExpectedReturn(oracleTime,lastEntryDraw+2,city.CompletedFacilityActivities,"Event09");while(event09Return.MoveNext())yield return event09Return.Current;
            var live=(JohnCityWalking)typeof(OriginalJohnCityPlayer).GetField("walking",Private).GetValue(city);
            Check(live.ViewX==oracle.ViewX && live.ViewY==oracle.ViewY,"Entry source scroll not retained");
            yield return null;yield return new WaitForEndOfFrame();
            byte[] restored=oracle.RenderFacilityReturn(baseMap);CaptureTexture(restored,"event09-return-texture");
            result.returnScreenDifferences=CaptureScreen(restored,"event09-return-screen");
            result.screenPassed=result.initialScreenDifferences==0 && result.returnScreenDifferences==0;
            result.screenStatus=result.screenPassed?"PASS":"FAIL";
            Debug.Log((result.screenPassed?"PASS":"FAIL")+" JOHN_EVENT09_SCREEN strict307200RGB/no exclusions initial="+result.initialScreenDifferences+" return="+result.returnScreenDifferences+"; separate from texture result; existing handoff GPU gate unchanged");
            // Re-enter the actual slot1 after event09, before following the next
            // story location. Previously this silently returned PENDING.
            if(Stage21Only)
            {
            int reminderStart=oracleTime,reminderCompleted=city.CompletedFacilityActivities;
            byte[] reminderBefore=(byte[])expectedDS.Clone();
            Step(0,-1);oracle.MoveBelowFacility(1);
            var publicReminder=new JohnFirstTradeEvent(Bank("john-first-trade-event.bytes"),reminderBefore);publicReminder.ExecutePublic();
            byte[] reminderState=publicReminder.State();int reminderY=(reminderState[0xcba]|reminderState[0xcbb]<<8)+1;
            reminderState[0xcba]=(byte)reminderY;reminderState[0xcbb]=(byte)(reminderY>>8);reminderState[0x535]=oracleTime;
            reminderState[0xde6]=1;reminderState[0xde7]=0;reminderState[0xd5c]=1;reminderState[0xd5d]=0;
            Check(city.StoryOpen&&city.StoryMessage==0x3f&&!city.Event10Complete,"stage21 must show genuine3F, not silent pending");CheckState(reminderState,"MSG3F actual public and0C3F writes");
            Check(city.CurrentRandomState==randomOracle.State&&!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.AdvanceStory(0),"MSG3F modal/no invented polls");
            byte[] reminderCanvas=oracle.Render(baseMap);facility.DrawFacility(reminderCanvas);
            var reminderWindow=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));reminderWindow.LoadEvent09(Bank("john-slot1-event09.bytes"));
            byte[] reminderRaw=reminderWindow.LoadEntranceMessage3F(Bank("john-entrance-messages.bytes"));reminderWindow.DrawPicture(reminderCanvas);reminderWindow.Print(reminderCanvas,1,98,reminderRaw,"约翰","法雷尔");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(reminderCanvas,"slot1-stage21-3f-texture");
            Check(city.AdvanceStory(32)&&!city.StoryOpen&&!city.AdvanceStory(32)&&city.PlayerX==54&&city.PlayerY==35,"3F singleSpace starts retained commonreturn/same career/no duplicate");
            expectedDS=reminderState;var reminderReturn=AwaitExpectedReturn(reminderStart,lastEntryDraw+2,reminderCompleted,"MSG3F reminder");while(reminderReturn.MoveNext())yield return reminderReturn.Current;
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"slot1-stage21-3f-return-texture");
            Debug.Log("PASS JOHN_SLOT1_STAGE21_PLAYER realwalk/MSG3F/GRAPH7/portrait98/Space-single-return/65536DS-public+V63/retainedduration-twoB303/continuous-independentDS-RNG/no-state-reset/two307200CPU-GPUframes; subsequent event10-owner inherits completed commonreturn");
            }
            byte[] post09=(byte[])expectedDS.Clone();int event10Start=oracleTime,event10Completed=city.CompletedFacilityActivities;WalkTo(69,50);Step(0,-1);Check(oracle.Facility==7 && city.StoryMessage==1,"Event10 entry after3F reminder");oracle.MoveBelowFacility(7);
            byte[] canvas=oracle.Render(baseMap);facility.DrawFacility(canvas);
            var w10=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));byte[] b10=Bank("john-event10.bytes");w10.LoadEvent10(b10);w10.DrawPicture(canvas);
            var m10=new Dictionary<int,byte[]>();using(var r=new BinaryReader(new MemoryStream(b10,false))){r.ReadBytes(8);r.ReadBytes(r.ReadUInt16());r.ReadBytes(5120);for(int i=0;i<17;i++){int id=r.ReadUInt16();m10[id]=r.ReadBytes(r.ReadUInt16());}}
            int[] slots10={1,2,2,2,1,2,2,1,2,2,2,1,1,1,1,1,1};int[] faces10={19,0,31,31,19,31,31,19,31,31,31,19,19,19,19,19,19};
            var state10=(byte[])post09.Clone();state10[0xd5c]=state10[0xd5d]=0;state10[0xce0]=oracleTime;state10[0xce1]=0;
            for(int id=1;id<=17;id++)
            {
                Check(city.StoryOpen && city.StoryMessage==id && !city.Event10Complete,"Event10 page order");CheckState(state10,"event10page"+id);
                Check(!city.AdvanceStory(32)&&!city.TryCityStep(0,1),"Event10 modal");w10.Print(canvas,slots10[id-1],faces10[id-1],m10[id],"约翰","法雷尔");
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(canvas,"event10-"+id.ToString("x2")+"-texture");Check(city.AdvanceStory(id%2==0?13:27),"Event10 C7");
            }
            state10[0xcde]=0x57;state10[0xcdf]=0x2e;state10[0x2e57]=52;state10[0xcd6]|=2;expectedDS=state10;
            var event10Return=AwaitExpectedReturn(event10Start,lastEntryDraw+2,event10Completed,"Event10");while(event10Return.MoveNext())yield return event10Return.Current;state10=(byte[])expectedDS.Clone();
            Check(city.Event10Complete&&!city.StoryOpen&&city.PlayerX==69&&city.PlayerY==50,"Event10 return");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"event10-return-texture");
            Debug.Log("PASS JOHN_EVENT10_TEXTURE17pages/18frames/full307200CPU+GPU/each65536businessstate/D5Cclear/V1retainedtime/V0=2E57/byte34/flag33-preservebit4/ship20/money1000/return69,50;screen gate remains separate");
            byte[] b11=Bank("john-event11.bytes");var texts11=new Dictionary<int,byte[]>();using(var r=new BinaryReader(new MemoryStream(b11,false))){r.ReadBytes(8+15232);for(int i=0;i<8;i++){int id=r.ReadUInt16();texts11[id]=r.ReadBytes(r.ReadUInt16());}}
            int promptStart=oracleTime,promptCompleted=city.CompletedFacilityActivities;
            Step(0,-1);oracle.MoveBelowFacility(7);Check(city.StoryMessage==0x13,"Post10 slot7 prompt entry");
            var promptCanvas=oracle.Render(baseMap);facility.DrawFacility(promptCanvas);var wp=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));wp.LoadRevisit(Bank("john-slot7-revisit.bytes"));wp.LoadEvent11(b11,false);wp.DrawPicture(promptCanvas);
            for(int id=0x13;id<=0x15;id++){Check(city.StoryMessage==id,"Three prompt order");CheckState(state10,"prompt unchanged");wp.Print(promptCanvas,id==0x14?2:1,id==0x14?0:6,texts11[id],"约翰","法雷尔");yield return null;yield return new WaitForEndOfFrame();CaptureTexture(promptCanvas,"event11-prompt-"+id.ToString("x2"));Check(city.AdvanceStory(27),"Prompt C7");}
            Check(!city.StoryOpen,"Three prompts not ended");expectedDS=(byte[])state10.Clone();
            var promptReturn=AwaitExpectedReturn(promptStart,lastEntryDraw+2,promptCompleted,"Event11 prompts");while(promptReturn.MoveNext())yield return promptReturn.Current;state10=(byte[])expectedDS.Clone();
            int shipStart=oracleTime,shipCompleted=city.CompletedFacilityActivities;
            WalkTo(79,65);Step(0,-1);Check(oracle.Facility==2 && city.StoryMessage==0x80,"Slot2 exact entry");oracle.MoveBelowFacility(2);
            var shipCanvas=oracle.Render(baseMap);facility.DrawFacility(shipCanvas);var ws=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));ws.LoadEvent11(b11,true);ws.DrawPicture(shipCanvas);
            for(int id=0x80;id<=0x83;id++){Check(city.StoryMessage==id,"Four ship pages order");CheckState(state10,"beforeFA");Check(!city.AdvanceStory(32)&&!city.TryCityStep(0,1),"Ship story modal");ws.Print(shipCanvas,id==0x80?2:0,31,texts11[id],"约翰","法雷尔");yield return null;yield return new WaitForEndOfFrame();CaptureTexture(shipCanvas,"event11-"+id.ToString("x2")+"-texture");Check(city.AdvanceStory(13),"Ship C7");}
            var final11=(byte[])state10.Clone();final11[0x538]=final11[0x539]=0;final11[0x53a]=69;final11[0x53b]=0;final11[0x2ea9]=16;final11[0x52ef]=0;final11[0x12e4]=1;final11[0x6aa3]=255;Array.Copy(texts11[0x84],0,final11,0x5892,12);final11[0x589e]=0;final11[0x2e9e]=6;final11[0xcd6]|=8;expectedDS=final11;
            var shipReturn=AwaitExpectedReturn(shipStart,lastEntryDraw+2,shipCompleted,"Event11 ship");while(shipReturn.MoveNext())yield return shipReturn.Current;final11=(byte[])expectedDS.Clone();
            Check(city.Event11Complete&&!city.StoryOpen&&city.PlayerX==79&&city.PlayerY==65&&!city.AdvanceStory(13),"FA return/extra wait");yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"event11-return-texture");
            Debug.Log("PASS JOHN_EVENT11_TEXTURE threeprompt+fourC7/8frames/307200CPU+GPU/65536businessstate;FAship20to10/Johncaptain1/shipname84/fleet6/flag3B-preservebit4/return79,65;no fifth page or extra wait");
            if(Stage21Only)
            {
                Check(result.textureFrames==62,"Measured initial7-page+slot7+event09+MSG3F+event10+event11 route62 fullframes");
                Debug.Log("PASS JOHN_STAGE21_CONTINUATION realcareer/MSG3F-return/event10-17waits/event11-prompts+ship/flag3B/ship10/62frames/no forced flags or RNG");
                yield break;
            }
            VerifyRealSideSlide();CheckState(final11,"side slide must not alter business");
            // Continue this same real career: source20 ordinary trade, no injected
            // ship/seed/flags/teleport. Existing52 captured frames stay unchanged.
            int tradeStart=oracleTime,tradeCompleted=city.CompletedFacilityActivities;
            WalkTo(41,60);int pollsBefore=city.TradeMenuPolls;
            Step(0,-1);Check(oracle.Facility==0 && city.TradeOpen && !city.StoryOpen,"Post11 ordinary trade must not replay A7/AB");oracle.MoveBelowFacility(0);
            var entry=new JohnTradeEntry(Bank("john-first-trade-event.bytes"),final11,oracleTime,lastEntryDraw);
            CheckState(entry.State(),"ordinary welcome/menu retained DS");
            var normalCanvas=oracle.Render(baseMap);var ordinary=new JohnTradeScreen(Bank("john-trade-screen.bytes"),Bank("john-dialogue-ui.bytes"));
            ordinary.DrawFacility(normalCanvas);ordinary.DrawWelcome0(normalCanvas,Bank("john-trade-welcome.bytes"));ordinary.OpenMenu(normalCanvas,entry.EligibleShips);
            Check(!city.TryCityStep(0,1) && !city.AdvanceStory(13),"Ordinary menu must own movement/no C7");
            Check(!city.PollTradeMenu(true,true,0),"Mouse press must not cancel");int heldPolls=city.TradeMenuPolls;
            Check(!city.PollTradeMenu(true,false,27) && city.TradeOpen && city.TradeMenuPolls==heldPolls,"Held inner must not poll/cancel");
            Check(!city.PollTradeMenu(false,false,0) && city.TradeMenuPolls==heldPolls,"Release must not create outer draw");
            // Independent source rectangle oracle, not production BeginSelection/MoveSelection.
            var plainMenu=(byte[])normalCanvas.Clone();
            for(int y=160;y<176;y++)for(int x=488;x<568;x++)normalCanvas[y*640+x]^=7;
            Check(city.TradeSelection==0,"Source MENU6 initial row0");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(normalCanvas,"normal-trade-menu-texture");
            int[] menuKeys={0x1e,0x1f,50};int[] menuRows={3,0,1};
            for(int j=0;j<menuKeys.Length;j++)
            {
                Check(city.PollTradeMenu(false,false,menuKeys[j]) && city.TradeSelection==menuRows[j],"MENU6 source row wrap");
                normalCanvas=(byte[])plainMenu.Clone();
                for(int y=160+24*menuRows[j];y<176+24*menuRows[j];y++)for(int x=488;x<568;x++)normalCanvas[y*640+x]^=7;
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(normalCanvas,"normal-trade-cursor-"+j);
                CheckState(entry.State(),"Cursor no economic writes");
            }
            var logBytes=city.TradeLogState;Check(logBytes!=null && logBytes.Length==768,"Independent new-game log owner");
            for(int i=0;i<logBytes.Length;i++)Check(logBytes[i]==255,"Source169A5 FF initialization retained before commerce");
            Check(city.PollTradeMenu(false,false,27) && !city.TradeOpen,"Ordinary Esc return");entry.Cancel(27);Check(ordinary.Cancel(normalCanvas,27),"Source menu saved rectangle closed before next facility");
            for(int i=pollsBefore;i<city.TradeMenuPolls;i++)randomOracle.Next(100);
            Check(city.CurrentRandomState==randomOracle.State,"Shared generic menu polls/no callback6269 draw");
            expectedDS=entry.State();Check(expectedDS[0x535]==tradeStart+lastEntryDraw+2,"Trade adapter sole duration publication");
            var tradeReturn=AwaitExpectedReturn(tradeStart,lastEntryDraw+2,tradeCompleted,"Trade cancel");while(tradeReturn.MoveNext())yield return tradeReturn.Current;
            Check(city.CityTime==tradeStart+lastEntryDraw+2 && city.PlayerX==41 && city.PlayerY==60,"Source duration/returnYplus1");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"normal-trade-return-texture");
            int portStart=oracleTime,portCompleted=city.CompletedFacilityActivities;
            WalkTo(54,68);Step(0,-1);Check(oracle.Facility==3 && city.StoryMessage==0x88 && !city.TradeOpen,"True port slot3 story gate");oracle.MoveBelowFacility(3);
            var pb=Bank("john-port-block.bytes");var port=new JohnPortBlock(pb,Bank("john-first-trade-event.bytes"),expectedDS,oracleTime,lastEntryDraw);
            var portCanvas=oracle.Render(baseMap);ordinary.DrawFacility(portCanvas);var pw=new JohnSlot7Window(Bank("john-dialogue-ui.bytes"),Bank("john-slot7-ui.bytes"));pw.LoadPortBlock(pb);pw.DrawPicture(portCanvas);
            for(int id=0x88;id<=0x89;id++)
            {
                Check(city.StoryOpen && city.StoryMessage==id && !city.TryCityStep(0,1) && !city.AdvanceStory(32),"Port two-page modal/source order");
                CheckState(port.State(),"port before wait");pw.Print(portCanvas,port.Slot,0,port.Raw(),"约翰","法雷尔");
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(portCanvas,"port-block-"+id.ToString("x2")+"-texture");
                Check(city.AdvanceStory(27),"Esc advances port wait, not cancel");port.CompleteWait();
            }
            expectedDS=port.State();Check(expectedDS[0x535]==portStart+port.Duration,"Port adapter sole duration publication");
            var portReturn=AwaitExpectedReturn(portStart,port.Duration,portCompleted,"Port block");while(portReturn.MoveNext())yield return portReturn.Current;
            Check(!city.StoryOpen && !city.TradeOpen && !city.AdvanceStory(13) && city.PlayerX==54 && city.PlayerY==68 && city.CityTime==portStart+port.Duration && city.CurrentRandomState==randomOracle.State,"Port return0/time/exact common RNG");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"port-block-return-texture");
            Debug.Log("PASS JOHN_PORT_BLOCK_PLAYER true slot3/GRAPH9/0088slot0/0089slot2KAO0/twoEscC7/return0/noMENU9/no sea; all65536DS/3frames307200CPU+GPU/flag2B/crew0/time="+city.CityTime);
            Debug.Log("PASS JOHN_NORMAL_TRADE_PLAYER real continuous07/09/10/11/walk; welcome0000/menu6/real eligible1/no story replay; held/release/shared polls="+(city.TradeMenuPolls-pollsBefore)+" duration="+entry.Duration+"; all65536DS/5frames307200CPU+GPU/source XOR7 cursor rows0,3,0,1/newgame log768FF; transactions NOT certified");
            int purchaseStart=oracleTime,purchaseCompleted=city.CompletedFacilityActivities;
            WalkTo(41,60);Step(0,-1);oracle.MoveBelowFacility(0);
            Check(city.TradeOpen && city.TradeSelection==0,"Real trade revisit after port retains actual state");
            var buyState=city.Slot7State;int buyPolls=city.TradeMenuPolls;
            var buyCanvas=oracle.Render(baseMap);var buyScreen=new JohnTradeScreen(Bank("john-trade-screen.bytes"),Bank("john-dialogue-ui.bytes"));
            buyScreen.DrawFacility(buyCanvas);buyScreen.DrawWelcome0(buyCanvas,Bank("john-trade-welcome.bytes"));
            Check(city.PollTradeMenu(false,false,13) && city.BuyIntroWaiting && !city.BuyGoodsPending,"MENU6 actual buy callback/02FB wait");
            randomOracle.Next(100);Check(city.TradeMenuPolls==buyPolls+1 && city.CurrentRandomState==randomOracle.State,"Only selecting menu draw100");
            buyScreen.DrawBuyIntro(buyCanvas,Bank("john-buy-intro.bytes"),0x2fb);CheckState(buyState,"Buy intro business unchanged");
            Check(!city.TryCityStep(0,1)&&!city.AdvanceStory(13)&&!city.PollTradeMenu(false,false,32)&&city.BuyIntroWaiting,"Intro modal/Space no advance");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(buyCanvas,"buy-intro-02fb-texture");
            Check(city.PollTradeMenu(false,false,27)&&!city.BuyIntroWaiting&&city.BuyGoodsPending,"Esc advances147AB, does not cancel buy");
            Check(city.CurrentRandomState==randomOracle.State&&city.TradeMenuPolls==buyPolls+1,"147AB no generic menu draw");CheckState(buyState,"Postwait no early transaction");
            byte[] unchangedLog=city.TradeLogState;for(int i=0;i<unchangedLog.Length;i++)Check(unchangedLog[i]==255,"Buy intro must not append log");
            // Readability is intentional; retain all transaction/full-canvas assertions.
            var fallback=new JohnInformationAsciiFallback(Bank("windows-information-ascii.bytes"),true);
            var renderedBuy=new JohnBuyPresentation(new JohnPostedPurchaseSnapshot(buyState,unchangedLog),Bank,fallback.Glyph,24);
            renderedBuy.Open(buyCanvas);
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(renderedBuy.Canvas,"buy-intro-wait-complete-texture");
            Debug.Log("PASS JOHN_BUY_INTRO_PLAYER real post-port walking/MENU6 buy0/02FB glyphs/Enter selection+oneNext100/Esc147AB+zeroRNG/Spaceignored/65536DS+768log unchanged/2frames307200CPU+GPU; WindowsDefault ASCII compatibility fallback explicitly authorized");
            int[] purchaseKeys={13,27,13,13,49,13};
            string[] purchaseFrames={"market","price-choice","ship-table","quantity-zero","quantity-one","committed-goods"};
            int expectedPurchasePolls=buyPolls+1;
            int[] offerKeys={13,27,27,51,55,13,13};
            string[] offerFrames={"market","price","zero","three","above-max","restart-zero","return-goods"};
            for(int j=0;j<offerKeys.Length;j++)
            {
                bool poll=renderedBuy.GenericPollRequired;
                if(poll)while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
                else Check(expectedPurchasePolls==city.TradeMenuPolls,"Offer wait/numeric no generic draw");
                Check(city.PollTradeMenu(false,false,offerKeys[j])&&renderedBuy.Key(offerKeys[j]),"Actual offer key "+j);
                if(poll){randomOracle.Next(100);expectedPurchasePolls++;}
                if(renderedBuy.Flow.Stage==JohnBuyFlowStage.HagglingPending)renderedBuy.ContinueHagglingControls();
                Check(city.BuyStage==renderedBuy.Flow.Stage&&city.CurrentRandomState==randomOracle.State,"Actual offer stage/RNG "+j);
                CheckState(buyState,"Offer allDS unchanged "+j);
                byte[] offerLog=city.TradeLogState;for(int i=0;i<768;i++)Check(offerLog[i]==unchangedLog[i],"Offer all768log unchanged");
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(renderedBuy.Canvas,"buy-offer-"+offerFrames[j]+"-texture");
            }
            Check(city.BuyStage==JohnBuyFlowStage.Goods&&city.Money==1000,"Zero offer does not cancel whole buy or spend money");
            Debug.Log("PASS JOHN_ZERO_OFFER_PLAYER realPriceEsc->MESSAGE6/direct592A/37above36restart0/0EnterreturnGoods/money1000/all65536DS+768log unchanged/7frames307200CPU+GPU/sharedRNG; zero-return coverage separate from later accepted35 purchase");
            for(int j=0;j<purchaseKeys.Length;j++)
            {
                bool poll=renderedBuy.GenericPollRequired;
                // Real Update continues empty outer polls while capture yields.
                // Account for those only in generic phases; waits/numeric must0.
                if(poll)while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
                else Check(expectedPurchasePolls==city.TradeMenuPolls,"No automatic generic poll in wait/numeric "+j);
                Check(city.PollTradeMenu(false,false,purchaseKeys[j]),"Normal purchase input consumed "+j);
                if(poll){randomOracle.Next(100);expectedPurchasePolls++;}
                Check(renderedBuy.Key(purchaseKeys[j]),"Component oracle input consumed "+j);
                if(renderedBuy.Flow.Stage==JohnBuyFlowStage.ShipTable&&!renderedBuy.GenericPollRequired)renderedBuy.ContinuePostedControls();
                Check(city.BuyStage==renderedBuy.Flow.Stage&&city.CurrentRandomState==randomOracle.State,"Purchase phase/RNG "+j);
                CheckState(renderedBuy.Flow.Snapshot.State(),"Normal purchase allDS "+j);
                byte[] actualLog=city.TradeLogState,expectedLog=renderedBuy.Flow.Snapshot.TradeLogState();
                for(int i=0;i<768;i++)Check(actualLog[i]==expectedLog[i],"Normal purchase all768log "+j);
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(renderedBuy.Canvas,"buy-"+purchaseFrames[j]+"-texture");
            }
            byte[] committed=renderedBuy.Flow.Snapshot.State(),committedLog=renderedBuy.Flow.Snapshot.TradeLogState();
            Check((committed[0x12ae]|committed[0x12af]<<8)==964&&committed[0x52ea]==11&&committed[0x52e0]==1,"ActualPlayer first purchase money964/good11/qty1");
            Check(committedLog[2]==11&&committedLog[8]==36&&committedLog[10]==1&&committedLog[16]==255,"ActualPlayer single source log");
            JohnMoneyDisplay.Draw(baseMap,964,delegate(byte ch){return fallback.Glyph(ch);});
            while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
            Check(city.PollTradeMenu(false,false,27)&&city.BuyStage==null,"Goods Esc returns MENU6 not city");randomOracle.Next(100);expectedPurchasePolls++;renderedBuy.Key(27);
            buyCanvas=renderedBuy.Canvas;buyScreen.OpenMenu(buyCanvas,1);buyScreen.BeginSelection(buyCanvas);
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(buyCanvas,"buy-return-menu-texture");
            while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
            Check(city.PollTradeMenu(false,false,27)&&!city.TradeOpen,"MENU6 Esc returns city after purchase");randomOracle.Next(100);
            expectedDS=committed;
            var purchaseReturn=AwaitExpectedReturn(purchaseStart,lastEntryDraw+2,purchaseCompleted,"Purchase");while(purchaseReturn.MoveNext())yield return purchaseReturn.Current;
            Check(city.CurrentRandomState==randomOracle.State,"All purchase source and commonreturn draws");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"buy-return-city-texture");
            Debug.Log("PASS JOHN_NORMAL_PURCHASE_PLAYER realcareer->goods->market->priceYes->TABLE->MESSAGE9/directquantity1Enter->money964/cargo11qty1/single768log->MENU6->city; all65536DS+768log/8newframes307200CPU+GPU/sharedRNG; WindowsDefault ASCII fallback NOT originalROM");
            // Leave and genuinely reenter the facility; journal must not resetFF.
            int revisitStart=oracleTime,revisitCompleted=city.CompletedFacilityActivities;Step(0,-1);oracle.MoveBelowFacility(0);
            Check(city.TradeOpen&&city.Money==964,"Actual facility revisit retains committed money");
            buyState=city.Slot7State;buyCanvas=oracle.Render(baseMap);
            buyScreen=new JohnTradeScreen(Bank("john-trade-screen.bytes"),Bank("john-dialogue-ui.bytes"));buyScreen.DrawFacility(buyCanvas);buyScreen.DrawWelcome0(buyCanvas,Bank("john-trade-welcome.bytes"));
            JohnMoneyDisplay.Draw(buyCanvas,964,delegate(byte ch){return fallback.Glyph(ch);});
            Check(city.PollTradeMenu(false,false,13),"Revisited buy callback");randomOracle.Next(100);
            buyScreen.DrawBuyIntro(buyCanvas,Bank("john-buy-intro.bytes"),0x2fb);Check(city.PollTradeMenu(false,false,27),"Revisited intro147AB");
            renderedBuy=new JohnBuyPresentation(new JohnPostedPurchaseSnapshot(buyState,committedLog),Bank,fallback.Glyph,24);renderedBuy.Open(buyCanvas);expectedPurchasePolls=city.TradeMenuPolls;
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(renderedBuy.Canvas,"buy-revisit-goods-texture");
            foreach(int direction in new[]{31,31,31,31,28})
            {
                while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
                Check(city.PollTradeMenu(false,false,direction)&&renderedBuy.Key(direction),"Revisited real local16 selection");randomOracle.Next(100);expectedPurchasePolls++;
            }
            for(int j=0;j<purchaseKeys.Length;j++)
            {
                bool poll=renderedBuy.GenericPollRequired;
                if(poll)while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
                else Check(expectedPurchasePolls==city.TradeMenuPolls,"Revisit wait/numeric zero generic polls");
                Check(city.PollTradeMenu(false,false,purchaseKeys[j])&&renderedBuy.Key(purchaseKeys[j]),"Revisited local purchase input");
                if(poll){randomOracle.Next(100);expectedPurchasePolls++;}
                if(renderedBuy.Flow.Stage==JohnBuyFlowStage.ShipTable&&!renderedBuy.GenericPollRequired)renderedBuy.ContinuePostedControls();
                Check(city.BuyStage==renderedBuy.Flow.Stage&&city.CurrentRandomState==randomOracle.State,"Revisit stage/RNG");
                CheckState(renderedBuy.Flow.Snapshot.State(),"Revisit allDS");
                byte[] actualLog=city.TradeLogState,expectedLog=renderedBuy.Flow.Snapshot.TradeLogState();for(int i=0;i<768;i++)Check(actualLog[i]==expectedLog[i],"Revisit all768log");
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(renderedBuy.Canvas,"buy-revisit-"+purchaseFrames[j]+"-texture");
            }
            committed=city.Slot7State;committedLog=city.TradeLogState;
            Check(city.Money==919&&committed[0x52ea]==11&&committed[0x52eb]==16&&committed[0x52e0]==1&&committed[0x52e2]==1,"Second real purchase retained both cargo and money919");
            Check(committedLog[2]==11&&committedLog[8]==36&&committedLog[18]==16&&committedLog[24]==45&&committedLog[32]==255,"Second real purchase retained old log and appended exactly one");
            Debug.Log("PASS JOHN_PURCHASE_REVISIT_PLAYER actualfacilityleave/reentry/noFFreset/local16qty1/money919/bothcargo11+16/twologs/allDS+log/7newframes307200CPU+GPU/sharedphaseRNG; WindowsDefault ASCII compatibility only");
            // A third, genuinely negotiated purchase in the SAME career. Neither
            // money nor rank/flags are patched: original rank determines admission.
            var portMessages=new JohnPortMessages(Bank("john-port-messages.bytes"));
            renderedBuy.EnablePortMessages(id=>portMessages.Format(id),portMessages.Glyph);
            renderedBuy.EnableSimpleHaggling();
            Check(renderedBuy.Flow.Selection==0,"Source goods reentry resets selection0 after purchase");
            int[] bargainKeys={13,27,27,51,53,13,13,13,49,13};
            string[] bargainFrames={"market","price","offer-zero","offer-three","offer35","accepted0a","table","quantity-zero","quantity-one","committed"};
            for(int j=0;j<bargainKeys.Length;j++)
            {
                bool poll=renderedBuy.GenericPollRequired;
                if(poll)while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
                else Check(expectedPurchasePolls==city.TradeMenuPolls,"Negotiation wait/numeric consumes no generic polls");
                Check(city.PollTradeMenu(false,false,bargainKeys[j])&&renderedBuy.Key(bargainKeys[j]),"Actual negotiated input "+j);
                if(poll){randomOracle.Next(100);expectedPurchasePolls++;}
                if(renderedBuy.Flow.Stage==JohnBuyFlowStage.HagglingPending)renderedBuy.ContinueHagglingControls();
                if(renderedBuy.Flow.Stage==JohnBuyFlowStage.ShipTable&&!renderedBuy.GenericPollRequired)renderedBuy.ContinuePostedControls();
                Check(city.BuyStage==renderedBuy.Flow.Stage&&city.CurrentRandomState==randomOracle.State,"Negotiation stage/sharedRNG "+j);
                CheckState(renderedBuy.Flow.Snapshot.State(),"Negotiation allDS "+j);
                byte[] actualLog=city.TradeLogState,expectedLog=renderedBuy.Flow.Snapshot.TradeLogState();
                for(int i=0;i<768;i++)Check(actualLog[i]==expectedLog[i],"Negotiation all768log "+j);
                if(j<9)Check(city.Money==919,"Agreed price MUST NOT spend before quantity");
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(renderedBuy.Canvas,"buy-negotiated-"+bargainFrames[j]+"-texture");
            }
            committed=city.Slot7State;committedLog=city.TradeLogState;
            Check(city.Money==884&&committed[0x52e0]==2&&committed[0x52e2]==1,"Third negotiated money884/cargo11qty2/local16qty1");
            Check(committedLog[8]==36&&committedLog[24]==45&&committedLog[34]==11&&committedLog[40]==35&&committedLog[42]==1&&committedLog[48]==255,"Actual negotiated price35 third log only");
            Debug.Log("PASS JOHN_NEGOTIATED_PURCHASE_PLAYER realcareer/PriceEsc->MSG6/offer35->MSG0A(wait)->MSG96(noYesNo)->TABLE->qty1/money919to884/cargo11qty2+local16qty1/thirdlogprice35;10frames307200CPU+GPU/all65536DS+768log/sharedRNG/no economic publication before quantity; low counter intervention NOT certified");
            uint modalRandom=city.CurrentRandomState;
            Check(!city.TryCityIdleStep()&&city.CurrentRandomState==modalRandom,"Modal idle must not consume RNG");
            while(expectedPurchasePolls<city.TradeMenuPolls){randomOracle.Next(100);expectedPurchasePolls++;}
            Check(city.PollTradeMenu(false,false,27)&&city.PollTradeMenu(false,false,27)&&!city.TradeOpen,"Idle test leaves goods then menu normally");randomOracle.Next(100);randomOracle.Next(100);expectedPurchasePolls+=2;
            expectedDS=renderedBuy.Flow.Snapshot.State();PaintOracleMoney(baseMap,884);
            var revisitReturn=AwaitExpectedReturn(revisitStart,lastEntryDraw+2,revisitCompleted,"Revisit negotiated purchase");while(revisitReturn.MoveNext())yield return revisitReturn.Current;
            Debug.Log("PASS JOHN_INFORMATION_CLOCK_PLAYER initial24/trade-return/port-return/purchase-return/current-time="+city.CityTime+"/independent formula+raw-bank raster/full307200CPU-GPU; WindowsDefault compatibility NOT ROM; not full player-port info");
            // Last two purchases updated the persistent city money underlay from964 to884.
            JohnMoneyDisplay.Draw(baseMap,884,delegate(byte ch){return fallback.Glyph(ch);});
            var idleRandom=randomOracle;
            int idleX=city.PlayerX,idleY=city.PlayerY,changed=0;
            int[] oldNpcX=new int[8],oldNpcY=new int[8];for(int i=0;i<8;i++){oldNpcX[i]=people.X(i);oldNpcY[i]=people.Y(i);}
            for(int i=0;i<32;i++)
            {
                Check(city.TryCityIdleStep(),"Source idle poll admission");
                people.AdvanceActive(city.CityTime,oracle.ViewX,oracle.ViewY,oracle.X,oracle.Y,idleRandom.Next,oracle.TerrainAllows);
                Check(city.PlayerX==idleX&&city.PlayerY==idleY&&city.CurrentRandomState==idleRandom.State,"Idle no player movement/shared RNG");
                Check(TextureDifferences(oracle.Render(baseMap))==0,"Idle fullCPU307200/source mask/unchanged facing");
            }
            for(int i=0;i<8;i++)if(people.X(i)!=oldNpcX[i]||people.Y(i)!=oldNpcY[i])changed++;
            Check(changed>0,"Idle must actually move NPCs");
            int beforeIdle=city.IdleCityPolls;city.AutomaticWalkingInput=true;
            yield return new WaitForSecondsRealtime(0.34f);
            city.AutomaticWalkingInput=false;int timedIdle=city.IdleCityPolls-beforeIdle;
            Check(timedIdle>0,"Normal Update must issue idle polls without a held key");
            for(int i=0;i<timedIdle;i++)people.AdvanceActive(city.CityTime,oracle.ViewX,oracle.ViewY,oracle.X,oracle.Y,idleRandom.Next,oracle.TerrainAllows);
            Check(city.PlayerX==idleX&&city.PlayerY==idleY&&city.CurrentRandomState==idleRandom.State,"Timed idle same ordered source owner/no player drift");
            Check(TextureDifferences(oracle.Render(baseMap))==0,"Timed idle CPU exact/source NPC positions");
            Debug.Log("PASS JOHN_IDLE_PLAYER explicit32/timed="+timedIdle+"/movingNPCs="+changed+"/sharedRNG/full307200CPU/noPlayerDrift/noModalRNG/source1BAD6->6269FFFF; modern input cadence not original PIT proof");
            // Exercise natural ordinary slot1 on this same purchased career; no injected
            // flag, qualifier, ship or teleport; the independent RNG owner persists.
            Check(randomOracle.State==city.CurrentRandomState,"Continuous idle-to-ordinary RNG owner");
            int ordinaryStart=oracleTime,ordinaryCompleted=city.CompletedFacilityActivities;
            WalkTo(54,35);byte[] beforeOrdinary=(byte[])expectedDS.Clone();Step(0,-1);oracle.MoveBelowFacility(1);
            Check(city.OrdinaryOpen&&city.OrdinaryWaiting&&!city.StoryOpen&&!city.TradeOpen,"Natural post2B ordinary greeting11 entry");
            var publicOrdinary=new JohnFirstTradeEvent(Bank("john-first-trade-event.bytes"),beforeOrdinary);publicOrdinary.ExecutePublic();
            byte[] expectedOrdinary=publicOrdinary.State();
            int cba=beforeOrdinary[0xcba]|beforeOrdinary[0xcbb]<<8;cba=(cba+1)&65535;
            expectedOrdinary[0xcba]=(byte)cba;expectedOrdinary[0xcbb]=(byte)(cba>>8);expectedOrdinary[0x535]=city.CityTime;
            expectedOrdinary[0xd5c]=expectedOrdinary[0xd5d]=0;expectedOrdinary[0xb876]=1;
            expectedOrdinary[0xaee8]=(byte)(expectedOrdinary[0x12d8]/3);
            expectedOrdinary[0xaeec]=0xde;expectedOrdinary[0xaeed]=0x2b;expectedOrdinary[0xaeee]=0xf1;expectedOrdinary[0xaeef]=0x2b;
            int ordinaryFleet=expectedOrdinary[0xc2d4]|expectedOrdinary[0xc2d5]<<8,ordinaryCount=0;
            for(int i=0;i<10;i++)if((expectedOrdinary[ordinaryFleet+0x2b+9*i+8]&0x30)==0x10){expectedOrdinary[0x538+2*ordinaryCount]=(byte)i;expectedOrdinary[0x539+2*ordinaryCount]=0;ordinaryCount++;}
            CheckState(expectedOrdinary,"ordinary real qualifiers/public writes");
            uint ordinaryRandom=city.CurrentRandomState;
            Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.OrdinaryKey(32)&&!city.OrdinaryClick(500,120),"Ordinary greeting owns input/no Space or pointer acknowledgement");
            yield return null;yield return new WaitForEndOfFrame();CaptureNoticeScreen("ordinary-greeting11-visible");
            // Independent GPU portrait oracle directly from serialized original97,
            // not the production greeting compositor or its live palette indices.
            byte[] greetingBank=Bank("john-ordinary-greeting11.bytes");Color32[] actualPortrait=GameTexture().GetPixels32();
            for(int y=0;y<80;y++)for(int x=0;x<64;x++)
            {
                int color=greetingBank[8+15232+y*64+x],p=307208+3*color;Color32 got=actualPortrait[(479-248-y)*640+176+x];
                Check(got.r==cityBank[p]&&got.g==cityBank[p+1]&&got.b==cityBank[p+2],"Ordinary original97 GPU pixel");
            }
            Check(city.OrdinaryKey(13)&&!city.OrdinaryWaiting&&city.OrdinarySelection==0,"Greeting explicit wait -> original MENU0F");
            yield return null;yield return new WaitForEndOfFrame();CaptureNoticeScreen("ordinary-menu0f-visible");
            Check(city.OrdinaryKey(30)&&city.OrdinarySelection==5&&city.OrdinaryKey(31)&&city.OrdinarySelection==0,"Original six-row menu wrap");
            // Modern pointer adapter uses original row rectangles, not physical pixels.
            Color32[] ordinaryBeforePointer=GameTexture().GetPixels32();
            Check(!city.OrdinaryClick(487,160)&&!city.OrdinaryClick(500,176)&&!city.OrdinaryClick(500,120)&&city.OrdinarySelection==0,"Ordinary physical+40 border/gap/oldY120 no submission");
            // This real retained career has no disabled rows: do not inject a mask
            // just to reproduce the exhaustive component fixture's disabled cases.
            Check((expectedOrdinary[0xcb0]&1)==0&&ordinaryCount>0,"Natural pointer row0 available without injected eligibility");
            yield return new WaitForEndOfFrame();
            Color32[] ordinaryBeforeNoticeFrame=CaptureNoticeScreen("ordinary-pointer-notice-before");
            Check(city.OrdinaryClick(500,160)&&city.ParentMenuRestoring&&!city.OrdinaryNotice&&city.OrdinaryOpen,"Source physicalY160 row0 begins actual parent796D before crew hire");
            int parentPolls=0;while(city.ParentMenuRestoring){Check(++parentPolls<180,"Crew entry parent796D bounded");Check(!city.OrdinaryClick(500,184)&&!city.OrdinaryKey(13)&&!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"Crew entry parentrestore input excluded");CheckState(expectedOrdinary,"Crew entry parentrestore exactDS");Check(city.CurrentRandomState==randomOracle.State,"Crew entry parentrestore noRNG");yield return null;}
            Check(city.ParentMenuRestoreWaits==11&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Wait&&city.CrewHireMessage==0x1f&&expectedOrdinary[0xaee8]<30,"Natural low-qualification crew1F after eleven MENU0Fparentwaits(height172); no qualifier forcing; actual waits="+city.ParentMenuRestoreWaits+" phase="+city.CrewHirePhase+" message="+city.CrewHireMessage+" qualifier="+expectedOrdinary[0xaee8]+"");yield return null;
            CheckState(expectedOrdinary,"Actual crew1F exactDS");Check(!city.OrdinaryKey(32)&&!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"Actual crew wait strict/modal");
            yield return new WaitForEndOfFrame();CaptureNoticeScreen("ordinary-pointer-notice-visible");
            Check(city.OrdinaryKey(27)&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Choice&&city.CrewHireMessage==0x1f,"Crew1F ACK then20 YesNo, not generic notice");
            Check(city.OrdinaryKey(27),"Crew source choice Esc declines without payment");randomOracle.Next(100);
            int crewPolls=0;while(city.CrewHirePhase!=null){Check(++crewPolls<180&&city.CrewHirePhase==JohnCrewHireVisit.Phase.Restore,"Crew decline animated choice/panel restore");Check(!city.OrdinaryKey(13)&&!city.TryCityStep(0,1)&&!city.TryCityIdleStep(),"Crew restore excludes input");CheckState(expectedOrdinary,"Crew decline fullDS no charge or eligibility writes");Check(city.CurrentRandomState==randomOracle.State,"Crew decline exact onechoice RNG");yield return null;}
            yield return null;Check(city.OrdinaryOpen&&!city.OrdinaryNotice&&city.OrdinarySelection==0&&city.Money==884,"Crew decline returns real MENU0F, not city");
            CheckState(expectedOrdinary,"Crew decline terminal full65536DS");Check(city.CurrentRandomState==randomOracle.State,"Crew decline continuous RNG");
            Debug.Log("PASS JOHN_ORDINARY_POINTER_PLAYER real enabled row/actualCrewHire1F-20-Escdecline/elevenparent796Dwaits/animatedchoice-panelreturns/border-gap refusal/modal exclusion/full65536DS/exactonechoiceRNG/nocharge; originalnoticeoracle source-disproved; method-driven not OS mouse");
            Check(city.OrdinaryKey(27)&&!city.OrdinaryOpen&&!city.OrdinaryClick(500,120),"Ordinary Esc exits port and closed pointer refused");
            expectedDS=expectedOrdinary;var ordinaryReturn=AwaitExpectedReturn(ordinaryStart,lastEntryDraw+2,ordinaryCompleted,"Ordinary crewdecline exit");while(ordinaryReturn.MoveNext())yield return ordinaryReturn.Current;
            Check(city.Money==884&&city.CurrentRandomState==randomOracle.State&&city.PlayerX==54&&city.PlayerY==35,"Ordinary no fake business/exactreturnRNG");
            Check(TextureDifferences(oracle.RenderFacilityReturn(baseMap))==0,"Ordinary full307200 city restore");
            Debug.Log("PASS JOHN_ORDINARY_SLOT1_PLAYER natural continuouscareer/post2B/publicwrites/real2BDE+2BF1/greeting11+portrait61/onewait/MENU0Fwrap/Esc/full65536DS+307200restore/money884; method-driven not OS input; detailed business pending");
            // Re-enter from the restored doorstep, using the same retained career.
            // Esc acknowledges the greeting only; a second Esc closes MENU0F.
            int ordinaryRevisitStart=oracleTime,ordinaryRevisitCompleted=city.CompletedFacilityActivities;
            byte[] beforeOrdinaryRevisit=(byte[])expectedDS.Clone();Step(0,-1);oracle.MoveBelowFacility(1);
            Check(city.OrdinaryOpen&&city.OrdinaryWaiting,"Ordinary retained-career reentry");
            var revisitPublic=new JohnFirstTradeEvent(Bank("john-first-trade-event.bytes"),beforeOrdinaryRevisit);revisitPublic.ExecutePublic();
            byte[] revisitExpected=revisitPublic.State();int revisitCounter=((beforeOrdinaryRevisit[0xcba]|beforeOrdinaryRevisit[0xcbb]<<8)+1)&65535;
            revisitExpected[0xcba]=(byte)revisitCounter;revisitExpected[0xcbb]=(byte)(revisitCounter>>8);
            CheckState(revisitExpected,"Ordinary reentry preserves real qualifiers/eligibility/public writes");
            uint revisitRandom=city.CurrentRandomState;
            Check(city.OrdinaryKey(27)&&city.OrdinaryOpen&&!city.OrdinaryWaiting,"First Esc acknowledges without passing through");
            Check(city.OrdinaryKey(27)&&!city.OrdinaryOpen,"Second Esc closes retained ordinary menu");
            expectedDS=revisitExpected;var ordinaryRevisitReturn=AwaitExpectedReturn(ordinaryRevisitStart,lastEntryDraw+2,ordinaryRevisitCompleted,"Ordinary revisit exit");while(ordinaryRevisitReturn.MoveNext())yield return ordinaryRevisitReturn.Current;
            Check(city.Money==884&&city.CurrentRandomState==randomOracle.State&&TextureDifferences(oracle.RenderFacilityReturn(baseMap))==0,"Ordinary repeated exit fullcanvas/no fake charge/exactreturnRNG");
            Debug.Log("PASS JOHN_ORDINARY_REVISIT_PLAYER realwalk/samecareer/65536DS/307200restore/firstEscwait-secondEscmenu/noreset/nocharge");
            // Natural same-career port0 slot5, using its real entrance48,7.
            // This is original blocked MSG58, never ordinary admission/business.
            int slot5Start=oracleTime,slot5Completed=city.CompletedFacilityActivities;WalkTo(48,8);byte[] beforeSlot5=(byte[])expectedDS.Clone();
            Check((beforeSlot5[0xd62]&1)==0&&city.CityTime==oracleTime&&beforeSlot5[0x532]==21&&beforeSlot5[0x533]==4&&beforeSlot5[0x534]==16&&beforeSlot5[0x12da]==1&&beforeSlot5[0x12dc]==0&&beforeSlot5[0x12dd]==0,"Natural public AD10-clear/default John seed inputs; no injection");
            Step(0,-1);Check(oracle.Facility==5&&city.Slot5BlockedOpen&&city.OrdinaryWaiting,"Real slot5 blocked MSG58 entry");oracle.MoveBelowFacility(5);
            byte[] expectedSlot5=(byte[])beforeSlot5.Clone();int counter5=((beforeSlot5[0xcba]|beforeSlot5[0xcbb]<<8)+1)&65535;
            expectedSlot5[0xcba]=(byte)counter5;expectedSlot5[0xcbb]=(byte)(counter5>>8);expectedSlot5[0x535]=oracleTime;
            expectedSlot5[0xde6]=expectedSlot5[0xde7]=expectedSlot5[0xd5c]=expectedSlot5[0xd5d]=0;
            expectedSlot5[0xd7a]=0xb5;expectedSlot5[0xd7b]=0x12;expectedSlot5[0xd7c]=expectedSlot5[0xd7d]=0;
            expectedSlot5[0xd7e]=0x67;expectedSlot5[0xd7f]=0x12;expectedSlot5[0xda2]=expectedSlot5[0x1267];expectedSlot5[0xda3]=0;
            uint slot5Seed=unchecked((uint)((expectedSlot5[0x532]*(long)expectedSlot5[0x533]*((short)(expectedSlot5[0x12dc]|expectedSlot5[0x12dd]<<8)+(long)expectedSlot5[0x12da])+expectedSlot5[0x534]+oracleTime)*256L));for(int i=0;i<4;i++)expectedSlot5[0xb890+i]=(byte)(slot5Seed>>(8*i));
            expectedSlot5[0xb876]=5;expectedSlot5[0xb87a]=0xc7;CheckState(expectedSlot5,"slot5 real publicprefix+John wait seedfromretaineddate-time");
            uint blockedRandom=city.CurrentRandomState;byte[] blockedCity=oracle.Render(baseMap),blockedFrame=Slot5BlockedOracle(blockedCity);
            Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.OrdinaryKey(32)&&!city.OrdinaryClick(500,120)&&!city.OpenOperationMenu(0),"Slot5 wait modal/no Space/clickthrough/RNG");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(blockedFrame,"slot5-blocked58-texture");
            Check(city.OrdinaryKey(27)&&!city.Slot5BlockedOpen&&!city.OrdinaryOpen&&!city.StoryOpen&&!city.OrdinaryKey(13),"Slot5 one C7 then F8return0/no fake admission or duplicate ack");
            expectedSlot5[0xb87a]=0xf2;expectedDS=expectedSlot5;var slot5Return=AwaitExpectedReturn(slot5Start,lastEntryDraw+2,slot5Completed,"Slot5 blocked");while(slot5Return.MoveNext())yield return slot5Return.Current;
            Check(city.CurrentRandomState==randomOracle.State&&city.Money==884&&city.PlayerX==48&&city.PlayerY==8,"Slot5 exactcommonreturnRNG/no charge/reset");
            yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.RenderFacilityReturn(baseMap),"slot5-blocked58-return-texture");
            // At61 the original slot5 hours are closed. Real MENU4 accommodation, never a clock fixture.
            var overnight=AwaitGenuineOvernight();while(overnight.MoveNext())yield return overnight.Current;
            WalkTo(48,8);counter5=expectedDS[0xcba]|expectedDS[0xcbb]<<8;
            // Same-career repeated entry, no reset, seed guess or fixture eligibility.
            slot5Start=oracleTime;slot5Completed=city.CompletedFacilityActivities;expectedSlot5=(byte[])expectedDS.Clone();Step(0,-1);oracle.MoveBelowFacility(5);counter5=(counter5+1)&65535;expectedSlot5[0xcba]=(byte)counter5;expectedSlot5[0xcbb]=(byte)(counter5>>8);expectedSlot5[0xb87a]=0xc7;
            // The intervening MENU4/dayend owns scratch: replay the literal slot5 public prefix, not its old values.
            expectedSlot5[0x535]=oracleTime;expectedSlot5[0xde6]=expectedSlot5[0xde7]=expectedSlot5[0xd5c]=expectedSlot5[0xd5d]=0;
            expectedSlot5[0xd7a]=0xb5;expectedSlot5[0xd7b]=0x12;expectedSlot5[0xd7c]=expectedSlot5[0xd7d]=0;
            expectedSlot5[0xd7e]=0x67;expectedSlot5[0xd7f]=0x12;expectedSlot5[0xda2]=expectedSlot5[0x1267];expectedSlot5[0xda3]=0;expectedSlot5[0xb876]=5;
            slot5Seed=unchecked((uint)((expectedSlot5[0x532]*(long)expectedSlot5[0x533]*((short)(expectedSlot5[0x12dc]|expectedSlot5[0x12dd]<<8)+(long)expectedSlot5[0x12da])+expectedSlot5[0x534]+oracleTime)*256L));for(int i=0;i<4;i++)expectedSlot5[0xb890+i]=(byte)(slot5Seed>>(8*i));
            Check(city.Slot5BlockedOpen&&city.OrdinaryWaiting,"Slot5 same-career repeat");CheckState(expectedSlot5,"slot5 repeat retained64K");
            Check(city.OrdinaryKey(13)&&!city.OrdinaryOpen,"Slot5 repeat Enter wait and return");expectedSlot5[0xb87a]=0xf2;expectedDS=expectedSlot5;slot5Return=AwaitExpectedReturn(slot5Start,lastEntryDraw+2,slot5Completed,"Slot5 repeat");while(slot5Return.MoveNext())yield return slot5Return.Current;
            Check(TextureDifferences(oracle.RenderFacilityReturn(baseMap))==0&&city.Money==884,"Slot5 repeat complete307200restore/no charge");
            Debug.Log("PASS JOHN_SLOT5_BLOCKED_PLAYER realwalk48,7/samecareer/post2B/originalSNR1.MES58+givenName/GRAPH11/C000/oneC7/F8return0/publicAD10clear/retaineddate-time-seed/2x65536DS+2frames307200CPU-GPU/retainedrepeat/nocharge/noforcedeligibility; DOS heap/windowstack not certified");
            // System tests start at the most recently restored real doorstep.
            int systemX=city.PlayerX,systemY=city.PlayerY;
            uint systemRandom=city.CurrentRandomState;byte[] systemState=city.Slot7State;byte[] systemPixels=oracle.Render(baseMap);
            Check(!city.CityInput(13,-32768,-32768)&&!city.CityInput(32,-32768,-32768)&&!city.OperationMenuOpen,"Enter/Space outside rectangles never invent first tag");
            int[] sourceKeys={0x16,0x14,0x02,0x19,45,43,47,42,61};
            int[] sourceMenus={0x1a,0x1b,0x1c,0x1d,0x1c,0x1d,0x1a,0x1b,0x1d};
            for(int k=0;k<sourceKeys.Length;k++)
            {
                int id=sourceMenus[k]==0x1d&&(systemState[0x1005]&0x20)!=0?0x2e:sourceMenus[k];
                Check(city.CityInput(sourceKeys[k],-32768,-32768)&&city.OperationMenuId==id,"Actual source F1-F4 and literal aliases");
                Check(!city.CityInput(13,620,160),"City key cannot pass through menu owner");
                byte[] selectedPixels=GameTexture().GetRawTextureData();
                city.OperationKey(28);city.OperationKey(29);
                Check(city.OperationMenuId==id&&city.OperationSelection==0&&Differences(selectedPixels,GameTexture().GetRawTextureData())==0,"Single column Left/Right no tag rotation or redraw changes");
                Check(city.OperationKey(27)&&!city.OperationMenuOpen,"Source-key cancel restores city");
                Check(TextureDifferences(systemPixels)==0&&city.CurrentRandomState==systemRandom,"Source-key full restore/no injected RNG");
                byte[] afterKey=city.Slot7State;for(int i=0;i<65536;i++)Check(afterKey[i]==systemState[i],"Source-key DS invariant");
            }
            Check(city.CityInput(13,620,152)&&city.OperationMenuId==0x1a,"Enter inclusive shared border first tag wins");
            Check(city.OperationKey(27),"Enter-hover cancel");
            Check(city.CityInput(0x19,620,100)&&city.OperationMenuId==0x1a,"Earlier hovered rectangle precedes later F4 key");
            Check(city.OperationKey(27),"Ordered hit cancel");
            Debug.Log("PASS JOHN_CITY_INPUT_PLAYER F1-F4/literal-minus-plus-aliases/Enter-outside-refusal/Enter-hover-shared-border/ordered-hit/modal/no-cross-tag/retainedDS+texture+RNG; method-driven not native-input certification");
            for(int menu=0;menu<4;menu++)
            {
                Check(city.CityInput(13,620,100+80*menu)&&city.OperationMenuOpen,"Actual four original menu entries via Enter hover");
                Check(!city.TryCityStep(1,0)&&!city.TryCityIdleStep(),"Operation popup modal guards");
                Check(city.OperationKey(30)&&city.OperationSelection==(menu==0?9:5),"Source operation wrap up");
                Check(city.OperationKey(31)&&city.OperationSelection==0,"Source operation wrap down");
                // Source text starts at64/152/240. Mouse uses original row band,
                // not a modern overlay with invented labels.
                int x=menu==0?532:menu==3?564:548,y=menu==0?64:menu==1?152:240;
                Check(city.OperationPointer(0,x,y)&&city.OperationSelection==0,"Actual operation row left mouse selection through production pointer adapter");
                Check(city.OperationMenuOpen,"Unknown callback refuses without fake effect");
                if(city.OperationNoticeOpen)
                {
                    Check(city.OperationNoticeText.Contains("不是原版对话"),"Pending callback explicitly labelled compatibility notice");
                    Check(city.OperationKey(27)&&!city.OperationNoticeOpen&&city.OperationMenuOpen,"Notice dismiss stays in original menu, no Esc passthrough");
                }
                Check(city.OperationKey(27)&&!city.OperationMenuOpen,"Operation Esc exact return");
                Check(city.CurrentRandomState==systemRandom,"Operation redraw has no injected RNG");
                byte[] after=city.Slot7State;for(int i=0;i<65536;i++)Check(after[i]==systemState[i],"Operation DS unchanged");
                Check(TextureDifferences(systemPixels)==0,"Operation complete307200pixel underlay restore");
            }
            Debug.Log("PASS JOHN_OPERATION_MENU_PLAYER four original popups/PAT/keyboardwrap+mouse/4x65536DS+307200restore/modalguards; callback and disabled predicates pending, no business completion claim");
            for(int menu=0;menu<4;menu++)for(int position=0;position<3;position++)
            {
                Check(city.OpenOperationMenu(menu),"Right mouse fixture opens actual operation menu");
                byte[] popupPixels=GameTexture().GetRawTextureData();
                Check(!city.OperationPointer(2,548,240)&&!city.OperationPointer(-1,548,240)&&!city.OperationPointer(3,548,240),"Middle and invalid buttons cannot select or cancel");
                Check(!city.OperationPointer(0,-32768,-32768),"Left outside popup cannot activate a row");
                Check(city.OperationMenuOpen&&city.OperationSelection==0&&Differences(popupPixels,GameTexture().GetRawTextureData())==0,"Rejected pointer keeps full popup and selection");
                int px=position==0?-32768:position==1?548:32767,py=position==0?-32768:position==1?240:32767;
                Check(city.OperationPointer(1,px,py)&&!city.OperationMenuOpen&&!city.OperationNoticeOpen,"Right mouse82 maps to Esc regardless of pointer position");
                Check(!city.OperationPointer(1,px,py),"Consumed cancel cannot operate a closed menu");
                Check(city.CurrentRandomState==systemRandom&&city.PlayerX==systemX&&city.PlayerY==systemY&&TextureDifferences(systemPixels)==0,"Right cancel restores full city texture RNG and position");
                byte[] rightState=city.Slot7State;for(int i=0;i<65536;i++)Check(rightState[i]==systemState[i],"Right cancel full DS invariant");
            }
            Check(city.OpenOperationMenu(3)&&city.OperationKey(30)&&city.OperationKey(13)&&city.OperationMenuId==0x14,"Right nested fixture enters MENU14");
            Check(city.OperationPointer(1,-32768,32767)&&city.OperationMenuOpen&&(city.OperationMenuId==0x1d||city.OperationMenuId==0x2e),"Right nested cancel restores original parent not city");
            Check(!city.TryCityStep(1,0)&&!city.TryCityIdleStep(),"Restored parent remains modal");
            Check(city.OperationPointer(1,32767,-32768)&&!city.OperationMenuOpen&&TextureDifferences(systemPixels)==0&&city.CurrentRandomState==systemRandom,"Second right cancel restores city once");
            byte[] rightNestedState=city.Slot7State;for(int i=0;i<65536;i++)Check(rightNestedState[i]==systemState[i],"Nested right cancel full DS invariant");
            Debug.Log("PASS JOHN_OPERATION_RIGHT_CANCEL_PLAYER fourmenus-threepositions/82-Esc/middle-invalid-leftoutside-refusal/MENU14-parent-city/full65536DS-307200texture-RNG-position/no-business; method-driven not OS mouse");
            foreach(int dismiss in new[]{13,27,48})
            {
                Check(city.OpenOperationMenu(3)&&city.OperationKey(30)&&city.OperationKey(13)&&city.OperationMenuId==0x14,"Notice fixture enters original system menu");
                Check(city.OperationSelection==0,"System row0 initially selected");
                Color32[] beforeNotice=null;
                if(dismiss==13)
                {
                    city.AutomaticWalkingInput=true;
                    yield return new WaitForEndOfFrame();
                    beforeNotice=CaptureNoticeScreen("operation-notice-before");
                }
                byte[] noticePixels=GameTexture().GetRawTextureData();
                Check(city.OperationKey(13)&&city.OperationNoticeOpen&&city.OperationMenuId==0x14,"Unimplemented row opens visible notice, not fake business");
                Check(city.OperationNoticeText.Contains("未执行业务")&&city.OperationNoticeText.Contains("不是原版对话"),"Compatibility and unchanged-state notice");
                Check(!city.TryCityStep(1,0)&&!city.TryCityIdleStep(),"Notice blocks movement and idle RNG");
                Check(city.OperationKey(31)&&city.OperationSelection==0&&city.OperationNoticeOpen,"Notice owns navigation");
                Check(city.OperationClick(548,336)&&city.OperationSelection==0&&city.OperationNoticeOpen&&!city.SystemMenuOpen,"Notice prevents click-through to quit row");
                Check(city.OperationPointer(0,548,336)&&city.OperationPointer(1,-32768,32767)&&!city.OperationPointer(2,548,336)&&city.OperationSelection==0&&city.OperationNoticeOpen&&city.OperationMenuId==0x14&&!city.SystemMenuOpen,"Notice owns left and right pointer without dismissal or quit passthrough; middle ignored");
                if(dismiss==13)
                {
                    yield return new WaitForEndOfFrame();
                    Color32[] shown=CaptureNoticeScreen("operation-notice-visible");int noticeChanged=0;
                    for(int y=140;y<340;y++)for(int x=136;x<504;x++)
                    {int p=(479-y)*640+x;if(shown[p].r!=beforeNotice[p].r||shown[p].g!=beforeNotice[p].g||shown[p].b!=beforeNotice[p].b)noticeChanged++;}
                    Check(noticeChanged>1000,"Actual framebuffer renders notice panel, not log only");
                    city.AutomaticWalkingInput=false;
                }
                Check(city.OperationKey(dismiss)&&!city.OperationNoticeOpen&&city.OperationNoticeText==null&&city.OperationMenuOpen&&city.OperationSelection==0,"Notice dismiss consumed once and retains original menu");
                Check(Differences(noticePixels,GameTexture().GetRawTextureData())==0,"Notice never changes indexed game texture");
                Check(city.OperationKey(27)&&city.OperationMenuId!=0x14&&city.OperationMenuOpen,"Notice then submenu cancel returns parent");
                Check(city.OperationKey(27)&&!city.OperationMenuOpen,"Notice parent cancel returns city");
                Check(city.CurrentRandomState==systemRandom&&TextureDifferences(systemPixels)==0,"Notice full city pixels and RNG restored");
                byte[] afterNotice=city.Slot7State;for(int i=0;i<65536;i++)Check(afterNotice[i]==systemState[i],"Notice full DS unchanged");
            }
            Debug.Log("PASS JOHN_OPERATION_NOTICE_PLAYER compatibility-labelled/actual framebuffer panel/Enter-Esc-0 consumed/no key or mouse passthrough/3x65536DS+307200texture+RNG unchanged; not original business dialogue");
            city.OpenSystemMenu();
            Check(city.SystemMenuOpen&&!city.TryCityStep(1,0)&&!city.TryCityIdleStep(),"System modal owns walking/idle");
            Check(city.SystemKey(13)&&city.SystemKey(9)&&city.SystemKey(13)&&city.SystemMenuOpen,"Choose No using navigation+Enter, no quit");
            Check(city.SystemKey(27)&&!city.SystemMenuOpen,"Esc resumes without quitting");
            Check(city.CurrentRandomState==systemRandom&&city.PlayerX==systemX&&city.PlayerY==systemY,"System menu no RNG or movement");
            byte[] afterSystem=city.Slot7State;for(int i=0;i<65536;i++)Check(afterSystem[i]==systemState[i],"System no economic write");
            Check(TextureDifferences(systemPixels)==0,"System cancel keeps game texture intact");
            Debug.Log("PASS JOHN_SYSTEM_MENU_PLAYER Enter->No/Tab+Enter/Esc/modalguards/full65536DS+307200texture/sharedRNG/noPlayerDrift; compatibility overlay NOT original right menu implementation");
            Check(city.OpenOperationMenu(3)&&city.OperationKey(30)&&city.OperationKey(13)&&city.OperationMenuId==0x14,"Original fourthmenu row5 entersMENU14");
            Check(city.OperationKey(30)&&city.OperationKey(13)&&city.SystemMenuOpen&&!city.OperationMenuOpen,"Original MENU14row3 quit confirmation");
            Check(city.SystemKey(78)&&!city.SystemMenuOpen&&city.OperationMenuOpen&&city.OperationMenuId==0x14,"QuitNo restores original nested menu");
            Check(city.OperationKey(27)&&city.OperationMenuOpen&&(city.OperationMenuId==0x1d||city.OperationMenuId==0x2e),"NestedEsc restores original parent");
            Check(city.OperationKey(27)&&!city.OperationMenuOpen,"ParentEsc resumes city");
            Check(city.CurrentRandomState==systemRandom&&TextureDifferences(systemPixels)==0,"Nested quit cancel exact texture/random restore");
            byte[] nestedState=city.Slot7State;for(int i=0;i<65536;i++)Check(nestedState[i]==systemState[i],"Nested quit no DS change");
            Debug.Log("PASS JOHN_OPERATION_QUIT_CANCEL_PLAYER fourthmenu->MENU14row3->No->MENU14->Escparent->Esccity/all65536DS+307200pixels/sharedRNG; confirmation compatibility/no save");
            foreach(int cancel in new[]{27,-1})
            {
                Check(city.OpenOperationMenu(3)&&city.OperationKey(30)&&city.OperationKey(13)&&city.OperationMenuId==0x14&&city.OperationKey(30)&&city.OperationKey(13)&&city.SystemMenuOpen,"Quit cancellation fixture enters nested confirmation");
                if(cancel==27)Check(city.SystemKey(27),"Nested confirmation Esc consumed");else city.CloseSystemMenu(); // Exact F10 close target in Update.
                Check(!city.SystemMenuOpen&&city.OperationMenuOpen&&city.OperationMenuId==0x14&&!city.TryCityStep(1,0)&&!city.TryCityIdleStep(),"Esc and F10 retain same modal MENU14 parent as No");
                Check(city.OperationPointer(1,-32768,32767)&&city.OperationMenuOpen&&city.OperationMenuId!=0x14,"Cancelled confirmation retains fourth-menu ancestry");
                Check(city.OperationPointer(1,32767,-32768)&&!city.OperationMenuOpen,"Cancelled confirmation parent returns once to city");
                Check(city.CurrentRandomState==systemRandom&&city.PlayerX==systemX&&city.PlayerY==systemY&&TextureDifferences(systemPixels)==0,"Esc-F10 nested cancel exact whole texture RNG and position");
                byte[] cancelState=city.Slot7State;for(int i=0;i<65536;i++)Check(cancelState[i]==systemState[i],"Esc-F10 nested cancel full DS unchanged");
                city.OpenSystemMenu();Check(city.SystemMenuOpen&&city.SystemKey(13),"Standalone F10 confirmation after operation cancellation");
                city.CloseSystemMenu();Check(!city.SystemMenuOpen&&!city.OperationMenuOpen,"Standalone F10 close must not resurrect stale operation parent");
            }
            Check(TextureDifferences(systemPixels)==0&&city.CurrentRandomState==systemRandom,"Standalone close preserves complete texture and RNG");
            byte[] finalCancelState=city.Slot7State;for(int i=0;i<65536;i++)Check(finalCancelState[i]==systemState[i],"Standalone close DS unchanged");
            Debug.Log("PASS JOHN_OPERATION_F10_CANCEL_PLAYER nestedNo-Esc-F10/MENU14-parent-city/standalone-no-stale-parent/full65536DS-307200texture-RNG-position; compatibility confirmation not original termination");
            // Genuine MENU1A row3: no compatibility notice, forcing or synthetic DS.
            byte[] informationBefore=city.Slot7State,informationOutside=(byte[])((byte[])typeof(OriginalJohnCityPlayer).GetField("currentIndices",Private).GetValue(city)).Clone();uint informationRandom=city.CurrentRandomState;
            var informationWalking=(JohnCityWalking)typeof(OriginalJohnCityPlayer).GetField("walking",Private).GetValue(city);
            byte[] terrainBank=Bank("john-city-walking.bytes");
            foreach(int ack in new[]{13,27,48,507,508})
            {
                Check(city.OpenOperationMenu(0),"Protagonist natural MENU1A");
                for(int row=0;row<3;row++)Check(city.OperationKey(31),"Protagonist navigate row3");
                Check(city.OperationKey(13)&&city.ProtagonistInformationOpen&&!city.OperationNoticeOpen,"CD71 original panel replaces compatibility notice");
                // Let the real Update begin490B's shared F1 wait, not just instant ACK.
                yield return null;yield return new WaitForEndOfFrame();
                var informationClock=(JohnDriverIrqClock)typeof(OriginalJohnCityPlayer).GetField("driverClock",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                Check(city.ProtagonistInformationOpen&&informationClock.Busy,"Real Update owns490B F1 wait");
                if(ack==13)SaveIndices((byte[])typeof(OriginalJohnCityPlayer).GetField("currentIndices",Private).GetValue(city),"protagonist-information-texture.png");
                Check(!city.TryCityStep(1,0)&&!city.TryCityIdleStep(),"Information owns walking and idle RNG");city.OpenSystemMenu();Check(!city.SystemMenuOpen,"Information owns F10");
                Check(city.OperationKey(65)&&city.ProtagonistInformationOpen,"Information rejects unrelated key without dismissing");
                Check(!city.OperationPointer(2,0,0)&&city.ProtagonistInformationOpen,"Information middle button ignored");
                if(ack==507||ack==508)Check(city.OperationPointer(ack==507?1:0,-32768,32767),"Information507E left-right coordinate-independent ACK");else Check(city.OperationKey(ack),"Information59D7 ACK");
                Check(!city.ProtagonistInformationOpen&&!informationClock.Busy&&city.OperationMenuOpen&&city.OperationMenuId==0x1a&&!city.OperationNoticeOpen,"490B releases shared F1 before F79 redraw and original MENU1A");
                Check(city.OperationKey(27)&&!city.OperationMenuOpen,"Information parentEsc returns city");
                byte[] terrainActual=(byte[])typeof(OriginalJohnCityPlayer).GetField("currentIndices",Private).GetValue(city);
                Check(terrainActual.Length==307200&&TextureDifferences(terrainActual)==0,"Indexed F79 pixels match actual RGB texture");
                for(int y=0;y<480;y++)for(int x=0;x<640;x++)
                {
                    int expectedTerrain=informationOutside[640*y+x];
                    if(x>=96&&x<480&&y>=48&&y<432){int xx=(x-96)%16,yy=(y-48)%16,tile=informationWalking.Tile(informationWalking.ViewX+(x-96)/16,informationWalking.ViewY+(y-48)/16);expectedTerrain=0;for(int plane=0;plane<4;plane++)expectedTerrain|=((terrainBank[9252+128*tile+32*plane+2*yy+xx/8]>>(7-xx%8))&1)<<plane;}
                    Check(terrainActual[640*y+x]==expectedTerrain,"F79 independent terrain-only/outside pixel");
                }
                byte[] informationAfter=city.Slot7State;for(int i=0;i<65536;i++)Check(informationAfter[i]==informationBefore[i],"Information full composed businessDS unchanged NOT native UI scratch parity");
                Check(city.CurrentRandomState==informationRandom,"Information no shared RNG draw");
            }
            Debug.Log("PASS JOHN_PROTAGONIST_INFORMATION_PLAYER naturalMENU1A-row3/CD71-original-panel/Enter-Esc-0-left-rightACK/modal-F10-middle-keyguards/five307200-independentterrainreturns/full65536-composed-businessDS/noRNG; NOT native-UI-file-IRQ-scratch-or-ROM-parity");
            var npcRun=ValidateRemainingNpcs();while(npcRun.MoveNext())yield return npcRun.Current;
            var diagonalRun=ValidateDiagonalNpc();while(diagonalRun.MoveNext())yield return diagonalRun.Current;
        }
        private IEnumerator ValidateDiagonalNpc()
        {
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            for(int attempt=0;attempt<2048;attempt++)
            {
                int start=city.PlayerY*96+city.PlayerX,goal=-1,dir=-1;
                var previous=new Dictionary<int,int>();var queue=new Queue<int>();previous[start]=-1;queue.Enqueue(start);
                while(queue.Count>0&&goal<0)
                {
                    int cell=queue.Dequeue(),x=cell%96,y=cell/96;
                    for(int d=0;d<4;d++)
                    {
                        if(people.Contact(x+dx[d],y+dy[d],oracleTime)==0 || people.FacingContact(x,y,dx[d],dy[d],oracleTime))continue;
                        int tx=x,ty=y,vx=Math.Max(0,Math.Min(72,x-11)),vy=Math.Max(0,Math.Min(72,y-11)),counter=10,talk;
                        JohnCardinalSolver.Solve(ref tx,ref ty,ref vx,ref vy,dx[d],dy[d],ref counter,(a,b)=>people.Contact(a,b,oracleTime),oracle.TerrainAllows,out talk,false);
                        if((tx!=x||ty!=y)&&people.Contact(tx,ty,oracleTime)==0&&!FacilityAt(tx,ty)){goal=cell;dir=d;break;}
                    }
                    for(int d=0;d<4;d++)
                    {
                        int nx=x+dx[d],ny=y+dy[d],next=ny*96+nx;
                        if(nx<0||nx>=95||ny<0||ny>=94||previous.ContainsKey(next)||!oracle.TerrainAllows(nx,ny)||people.Contact(nx,ny,oracleTime)!=0||FacilityAt(nx,ny))continue;
                        previous[next]=cell;queue.Enqueue(next);
                    }
                }
                Check(goal>=0,"No real terrain route to diagonal NPC side probe");
                if(goal!=start){int next=goal;while(previous[next]!=start)next=previous[next];Step(next%96-city.PlayerX,next/96-city.PlayerY);continue;}
                byte[] state=city.Slot7State;int beforeX=city.PlayerX,beforeY=city.PlayerY,c=city.NpcContactCounter,t;
                Check(oracle.SolveCardinal(dx[dir],dy[dir],ref c,(a,b)=>people.Contact(a,b,oracleTime),out t,false)&&t==0,"Diagonal independent solve admission/no talk");
                Check(people.Contact(oracle.X,oracle.Y,oracleTime)==0,"Diagonal result does not overlap NPC");
                people.AdvanceActive(oracleTime,oracle.ViewX,oracle.ViewY,oracle.X,oracle.Y,randomOracle.Next,oracle.TerrainAllows);
                Check(city.TryCityStep(dx[dir],dy[dir])&&!city.DialogueOpen,"Diagonal NPC must not freeze or auto-talk");
                Check(city.PlayerX==oracle.X&&city.PlayerY==oracle.Y&&Math.Abs(city.PlayerX-beforeX)+Math.Abs(city.PlayerY-beforeY)==1,"Diagonal legal one-cell escape");
                Check(city.NpcContactCounter==c&&city.CurrentRandomState==randomOracle.State,"Diagonal exactly one common RNG tail/counter");CheckState(state,"Diagonal movement no business writes");result.walkSteps++;
                yield return null;yield return new WaitForEndOfFrame();CaptureTexture(oracle.Render(baseMap),"npc-diagonal-escape-texture");
                Debug.Log("PASS JOHN_DIAGONAL_NPC_PLAYER realwalk/no-position-injection/broad-contact-not-aligned/original-side-probe/one-cell-no-overlap/no-auto-talk/full65536DS/307200CPU-GPU/one-common-RNG-tail");yield break;
            }
            throw new InvalidDataException("Real diagonal NPC route did not converge");
        }
        private bool FacilityAt(int x,int y)
        {for(int f=0;f<12;f++)if(cityBank[9224+2*f]==x&&cityBank[9225+2*f]==y)return true;return false;}
        private IEnumerator ValidateRemainingNpcs()
        {
            var messages=new JohnCityMessages(Bank("john-city-messages.bytes"));
            var remaining=new JohnCityNpcText(Bank("john-city-npc-remaining.bytes"));
            foreach(int wanted in new[]{5,6,8,1,2,3,4})
            {
                bool talked=false;
                for(int attempt=0;attempt<2048&&!talked;attempt++)
                {
                    int sx=city.PlayerX,sy=city.PlayerY,start=sy*96+sx,goal=-1,contactCell=-1;
                    var previous=new Dictionary<int,int>();var queue=new Queue<int>();previous[start]=-1;queue.Enqueue(start);
                    int[] dx={0,1,0,-1},dy={-1,0,1,0};
                    while(queue.Count>0&&goal<0)
                    {
                        int cell=queue.Dequeue(),x=cell%96,y=cell/96;
                        for(int d=0;d<4;d++)
                        {
                            int nx=x+dx[d],ny=y+dy[d],next=ny*96+nx;
                            if(nx<0||nx>=95||ny<0||ny>=94)continue;
                            int contact=people.Contact(nx,ny,oracleTime);
                            if(contact==wanted && people.FacingContact(x,y,dx[d],dy[d],oracleTime)){goal=cell;contactCell=next;break;}
                            if(contact!=0||previous.ContainsKey(next)||!oracle.TerrainAllows(nx,ny))continue;
                            bool facility=false;for(int f=0;f<12;f++)if(cityBank[9224+2*f]==nx&&cityBank[9225+2*f]==ny)facility=true;
                            if(facility)continue;previous[next]=cell;queue.Enqueue(next);
                        }
                    }
                    Check(goal>=0,"No ordinary terrain route to current NPC contact "+wanted);
                    if(goal!=start)
                    {int next=goal;while(previous[next]!=start)next=previous[next];Step(next%96-sx,next/96-sy);continue;}
                    byte[] state=city.Slot7State;uint seed=city.CurrentRandomState;int counter=city.NpcContactCounter;
                    int faceDx=contactCell%96-sx,faceDy=contactCell/96-sy;
                    // User correction: walking toward an NPC turns in place but
                    // cannot speak; only a separate confirmation begins dialogue.
                    Check(!city.TryCityStep(faceDx,faceDy)&&!city.DialogueOpen,"Directional NPC contact auto-talked");
                    oracle.TurnInPlace(faceDx,faceDy);
                    Check(city.PlayerFacing==oracle.Facing&&city.PlayerX==sx&&city.PlayerY==sy,"NPC face-in-place orientation/displacement");
                    Check(!city.TryCityStep(faceDx,faceDy)&&!city.DialogueOpen,"Held/repeated direction auto-talked");
                    Check(city.NpcContactCounter==counter&&city.CurrentRandomState==seed,"Turning mutated cooldown/RNG");
                    byte[] underlay=oracle.Render(baseMap);int id;
                    byte[] expected=(byte[])underlay.Clone();var frame=new JohnCityDialogue(Bank("john-dialogue-ui.bytes"),messages);
                    id=JohnCityMessages.SelectParameterFree(wanted,state[0xcae],state[0x534]);
                    if(id>=0)frame.Open(expected,id);
                    else {byte[] raw=remaining.Resolve(wanted,state,out id);frame.Open(expected,delegate(byte[] target){remaining.Draw(target,raw);});}
                    Check(city.CityInput(32,630,80)&&city.DialogueOpen&&!city.OperationMenuOpen,"Separate Space must talk to facing NPC, not hovered tag "+wanted);
                    Check(city.LastNpcContact==wanted&&city.LastNpcMessage==id&&city.NpcContactCounter==counter,"Live facing target dispatch/counter preserved "+wanted);
                    Check(city.PlayerX==sx&&city.PlayerY==sy&&city.CurrentRandomState==seed,"Rejected dialogue must bypass movement/render/RNG tail");
                    CheckState(state,"NPC contact no business writes");
                    Check(!city.TryCityStep(0,1)&&!city.TryCityIdleStep()&&!city.CloseDialogue(0),"NPC modal/NUL isolation; source3FC5 translates Space to13");
                    yield return null;yield return new WaitForEndOfFrame();CaptureTexture(expected,"npc-contact"+wanted+"-texture");
                    Check(city.CloseDialogue(wanted==5?32:13)&&!city.DialogueOpen,"NPC one acknowledgement restores; source3FC5 Space alias covered");
                    CheckState(state,"NPC restored no business writes");Check(city.CurrentRandomState==seed,"NPC wait adds no invented RNG");
                    yield return null;yield return new WaitForEndOfFrame();CaptureTexture(underlay,"npc-contact"+wanted+"-return-texture");
                    Debug.Log("PASS JOHN_NPC_CONTACT_PLAYER contact="+wanted+" message="+id.ToString("x")+" realwalk/face-in-place/no-auto-talk/Space-explicit/counter-unchanged/65536DS/modal/307200CPU-GPUopen+restore/noRNG; shared frame compositor, wait timing not original-certified");talked=true;
                }
                Check(talked,"NPC route exceeded2048 real steps "+wanted);
            }
            Debug.Log("PASS JOHN_NPC_REMAINING_PLAYER realcareer/contacts1-2-3-4-5-6-8/14frames/no-teleport/no-counter-clock-NPC-overrides; contact7 conditional population remains component-covered only");
        }
        private void VerifyRealSideSlide()
        {
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            for(int search=0;search<40;search++)
            {
                for(int d=0;d<4;d++)
                {
                    int sx=oracle.X,sy=oracle.Y;
                    if(oracle.TerrainAllows(sx+dx[d],sy+dy[d]) || people.Contact(sx+dx[d],sy+dy[d],24)!=0)continue;
                    int x=sx,y=sy,ox=oracle.ViewX,oy=oracle.ViewY,c=10,talk;
                    bool admitted=JohnCardinalSolver.Solve(ref x,ref y,ref ox,ref oy,dx[d],dy[d],ref c,(a,b)=>people.Contact(a,b,24),oracle.TerrainAllows,out talk);
                    if(!admitted || Math.Abs(x-sx)+Math.Abs(y-sy)!=1 || (x-sx==dx[d] && y-sy==dy[d]))continue;
                    // Direct legacy Move is an independent one-cell/camera oracle,
                    // not the requested blocked direction supplied to the product.
                    Check(oracle.Move(x-sx,y-sy) && oracle.Facility<0,"Side probe must avoid facilities");
                    Check(oracle.X==x && oracle.Y==y && oracle.ViewX==ox && oracle.ViewY==oy,"Source lateral scroll");
                    people.AdvanceActive(24,ox,oy,x,y,randomOracle.Next,oracle.TerrainAllows);
                    Check(city.TryCityStep(dx[d],dy[d]),"Real blocked input rejected side solver");
                    Check(city.PlayerX==x && city.PlayerY==y && city.CurrentRandomState==randomOracle.State,"Real side slide position/RNG");
                    Check(TextureDifferences(oracle.Render(baseMap))==0,"Real side slide full307200CPU pixels");
                    Debug.Log("PASS JOHN_SIDE_SLIDE_PLAYER requested="+dx[d]+","+dy[d]+" actual="+(x-sx)+","+(y-sy)+" full307200CPU/RNG/business unchanged; real map/no teleport/no NPC override");
                    return;
                }
                // Ordinary legal real walking only, replan around live NPCs.
                WalkOneToward(70,66);
            }
            throw new InvalidDataException("No real side-slide candidate in40 legal steps");
        }
        private void CheckState(byte[] expected,string label)
        {
            byte[] actual=city.Slot7State;
            for(int i=0;i<65536;i++)Check(actual[i]==expected[i],label+" business byte "+i.ToString("x4"));
        }
        private static byte[] ExpectedState(byte[] before,int id,bool final)
        {
            var s=(byte[])before.Clone();s[0xd5c]=1;s[0xd5d]=0;
            if(id>=0x4e){Array.Copy(BitConverter.GetBytes(1000u),0,s,0x12ae,4);s[0xcde]=0xe8;s[0xcdf]=3;}
            if(final){s[0xcd6]|=32;s[0x2bed]=100;s[0x2c00]=100;s[0xcde]=0;s[0xcdf]=0x2c;}
            return s;
        }
        private static Dictionary<int,byte[]> ReadMessages(byte[] bank)
        {
            var messages=new Dictionary<int,byte[]>();
            using(var r=new BinaryReader(new MemoryStream(bank,false)))
            {
                r.ReadBytes(9);r.ReadBytes(r.ReadUInt16());r.ReadBytes(136*112+2*5120);
                int n=r.ReadUInt16();for(int i=0;i<n;i++)messages.Add(r.ReadUInt16(),r.ReadBytes(r.ReadUInt16()));
            }
            Check(messages.Count==23,"Source message bank count");return messages;
        }
        private void Step(int dx,int dy)
        {
            Check(people.Contact(oracle.X+dx,oracle.Y+dy,oracleTime)==0 && oracle.Move(dx,dy),"Source walking candidate rejected");
            // 6269 first calls615D; outside12..59,8B3B resets population without RNG.
            people.Advance(oracleTime,oracle.ViewX,oracle.ViewY,oracle.X,oracle.Y,randomOracle.Next,oracle.TerrainAllows);
            // Source1B772 after6269, before admitted facility Y+1.
            if(oracle.Facility==0 || oracle.Facility==1 || oracle.Facility==2 || oracle.Facility==4 || oracle.Facility==7 || ((oracle.Facility==3 || oracle.Facility==5) && city.Event11Complete))lastEntryDraw=randomOracle.Next(3);
            Check(city.TryCityStep(dx,dy),"Normal source walking step rejected");result.walkSteps++;
            Check(city.CurrentRandomState==randomOracle.State,"Ordinary tail shared RNG consumption diverged");
            // Source entry pre-applies Y+1 for these exercised facility slots;
            // retain an exact assertion here, then MoveBelowFacility on the oracle.
            int returnOffset=oracle.Facility==1 || oracle.Facility==2 || oracle.Facility==4 || oracle.Facility==7 || ((oracle.Facility==0 || oracle.Facility==3 || oracle.Facility==5) && city.Event11Complete)?1:0;
            Check(city.PlayerX==oracle.X && city.PlayerY==oracle.Y+returnOffset,"Source walking/facility return position");
        }
        private void WalkTo(int tx,int ty)
        {
            for(int attempts=0;attempts<2048;attempts++)
            {
                if(city.PlayerX==tx && city.PlayerY==ty)return;
                WalkOneToward(tx,ty);
            }
            throw new InvalidDataException("Dynamic source route exceeded2048 ordinary steps; no teleport or seed override");
        }
        private void WalkOneToward(int tx,int ty)
        {
            byte[] b=Bank("john-city-walking.bytes");int start=city.PlayerY*96+city.PlayerX,target=ty*96+tx,best=start;
            int bestDistance=Math.Abs(start%96-tx)+Math.Abs(start/96-ty);
            var prev=new Dictionary<int,int>();var queue=new Queue<int>();prev[start]=-1;queue.Enqueue(start);
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            while(queue.Count>0 && !prev.ContainsKey(target))
            {
                int at=queue.Dequeue(),x=at%96,y=at/96;
                int distance=Math.Abs(x-tx)+Math.Abs(y-ty);
                if(at!=start && (best==start || distance<bestDistance)){best=at;bestDistance=distance;}
                for(int d=0;d<4;d++)
                {
                    int nx=x+dx[d],ny=y+dy[d],n=ny*96+nx;
                    if(nx<0 || nx>=95 || ny<0 || ny>=94 || prev.ContainsKey(n) || people.Contact(nx,ny,oracleTime)!=0)continue;
                    int a=b[8+96*(ny+1)+nx],z=b[8+96*(ny+1)+nx+1];
                    if(a>=b[9250] || (z>=b[9249] && z<b[9250]) || z>=b[9251])continue;
                    bool facility=false;for(int i=0;i<12;i++)if(b[9224+2*i]==nx && b[9225+2*i]==ny)facility=true;
                    if(facility)continue;prev[n]=at;queue.Enqueue(n);
                }
            }
            // Replan after every genuine ordinary step: NPCs moved at the tail.
            // If the door is occupied, walk a legal reachable neighbor to give the
            // source update loop space; no hidden NPC, forced coordinate or seed.
            int destination=prev.ContainsKey(target)?target:best;
            Check(destination!=start,"No legal ordinary step around dynamic NPC");
            int nextCell=destination;while(prev[nextCell]!=start)nextCell=prev[nextCell];
            Step(nextCell%96-city.PlayerX,nextCell/96-city.PlayerY);
        }
        private byte[] Slot5BlockedOracle(byte[] underlay)
        {
            byte[] c=(byte[])underlay.Clone(),bank=Bank("john-slot5-blocked.bytes"),ui=Bank("john-dialogue-ui.bytes");
            new JohnTradeScreen(Bank("john-trade-screen.bytes"),ui).DrawFacility(c);
            for(int y=0;y<112;y++)Array.Copy(bank,8+136*y,c,(56+y)*640+104,136);
            Action<int,int,int,int,int> tile=(at,x,y,width,height)=>{for(int yy=0;yy<height;yy++)for(int xx=0;xx<width;xx++){int color=0;for(int bit=0;bit<4;bit++)if((ui[at+4*(yy%8)+bit]&(128>>(xx%8)))!=0)color|=1<<bit;c[(y+yy)*640+x+xx]=(byte)color;}};
            tile(0x2c20,240,48,8,8);tile(0x2ca0,248,48,224,8);tile(0x2c40,472,48,8,8);tile(0x2cc0,240,56,8,112);tile(0x2ce0,472,56,8,112);
            for(int y=56;y<168;y++)for(int x=248;x<472;x++)c[y*640+x]=7;
            tile(0x2c60,240,168,8,8);tile(0x2d00,248,168,224,8);tile(0x2c80,472,168,8,8);
            int offset=8+15232,n=bank[offset]|bank[offset+1]<<8;offset+=2;byte[] raw=new byte[n];Array.Copy(bank,offset,raw,0,n);offset+=n;
            int count=bank[offset]|bank[offset+1]<<8;offset+=2;var glyph=new Dictionary<int,byte[]>();
            for(int i=0;i<count;i++){int code=bank[offset]|bank[offset+1]<<8;offset+=2;byte[] b=new byte[28];Array.Copy(bank,offset,b,0,28);offset+=28;glyph.Add(code,b);}
            Check(offset==bank.Length&&raw[0]==36&&raw[1]==110,"Independent script58 source $n");
            var codes=new List<int>();codes.Add(0x99fb);codes.Add(0xa994);for(int i=2;i<raw.Length-1;i+=2)codes.Add(256*raw[i]+raw[i+1]);
            for(int i=0;i<codes.Count;i++)for(int bit=0;bit<224;bit++){int x=256+16*(i%13)+bit%16,y=56+24*(i/13)+bit/16;c[y*640+x]=(byte)((glyph[codes[i]][bit/8]&(128>>(bit%8)))==0?7:0);}
            return c;
        }
        private Texture2D GameTexture()
        {return (Texture2D)typeof(OriginalJohnCityPlayer).GetField("image",Private).GetValue(city);}
        private Color32[] Colors(byte[] indices)
        {
            var c=new Color32[307200];
            for(int y=0;y<480;y++)for(int x=0;x<640;x++)
            {int p=indices[y*640+x]*3;c[(479-y)*640+x]=new Color32(expectedPalette[p],expectedPalette[p+1],expectedPalette[p+2],255);}
            return c;
        }
        private static int Differences(Color32[] actual,Color32[] expected)
        {
            Check(actual.Length==307200 && expected.Length==307200,"Pixel dimensions");int count=0;
            for(int i=0;i<307200;i++)if(actual[i].r!=expected[i].r || actual[i].g!=expected[i].g || actual[i].b!=expected[i].b)count++;
            return count;
        }
        private static int Differences(byte[] a,byte[] b)
        {int n=0;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])n++;return n;}
        private int TextureDifferences(byte[] indices){return Differences(GameTexture().GetPixels32(),Colors(indices));}
        private void CaptureTexture(byte[] indices,string name)
        {
            Texture2D source=GameTexture();Check(source!=null && source.width==640 && source.height==480,"Actual game texture missing");
            Color32[] expected=Colors(indices);Check(Differences(source.GetPixels32(),expected)==0,name+" CPU texture mismatch");
            var rt=RenderTexture.GetTemporary(640,480,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            RenderTexture previous=RenderTexture.active;Texture2D readback=null;
            try
            {
                Graphics.Blit(source,rt);RenderTexture.active=rt;
                readback=new Texture2D(640,480,TextureFormat.RGB24,false,true);readback.ReadPixels(new Rect(0,0,640,480),0,0,false);readback.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),readback.EncodeToPNG());
                int different=Differences(readback.GetPixels32(),expected);Check(different==0,name+" GPU texture RGB mismatch="+different);result.textureFrames++;
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);if(readback!=null)Destroy(readback);}
        }
        private Color32[] CaptureNoticeScreen(string name)
        {
            var shot=new Texture2D(640,480,TextureFormat.RGB24,false);
            try
            {
                shot.ReadPixels(new Rect(0,0,640,480),0,0,false);shot.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),shot.EncodeToPNG());return shot.GetPixels32();
            }
            finally{Destroy(shot);}
        }
        private int CaptureScreen(byte[] indices,string name)
        {
            var shot=new Texture2D(640,480,TextureFormat.RGB24,false);
            try
            {
                shot.ReadPixels(new Rect(0,0,640,480),0,0,false);shot.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),shot.EncodeToPNG());return Differences(shot.GetPixels32(),Colors(indices));
            }
            finally{Destroy(shot);}
        }
        private void SaveIndices(byte[] indices,string name)
        {
            var t=new Texture2D(640,480,TextureFormat.RGB24,false);
            try{t.SetPixels32(Colors(indices));t.Apply();File.WriteAllBytes(Path.Combine(folder,name),t.EncodeToPNG());}
            finally{Destroy(t);}
        }
    }
}
