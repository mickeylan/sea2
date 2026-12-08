using System;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using UnityEngine;

namespace Sea2.Prototype
{
    // Actual source-composed city view, not a completed original game state.
    // Does not fabricate stats/events; initial C80 sprite state remains conditional.
    public sealed class OriginalJohnCityPlayer : MonoBehaviour
    {
        public const string BankSha="d538a95427c3f9a70a2ef46667cdb78c9e0cd4d8b109714105e72fcf24bddba6";
        // Application-lifetime F1 timing owner: independent of score instances,
        // audio buffering and BGM stop/start. Host epoch is compatibility-only.
        static readonly System.Diagnostics.Stopwatch driverEpoch=System.Diagnostics.Stopwatch.StartNew();
        static readonly JohnDriverIrqClock driverClock=new JohnDriverIrqClock();
        static long DriverMicroseconds(){long t=driverEpoch.ElapsedTicks,f=System.Diagnostics.Stopwatch.Frequency;return (t/f)*1000000L+(t%f)*1000000L/f;}
        public long DriverIrqs {get{return driverClock.Irqs;}}
        private Texture2D image;
        private Color32[] expected;
        private JohnCityWalking walking;
        private JohnCityPeople people;
        private JohnRandomTimeline careerRandom;
        private byte[] initializedState;
        public uint InitializationEntryRandom { get; private set; }
        public int InitializationDraws { get; private set; }
        public uint CurrentRandomState { get { return careerRandom==null?0:careerRandom.State; } }
        public byte[] InitialBusinessState { get { return initializedState==null?null:(byte[])initializedState.Clone(); } }
        private JohnCityDialogue dialogue;
        private JohnCityNpcText remainingNpcText;
        public int LastNpcContact {get;private set;}
        public int LastNpcMessage {get;private set;}
        public int NpcContactCounter {get{return contactCounter;}}
        public int NpcX(int index){return people.X(index);}
        public int NpcY(int index){return people.Y(index);}
        private byte[] currentIndices;
        private JohnFirstTradeEvent firstVisit;
        private JohnFirstStoryWindow storyWindow;
        private Font modernStoryNameFont;
        private JohnSlot7Event slot7;
        private JohnSlot7Window slot7Window;
        private bool slot7Revisit;
        private JohnInitialFacilityVisit initialFacility;
        private JohnWildcardEntrance wildcardFacility;
        public int ScriptMusicLogical {get{return initialFacility!=null&&!initialFacility.Finished?initialFacility.MusicLogical:-1;}}
        private bool slot1Message3F;
        private byte[] slot1Message3FRaw;
        private JohnSlot1Event09 event09;
        private JohnEvent10 event10;
        private JohnEvent11 event11;
        private JohnTradeEntry tradeEntry;
        private JohnPortBlock portBlock;
        private JohnTradeScreen tradeScreen;
        private JohnBuyEntry buyEntry;
        private JohnBuyPresentation buyPresentation;
        private JohnPostedPurchaseSnapshot tradePurchaseSnapshot;
        private bool purchaseMoneyVisible;
        private void PaintPublishedMoney(byte[] canvas)
        {
            var fallback=new JohnInformationAsciiFallback(CityResource("windows-information-ascii.bytes"),true);
            JohnMoneyDisplay.Draw(canvas,Money,delegate(byte ch){return fallback.Glyph(ch);});
        }
        public JohnBuyFlowStage? BuyStage { get { return buyPresentation==null?(JohnBuyFlowStage?)null:buyPresentation.Flow.Stage; } }
        public int BuyQuantityMaximum { get { return buyPresentation==null?0:buyPresentation.Flow.QuantityMaximum; } }
        public bool BuyIntroWaiting { get { return buyEntry!=null&&buyEntry.WaitingIntro; } }
        public bool BuyGoodsPending { get { return buyEntry!=null&&buyEntry.GoodsPending; } }
        private readonly JohnMenuInputPoll tradePoll=new JohnMenuInputPoll();
        public bool TradeOpen { get { return tradeEntry!=null && !tradeEntry.Finished; } }
        public int TradeMenuPolls { get; private set; }
        private int musicFacility=-1;
        // Read-only visible owner: story picture slots are not entrance slots.
        // Public dispatch requests music only for actual entrance1 and5.
        public int MusicFacility { get { return StoryOpen||TradeOpen||OrdinaryOpen?musicFacility:-1; } }
        public bool MusicReady { get { return IsReady&&isActiveAndEnabled; } }
        // Replay/test drivers submit walking and idle polls explicitly, not by wall clock.
        public bool AutomaticWalkingInput { get; set; } = true;
        public int IdleCityPolls { get; private set; }
        public bool SystemMenuOpen { get; private set; }
        private JohnPortOperationMenu operationMenu;
        private JohnWaitIndicator protagonistWait;
        public bool ProtagonistInformationOpen {get{return protagonistWait!=null;}}
        private int operationParentId;
        private bool operationQuit;
        public bool OperationMenuOpen {get{return ProtagonistInformationOpen||(operationMenu!=null&&operationMenu.IsOpen);}}
        public bool OperationNoticeOpen {get;private set;}
        public string OperationNoticeText {get;private set;}
        public int OperationSelection {get{return operationMenu==null?-1:operationMenu.Selection;}}
        public int OperationMenuId {get{return operationMenu==null?-1:operationMenu.MenuId;}}
        public bool OpenOperationMenu(int index)
        {
            if(!IsReady||ParentMenuInputBlocked||index<0||index>3||SystemMenuOpen||StoryOpen||TradeOpen||DialogueOpen||OperationMenuOpen||OrdinaryOpen)return false;
            if(operationMenu==null)operationMenu=new JohnPortOperationMenu(CityResource("port-operation-resources.bytes"),CityResource("john-dialogue-ui.bytes"));
            byte[] state=Slot7State??initializedState;if(state==null)return false;
            int id=index==0?0x1a:index==1?0x1b:index==2?0x1c:((state[0x1005]&0x20)!=0?0x2e:0x1d);
            // C8E's external table is not yet mapped: its row8 gate stays closed,
            // rather than fabricating eligibility. All other predicates use live DS.
            operationMenu.Open(currentIndices,id,JohnPortOperationPredicates.Mask(state,id,true));Upload(currentIndices);
            Debug.Log("JOHN_OPERATION_MENU_OPEN index="+index+" MENU="+id.ToString("x")+"; original records and PAT, callback admission pending");return true;
        }
        public bool OperationKey(int key)
        {
            if(!OperationMenuOpen||ParentMenuInputBlocked)return false;
            if(ProtagonistInformationOpen)
            {
                if(key==13||key==27||key==48)
                {
                    protagonistWait.Complete(currentIndices);protagonistWait=null;
                    currentIndices=walking.RenderTerrain(currentIndices);
                    byte[] state=Slot7State??initializedState;
                    operationMenu.Open(currentIndices,0x1a,JohnPortOperationPredicates.Mask(state,0x1a,true));
                    Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;
                    Debug.Log("JOHN_PROTAGONIST_INFORMATION_RETURN F79/2103-1FAC/terrain-only/MENU1A/no-calendar-money-refresh/no-RNG");
                }
                return true;
            }
            if(OperationNoticeOpen)
            {
                if(key==13||key==27||key==48)
                {OperationNoticeOpen=false;OperationNoticeText=null;nextStep=Time.unscaledTime+0.14f;}
                return true; // Never pass the dismissing key through to the saved menu.
            }
            int row;
            bool handled=operationMenu.Key(currentIndices,key,out row);OperationResult(row);Upload(currentIndices);return handled;
        }
        public bool OperationClick(int x,int y)
        {
            if(!OperationMenuOpen||ParentMenuInputBlocked)return false;
            if(ProtagonistInformationOpen)return OperationKey(13);
            if(OperationNoticeOpen)return true; // Overlay owns mouse input; no click-through.
            int row;bool handled=operationMenu.Click(currentIndices,x,y,out row);OperationResult(row);Upload(currentIndices);return handled;
        }
        // Source selector336C maps right mouse82 to Esc, independently of
        // pointer hit coordinates. Consume it in this modal before city input.
        public bool OperationPointer(int button,int x,int y)
        {
            if(!OperationMenuOpen||ParentMenuInputBlocked||button<0||button>1)return false;
            if(OperationNoticeOpen)return true; // Compatibility notice retains its own dismiss button.
            return button==1?OperationKey(27):OperationClick(x,y);
        }
        private void OperationResult(int row)
        {
            if(row==255)
            {
                if(operationMenu.MenuId==0x14)
                {
                    byte[] state=Slot7State??initializedState;
                    operationMenu.Open(currentIndices,operationParentId,JohnPortOperationPredicates.Mask(state,operationParentId,true));
                }
                nextStep=Time.unscaledTime+0.14f;Debug.Log("JOHN_OPERATION_MENU_RETURN exact saved underlay/no DS mutation");
            }
            else if(row>=0)
            {
                int id=operationMenu.MenuId;
                if((id==0x1d||id==0x2e)&&row==5)
                {operationParentId=id;operationMenu.Close(currentIndices);operationMenu.Open(currentIndices,0x14,0);Debug.Log("JOHN_OPERATION_SYSTEM_SUBMENU original MENU14/4rows");}
                else if(id==0x1a&&row==3)
                {
                    byte[] state=Slot7State??initializedState;
                    var resources=new JohnProtagonistInformationResources(CityResource("john-protagonist-information.bytes"));
                    var country=new JohnCountryInformationResources(CityResource("john-country-information.bytes"));
                    var ascii=new JohnInformationAsciiFallback(CityResource("windows-information-ascii.bytes"),true);
                    byte[][] countries=new byte[6][];for(int i=0;i<6;i++)countries[i]=country.Country(i);
                    byte[] next=(byte[])currentIndices.Clone();
                    var screen=new JohnProtagonistInformationScreen(CityResource("john-dialogue-ui.bytes"));
                    screen.Draw(next,state,resources.Names(),countries,state[0x8a1e]|state[0x8a1f]<<8,delegate(int code){return resources.Glyph(code)??country.Glyph(code);},delegate(byte ch){return ascii.Glyph(ch);});
                    // No 796D: CD71 overwrites the map; F79 later redraws terrain.
                    // Business projection retains caller DS; native UI/file/IRQ scratch
                    // remains outside this composed host's DS equivalence claim.
                    operationMenu.Close(next);currentIndices=next;
                    protagonistWait=new JohnWaitIndicator(CityResource("john-dialogue-ui.bytes"),currentIndices,16,44,screen.Cursor.XByte,screen.Cursor.Y,driverClock);
                    Debug.Log("JOHN_PROTAGONIST_INFORMATION_OPEN CD71/MENU2A/38E-394/13runs/cursor44-152/no-RNG/business-DS-projection-not-native-scratch");
                }
                else if(id==0x14&&row==3)
                {operationMenu.Close(currentIndices);OpenSystemMenu();quitConfirmation=true;operationQuit=true;Debug.Log("JOHN_OPERATION_QUIT original system row3 -> compatibility YesNo/no save promised");}
                else
                {
                    OperationNoticeText="菜单 "+id.ToString("X2")+" · 第 "+(row+1)+" 项尚未接通。\n未执行业务，金钱、货物和进度不变。\n这是试玩兼容提示，不是原版对话。";
                    OperationNoticeOpen=true;
                    Debug.Log("JOHN_OPERATION_CALLBACK_PENDING MENU="+id.ToString("x")+" row="+row+"; visible compatibility notice/no business effect");
                }
            }
        }
        private bool quitConfirmation;
        private readonly ConfirmationKeyboard quitChoice=new ConfirmationKeyboard();
        public void OpenSystemMenu(){if(!IsReady||ParentMenuInputBlocked||ProtagonistInformationOpen||Slot8PointerCaptured||TrainingPointerCaptured)return;OperationNoticeOpen=false;OperationNoticeText=null;if(OperationMenuOpen){operationMenu.Close(currentIndices);Upload(currentIndices);}SystemMenuOpen=true;quitConfirmation=false;operationQuit=false;quitChoice.Reset();}
        public void CloseSystemMenu()
        {
            if(ParentMenuInputBlocked)return;
            SystemMenuOpen=false;quitConfirmation=false;quitChoice.Reset();
            // F10 and a negative answer share the same saved parent. Do not
            // bypass MENU14 or leave the operationQuit provenance stale.
            if(operationQuit)
            {
                operationQuit=false;
                operationMenu.Open(currentIndices,0x14,0);Upload(currentIndices);
            }
            nextStep=Time.unscaledTime+0.14f;
        }
        public bool SystemKey(int key)
        {
            if(!SystemMenuOpen||ParentMenuInputBlocked)return false;
            if(!quitConfirmation)
            {
                if(key==27){CloseSystemMenu();return true;}
                if(key==13||key==81||key==113){quitConfirmation=true;quitChoice.Reset();return true;}
                return false;
            }
            bool? answer=quitChoice.Key(key);
            if(answer.HasValue){if(answer.Value){Debug.Log("JOHN_USER_QUIT confirmed/no save promised");Application.Quit(0);}else{quitConfirmation=false;quitChoice.Reset();if(operationQuit)CloseSystemMenu();}}
            return true;
        }
        public int TradeSelection { get { return tradeScreen==null?-1:tradeScreen.Selection; } }
        private JohnTradeLog careerLog;
        public byte[] TradeLogState { get { return tradePurchaseSnapshot!=null?tradePurchaseSnapshot.TradeLogState():careerLog==null?null:careerLog.State(); } }
        public byte CityTime { get { return cityTime; } }
        public bool Event11Complete { get { return event11!=null && event11.Finished && (event11.State()[0xcd6]&8)!=0; } }
        public bool Event10Complete { get { return event10!=null && event10.Finished; } }
        // The retained adapter clock starts24; only verified source-return owners advance it.
        private byte cityTime=24;
        // B81A local[bp-5] survives the complete facility callback; BAC6
        // returns this SAME rand3+2 to BC67/B390, not a fresh duration draw.
        public int PendingWildcardActivityDuration {get;private set;}
        // Source B81A local FB belongs to the OUTER facility, not child menus.
        // Retain provenance across child menus. Only the authenticated outer
        // terminal handoff publishes duration; calendar remains separate.
        public int PendingFacilityActivityDuration {get;private set;}
        public int PendingFacilityActivitySlot {get;private set;}
        public int PendingFacilityActivityEnteredTick {get;private set;}
        public int FacilityActivitySequence {get;private set;}
        private void RetainFacilityActivity(int draw)
        {
            if(draw<0||draw>=3)throw new ArgumentOutOfRangeException("draw");
            PendingFacilityActivityDuration=draw+2;
            PendingFacilityActivitySlot=walking.Facility;
            PendingFacilityActivityEnteredTick=cityTime;
            pendingActivityGeneration=portDayCycle==null?-1:portDayCycle.ActivityGeneration;
            FacilityActivitySequence++;
        }
        private byte[] ordinaryState;
        private JohnOrdinaryGreeting11Screen ordinaryScreen;
        private JohnFacility1MenuScreen ordinaryMenu;
        private int specialOrdinaryMenu;
        private JohnCountryInformationVisit countryInformation;
        private JohnPortSupportVisit portSupport;
        private JohnSlot8Visit slot8Visit;
        private JohnCrewDistributionVisit crewDistribution;
        private JohnCrewHireVisit crewHire;
        private JohnFacility1Row5Visit row5Visit;
        public JohnFacility1Row5Visit Row5Owner {get{return row5Visit;}}
        private JohnFacility1Row3Visit row3Visit;
        public JohnFacility1Row3Visit Row3Owner {get{return row3Visit;}}
        private JohnServiceVisit serviceVisit;
        public JohnServiceVisit ServiceOwner {get{return serviceVisit;}}
        public JohnServiceVisit.Phase? ServicePhase {get{return serviceVisit==null?(JohnServiceVisit.Phase?)null:serviceVisit.Stage;}}
        private JohnDrinkVisit drinkVisit;
        public JohnDrinkVisit.Phase? DrinkPhase {get{return drinkVisit==null?(JohnDrinkVisit.Phase?)null:drinkVisit.Stage;}}
        public int DrinkValue {get{return drinkVisit==null?0:drinkVisit.Value;}}
        public int DrinkMaximum {get{return drinkVisit==null?0:drinkVisit.Maximum;}}
        public JohnDrinkVisit DrinkOwner {get{return drinkVisit;}}
        public JohnCrewHireVisit.Phase? CrewHirePhase {get{return crewHire==null?(JohnCrewHireVisit.Phase?)null:crewHire.Stage;}}
        public int CrewHireMessage {get{return crewHire==null?-1:crewHire.Message;}}
        public int CrewHireValue {get{return crewHire==null?0:crewHire.Value;}}
        public int CrewHireMaximum {get{return crewHire==null?0:crewHire.Maximum;}}
        public JohnCrewDistributionVisit.Phase? CrewDistributionPhase {get{return crewDistribution==null?(JohnCrewDistributionVisit.Phase?)null:crewDistribution.Stage;}}
        public int CrewDistributionValue {get{return crewDistribution==null?0:crewDistribution.Value;}}
        public int CrewDistributionMaximum {get{return crewDistribution==null?0:crewDistribution.Maximum;}}
        private int slot8RandomFrame=-1;
        private int Slot8MenuRandom(int maximum)
        {
            // One compatibility outer poll per rendered frame: Update idle and
            // subsequent OnGUI pointer dispatch share it, never two RNG draws.
            if(maximum!=100)throw new ArgumentOutOfRangeException("maximum");
            if(slot8RandomFrame==Time.frameCount)return 0;
            slot8RandomFrame=Time.frameCount;return careerRandom.Next(maximum);
        }
        private int nativeTrainingRandomFrame=-1;
        private int NativeTrainingRandom(int maximum)
        {
            // Match the established host selector convention: Update idle and
            // subsequent key/pointer dispatch share one outer rand100 poll.
            if(maximum==100){if(nativeTrainingRandomFrame==Time.frameCount)return 0;nativeTrainingRandomFrame=Time.frameCount;}
            return careerRandom.Next(maximum);
        }
        public bool TrainingPointerCaptured {get{return nativePort!=null&&nativePort.TrainingPointerCaptured;}}
        private int[] TrainingPointerPosition()
        {
            var viewport=new GameViewport(Screen.width,Screen.height,640,480,false);
            return new[]{(int)Math.Floor((Input.mousePosition.x-viewport.X)/viewport.Scale),(int)Math.Floor((Screen.height-Input.mousePosition.y-viewport.Y)/viewport.Scale)-40};
        }
        public bool TrainingPointer(int x,int y,bool down,bool right,bool held)
        {
            if(nativePort==null||!nativePort.TrainingChoice||SystemMenuOpen||ParentMenuInputBlocked)return false;
            bool wasCaptured=TrainingPointerCaptured;
            if(wasCaptured&&right)return false; // right cannot terminate a left-owned inner loop
            bool changed=nativePort.PointerTraining(currentIndices,x,y-40,down,right,held,DriverMicroseconds());ordinaryState=nativePort.State();
            if(!nativePort.TrainingPointerCaptured&&(wasCaptured||down||right||nativePort.TrainingRestoring))parentMenuCompletionFrame=Time.frameCount;
            if(changed)Upload(currentIndices);return changed;
        }
        private bool slot8PhysicalPointerCapture;
        public bool Slot8PointerCaptured {get{return slot8Visit!=null&&slot8Visit.PointerCaptured;}}
        public JohnSlot8Visit.Phase? Slot8Phase {get{return slot8Visit==null?(JohnSlot8Visit.Phase?)null:slot8Visit.Stage;}}
        public int Slot8Message {get{return slot8Visit==null?-1:slot8Visit.Message;}}
        public int Slot8Value {get{return slot8Visit==null?0:slot8Visit.Value;}}
        public int Slot8Maximum {get{return slot8Visit==null?0:slot8Visit.Maximum;}}
        private JohnNativePortVisit nativePort;
        private JohnPortStorageVisit storageVisit;
        private JohnPortChatVisit portChat;
        public JohnPortChatVisit.Phase? PortChatPhase {get{return portChat==null?(JohnPortChatVisit.Phase?)null:portChat.Stage;}}
        public int PortChatActor {get{return portChat==null?-1:portChat.SelectedActor;}}
        public int PortChatInformationPort {get{return portChat==null?-1:portChat.InformationPort;}}
        public JohnPortChatHiringVisit PortChatHiring {get{return portChat==null?null:portChat.Hiring;}}
        public int PortChatTableWaits {get{return portChat==null?0:portChat.TableRestoreWaits;}}
        public int PortChatMenuWaits {get{return portChat==null?0:portChat.MenuRestoreWaits;}}
        public int PortChatPanelWaits {get{return portChat==null?0:portChat.PanelRestoreWaits;}}
        private JohnPortDailyInputs dailyInputs;
        private JohnPortDayCycle portDayCycle;
        private JohnPortActivityContinuation activityContinuation;
        private int pendingActivityGeneration=-1,completedActivitySequence;
        public bool PortActivityReturning {get{return activityContinuation!=null;}}
        public string PortActivityBlocker {get;private set;}
        public int CompletedFacilityActivities {get{return completedActivitySequence;}}
        public int ActivityCityRedraws {get;private set;}
        public int ActivityFirstRedrawTick {get;private set;}
        public int ActivitySecondRedrawTick {get;private set;}
        // B516 then BA11 B303, BC67's post-3343 return, then B390/B41A.
        // Latest child is explicit: never recover it through Slot7State precedence.
        private void BeginFacilityActivityReturn(byte[] latestChild,bool durationAlreadyPublished=false)
        {
            if(activityContinuation!=null||FacilityActivitySequence<=completedActivitySequence||pendingActivityGeneration<0)
                throw new InvalidOperationException("No unique completed outer facility activity");
            if(portDayCycle==null||portDayCycle.ActivityGeneration!=pendingActivityGeneration)
                throw new InvalidOperationException("Outer facility suspension generation changed");
            musicFacility=-1; // B516 city score, before either B303 callback.
            parentMenuCompletionFrame=Time.frameCount;ActivityCityRedraws=0;
            activityContinuation=new JohnPortActivityContinuation(latestChild,(byte)PendingFacilityActivityDuration,durationAlreadyPublished,portDayCycle,new JohnPortPaletteState(CityResource("john-port-palettes.bytes")),driverClock,delegate(byte[] ds){
                if(ActivityCityRedraws++==0)ActivityFirstRedrawTick=ds[0x535];else ActivitySecondRedrawTick=ds[0x535];
                ordinaryState=(byte[])ds.Clone();cityTime=ds[0x535];RefreshInformationClock();
                walking.FaceAfterFacilityReturn();currentIndices=walking.RenderFacilityReturn(baseIndices);
            },pendingActivityGeneration,true);
            ordinaryState=activityContinuation.State();cityTime=ordinaryState[0x535];
            palette=JohnPortPaletteState.DisplayRgb(ordinaryState);Upload(currentIndices);
            Debug.Log("JOHN_ACTIVITY_RETURN_BEGIN sequence="+FacilityActivitySequence+" generation="+pendingActivityGeneration+" duration="+PendingFacilityActivityDuration+"/latest-child/two-source-B303/no-new-duration-draw");
        }
        private void PollFacilityActivityReturn()
        {
            parentMenuCompletionFrame=Time.frameCount;
            if(PortActivityBlocker!=null)return;
            try
            {
                activityContinuation.Poll(DriverMicroseconds());ordinaryState=activityContinuation.State();cityTime=ordinaryState[0x535];
                palette=JohnPortPaletteState.DisplayRgb(ordinaryState);Upload(currentIndices);
                if(!activityContinuation.Finished)return;
                if(activityContinuation.ReturnedDay||activityContinuation.Interrupted)
                {
                    // Do not fabricate 63DF/calendar/next B41A while those
                    // enclosing host owners are not yet connected.
                    PortActivityBlocker=activityContinuation.ReturnedDay?"True B41A returned; outer calendar/next-cycle host pending":"B41A source interrupt returned";
                    Debug.LogError("JOHN_ACTIVITY_RETURN_LIMIT "+PortActivityBlocker);return;
                }
                if(activityContinuation.CalendarContinued)Debug.Log("JOHN_CALENDAR_CONTINUED source63DF/day="+ordinaryState[0x534]+"/CAD="+ordinaryState[0xcad]+"/same-inputs-generation/nextB332-complete");
                completedActivitySequence=FacilityActivitySequence;activityContinuation=null;
                RefreshInformationClock();currentIndices=walking.RenderFacilityReturn(baseIndices);Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;
                Debug.Log("JOHN_ACTIVITY_RETURN_COMPLETE sequence="+completedActivitySequence+" cursor="+portDayCycle.Cursor+"/real-fleet-weather-nextB332/sharedIRQ/ordinary-inmonth-calendar-if-returned");
            }
            catch(NotSupportedException e){PortActivityBlocker=e.Message;Debug.LogError("JOHN_ACTIVITY_RETURN_LIMIT "+e.Message);}
        }
        public int DailyFleetCursor {get{return portDayCycle==null?-1:portDayCycle.Cursor;}}
        public JohnPortDayCycle.Phase? DailyCyclePhase {get{return portDayCycle==null?(JohnPortDayCycle.Phase?)null:portDayCycle.Stage;}}
        private JohnPaletteTransition cityPaletteReturn;
        private JohnPaletteTransition accommodationBlack;
        private JohnWindowRestore parentMenuRestore;
        private int parentMenuResult,parentMenuCompletionFrame=-1;
        public bool ParentMenuRestoring {get{return parentMenuRestore!=null;}}
        public int ParentMenuRestoreWaits {get;private set;}
        private bool ParentMenuInputBlocked {get{return PortActivityBlocker!=null||PortActivityReturning||accommodationBlack!=null||cityPaletteReturn!=null||ParentMenuRestoring||(slot8Visit!=null&&slot8Visit.Restoring)||(crewDistribution!=null&&crewDistribution.Restoring)||(crewHire!=null&&crewHire.Busy)||(drinkVisit!=null&&drinkVisit.Busy)||(serviceVisit!=null&&serviceVisit.Busy)||(row3Visit!=null&&row3Visit.Restoring)||(nativePort!=null&&nativePort.TrainingRestoring)||(row5Visit!=null&&(row5Visit.Busy||row5Visit.Blocker!=null))||parentMenuCompletionFrame==Time.frameCount;}}
        private bool BeginParentMenuRestore(int row)
        {
            if(row<0){Upload(currentIndices);return true;}
            parentMenuResult=row;ParentMenuRestoreWaits=0;
            parentMenuRestore=new JohnWindowRestore(ordinaryMenu.RestoreTarget(currentIndices),480,ordinaryMenu.RestoreTop,ordinaryMenu.RestoreWidth,ordinaryMenu.RestoreHeight,(ordinaryState[0xca4]&1)!=0,driverClock);
            Upload(currentIndices);return true;
        }
        public JohnPortStorageVisit.Phase? StoragePhase {get{return storageVisit==null?(JohnPortStorageVisit.Phase?)null:storageVisit.Stage;}}
        public bool NativePortOpen {get{return OrdinaryOpen&&nativePort!=null;}}
        public JohnCountryInformationVisit.Phase? CountryInformationPhase {get{return countryInformation==null?(JohnCountryInformationVisit.Phase?)null:countryInformation.Stage;}}
        public int CountryInformationMessage {get{return countryInformation==null?-1:countryInformation.Message;}}
        private JohnOrdinarySlot1Entry ordinaryEntry;
        private JohnSlot5BlockedVisit slot5Blocked;
        public bool Slot5BlockedOpen {get{return OrdinaryOpen&&slot5Blocked!=null;}}
        public bool OrdinaryOpen {get;private set;}
        public bool OrdinaryNotice {get;private set;}
        public bool OrdinaryWaiting {get{return OrdinaryOpen&&(row3Visit!=null?row3Visit.Waiting:serviceVisit!=null?serviceVisit.Stage==JohnServiceVisit.Phase.Wait||serviceVisit.Stage==JohnServiceVisit.Phase.Inventory&&serviceVisit.InventoryOwner.Stage==JohnInventoryGiftVisit.Phase.Wait||serviceVisit.Stage==JohnServiceVisit.Phase.Appointment&&serviceVisit.AppointmentOwner.Stage==JohnServiceAppointmentVisit.Phase.Wait:drinkVisit!=null?drinkVisit.EventOwner!=null&&drinkVisit.EventOwner.Stage==JohnDrinkEventVisit.Phase.Wait:crewHire!=null?crewHire.Stage==JohnCrewHireVisit.Phase.Wait:storageVisit!=null?storageVisit.Stage!=JohnPortStorageVisit.Phase.Menu:nativePort!=null?nativePort.WaitingHint||nativePort.TrainingWaiting:slot5Blocked!=null?slot5Blocked.Waiting:ordinaryScreen!=null&&ordinaryScreen.Waiting);}}
        public int OrdinarySelection {get{return row5Visit!=null?row5Visit.Selection:crewDistribution!=null?crewDistribution.Selection:slot8Visit!=null?slot8Visit.Selection:portChat!=null?portChat.Selection:storageVisit!=null?storageVisit.Selection:nativePort!=null?nativePort.Selection:countryInformation!=null?countryInformation.Selection:ordinaryMenu==null?-1:ordinaryMenu.Selection;}}
        private JohnInformationAsciiFallback informationAscii;
        private JohnInformationPortName informationPortName;
        private void RefreshInformationClock()
        {
            JohnInformationClock.Draw(baseIndices,cityTime,informationAscii.Glyph);
            byte[] state=Slot7State??initializedState;
            if(state!=null)
            {
                JohnInformationNumbers.Draw(baseIndices,state,informationAscii.Glyph);
                JohnInformationNumbers.DrawCalendar(baseIndices,state,informationAscii.Glyph);
                JohnMoneyDisplay.Draw(baseIndices,BitConverter.ToUInt32(state,0x12ae),delegate(byte ch){return informationAscii.Glyph(ch);});
                if(informationPortName==null)informationPortName=new JohnInformationPortName(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity/john-information-port0.bytes")));
                informationPortName.Draw(baseIndices,state);
            }
        }
        public bool Event09Complete { get { return event09!=null && event09.Finished; } }
        public uint Money { get { var state=Slot7State;return state==null?0:(uint)(state[0x12ae]|state[0x12af]<<8|state[0x12b0]<<16|state[0x12b1]<<24); } }
        public bool Slot7Complete { get { return slot7!=null && slot7.Finished; } }
        public byte[] Slot7State { get { return ordinaryState!=null?(byte[])ordinaryState.Clone():portBlock!=null?portBlock.State():tradePurchaseSnapshot!=null?tradePurchaseSnapshot.State():tradeEntry!=null?tradeEntry.State():event11!=null?event11.State():event10!=null?event10.State():event09!=null?event09.State():slot7==null?null:slot7.State(); } }
        public bool StoryOpen { get { return (initialFacility!=null&&!initialFacility.Finished) || (wildcardFacility!=null&&!wildcardFacility.Finished) || slot1Message3F || (portBlock!=null && !portBlock.Finished) || (event11!=null && !event11.Finished) || (event10!=null && !event10.Finished) || (event09!=null && !event09.Finished) || slot7Revisit || (slot7!=null && !slot7.Finished) || (firstVisit!=null && !firstVisit.Finished); } }
        public int StoryMessage { get { return initialFacility!=null&&!initialFacility.Finished?initialFacility.Message:wildcardFacility!=null&&!wildcardFacility.Finished?wildcardFacility.Message:slot1Message3F?0x3f:portBlock!=null && !portBlock.Finished?portBlock.Message:event11!=null && !event11.Finished?event11.Message:event10!=null && !event10.Finished?event10.Message:event09!=null && !event09.Finished?event09.Message:slot7Revisit?0:slot7!=null && !slot7.Finished?slot7.Message:StoryOpen?firstVisit.PendingMessage:-1; } }
        private int contactCounter=10;
        public bool DialogueOpen { get { return dialogue!=null && dialogue.IsOpen; } }
        public int PlayerX { get { return walking.X; } }
        public int PlayerY { get { return walking.Y; } }
        public int PlayerFacing { get { return walking.Facing; } }
        private byte[] baseIndices, palette;
        private float nextStep;
        private bool diagnostic;
        private SeaPrototype sourceFrontend;
        public NewGameRequest Selection { get; private set; }
        public bool IsReady { get; private set; }
        public static OriginalJohnCityPlayer Begin(NewGameRequest request, SeaPrototype frontend)
        {
            if(request==null || request.CharacterSlot!=0)throw new ArgumentException("Only John's recovered initial city is implemented.","request");
            if(frontend==null)throw new ArgumentNullException("frontend");
            var existing=FindObjectOfType<OriginalJohnCityPlayer>();
            if(existing!=null)throw new InvalidOperationException("A starting city is already active.");
            var city=new GameObject("John new-game city").AddComponent<OriginalJohnCityPlayer>();
            city.Selection=request;city.sourceFrontend=frontend;city.careerRandom=frontend.CareerRandom;
            // Keep the source request Uninitialized: rendering a city is not full original initialization.
            return city;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallDiagnostic()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sea2JohnCity")<0)return;
            foreach(var front in FindObjectsOfType<SeaPrototype>())front.enabled=false;
            new GameObject("Original John starting city").AddComponent<OriginalJohnCityPlayer>().diagnostic=true;
        }
        private void Start()
        {
            try
            {
                byte[] data=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-start-city.bytes"));
                using(var hash=SHA256.Create())
                    if(BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant()!=BankSha)
                        throw new InvalidDataException("John city bank identity.");
                if(data.Length!=307256 || System.Text.Encoding.ASCII.GetString(data,0,8)!="S2JCITY1")
                    throw new InvalidDataException("John city bank format.");
                expected=new Color32[640*480];
                for(int y=0;y<480;y++)for(int x=0;x<640;x++)
                {
                    int index=data[8+y*640+x];if(index>=16)throw new InvalidDataException("Palette index.");
                    int p=8+307200+index*3;
                    expected[(479-y)*640+x]=new Color32(data[p],data[p+1],data[p+2],255);
                }
                baseIndices=new byte[307200];Array.Copy(data,8,baseIndices,0,307200);
                palette=new byte[48];Array.Copy(data,307208,palette,0,48);
                informationAscii=new JohnInformationAsciiFallback(CityResource("windows-information-ascii.bytes"),true);
                RefreshInformationClock();
                walking=new JohnCityWalking(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-walking.bytes")));
                walking.LoadDirectionalSprites(CityResource("john-directional-sprites.bytes"));
                people=new JohnCityPeople(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-npcs.bytes")));
                walking.PaintPeople=delegate(byte[] canvas,int vx,int vy){if(cityTime>=12&&cityTime<60)people.Paint(canvas,vx,vy);};
                if(careerRandom!=null)
                {
                    InitializationEntryRandom=careerRandom.State;
                    initializedState=new JohnSlot7Event(CityResource("john-slot7-event.bytes")).State();
                    // Source67F7-6808 publishes DATA1 entry5 BD7E; entry4
                    // supplies private mutable C96 routes, never reload perday.
                    dailyInputs=new JohnPortDailyInputs(CityResource("john-port-daily-inputs.bytes"));
                    initializedState=dailyInputs.InitializeCount(initializedState);
                    Debug.Log("JOHN_DAILY_INPUTS sourceDATA1entry4-5/count="+dailyInputs.Count+"/privateMutableRoutes/noRNG; NOT daily-owner integration");
                    JohnInitialEntryFields.BeforeRandom(initializedState);
                    InitializationDraws=JohnNewGameRandomization.Apply(initializedState,careerRandom);
                    JohnInitialEntryFields.CopyClock(initializedState);
                    JohnInitialEntryFields.PublishInitialCityDetails(initializedState);
                    // First B41A iteration: local=CAD24, publish535, A171
                    // BEFORE B332/BC67 allows any interactive city activity.
                    // Reuse the career RNG, not a post-sleep replacement draw.
                    uint weatherEntry=careerRandom.State;
                    initializedState=dailyInputs.Weather().Apply(initializedState,careerRandom.Next);
                    Debug.Log("JOHN_INITIAL_DAILY_WEATHER B41A-B46D-A171/beforeInteractiveActivity/sharedRNG="+weatherEntry.ToString("x8")+"-"+careerRandom.State.ToString("x8")+"/CB1="+initializedState[0xcb1]+"/CB2="+initializedState[0xcb2]+"; NOT fullB332-or-day-end");
                    // City-ready is the completed 8C53/8DA0->99E8 endpoint,
                    // not an invented pre-fade palette or facility transition.
                    var portPalettes=new JohnPortPaletteState(CityResource("john-port-palettes.bytes"));
                    initializedState=portPalettes.CompleteInitialCity(initializedState);
                    // First B332 prefix, not a fabricated later activity return:
                    // FEA9914 at tick24 selects existing A50C and publishes1.
                    // Both99E8 calls see this already-completed identical target.
                    var firstActivityEntry=new JohnPortActivityEntry(initializedState,portPalettes,driverClock);
                    firstActivityEntry.Poll(0);
                    if(!firstActivityEntry.Finished||firstActivityEntry.SinglePassWaits!=0||firstActivityEntry.ConvergenceWaits!=0)
                        throw new InvalidDataException("First B332 completed city target must require no palette IRQ wait");
                    initializedState=firstActivityEntry.State();
                    // Persistent B41A stack-local provenance starts HERE, not
                    // reconstructed later from an already-partial535 snapshot.
                    portDayCycle=new JohnPortDayCycle(initializedState,dailyInputs,careerRandom.Next);
                    Debug.Log("JOHN_DAILY_CYCLE firstB332-suspension/cursor24/privateMutableInputs/sharedCareerRNG/no-reconstruction; terminal-activity-resume-pending");
                    Debug.Log("JOHN_INITIAL_ACTIVITY B332-FEA9914/A4AA0-to1/targetA50C-already-current/no-extra-RNG-or-wait; NOT repeated-B332-or-day-end");
                    byte[] sourceRgb=JohnPortPaletteState.DisplayRgb(initializedState);
                    for(int i=0;i<48;i++)if(sourceRgb[i]!=palette[i])throw new InvalidDataException("Original completed city palette does not match source city raster");
                    palette=sourceRgb;
                    Debug.Log("JOHN_CITY_PALETTE completed8DA0-99CE/source-currentBCD6-equals-target8C36/A50C/invert0; NOT first-fade timing or complete world initialization");
                    RefreshInformationClock();
                    careerLog=JohnTradeLog.BeginNewGame();
                    Debug.Log("JOHN_RANDOM_HANDOFF same owner/init draws="+InitializationDraws+" entry="+InitializationEntryRandom.ToString("x8")+" after="+careerRandom.State.ToString("x8")+"; source consumers, modern logical poll cadence; full initialization remains partial");
                }
                dialogue=new JohnCityDialogue(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-dialogue-ui.bytes")),
                    new JohnCityMessages(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity","john-city-messages.bytes"))));
                byte[] initial=walking.Render(baseIndices);currentIndices=initial;
                for(int y=0;y<480;y++)for(int x=0;x<640;x++)
                {
                    int p=initial[y*640+x]*3;
                    expected[(479-y)*640+x]=new Color32(palette[p],palette[p+1],palette[p+2],255);
                }
                image=new Texture2D(640,480,TextureFormat.RGBA32,false);
                image.filterMode=FilterMode.Point;image.wrapMode=TextureWrapMode.Clamp;
                image.SetPixels32(expected);image.Apply(false,false);
                IsReady=true;
                if(sourceFrontend!=null)sourceFrontend.enabled=false;
                Debug.Log("JOHN_CITY_READY map=0 family=0 viewport=42,54 playerCell=54,68 stablePalette=2 conditionalSprite=C80; normal shared RNG/init/active NPC tail connected; cardinal side-slide connected; animation/special placement/world init remain partial; diagnostic standalone has no career owner");
                if(diagnostic)StartCoroutine(Capture());
            }
            catch(Exception e){Debug.LogError("JOHN_CITY_FAILED "+e.Message);if(diagnostic)Application.Quit(1);enabled=false;}
        }
        // A nonzero city key shares the original ordered hit scan with the pointer.
        // This does not emulate BIOS queue drain, typematic, or outer-poll RNG.
        public bool CityInput(int gameByte,int logicalX,int logicalY)
        {
            if(!IsReady||ParentMenuInputBlocked||SystemMenuOpen||OperationMenuOpen||OrdinaryOpen||TradeOpen||StoryOpen||DialogueOpen)return false;
            // Explicit interaction precedes pointer-hit shortcuts: facing an NPC
            // must not depend on where the desktop mouse happens to be parked.
            if((gameByte==32||gameByte==13)&&TryTalkToNpc())return true;
            int hit=JohnPortInput.Hit(gameByte,logicalX,logicalY);
            if(hit<0)return false;
            if(hit>=8)return OpenOperationMenu(hit-8);
            int direction=hit%4;
            TryCityStep(direction==1?1:direction==3?-1:0,direction==0?-1:direction==2?1:0);
            nextStep=Time.unscaledTime+0.14f;
            return true;
        }
        private bool PointerCityInput(int gameByte)
        {
            var viewport=new GameViewport(Screen.width,Screen.height,640,480,false);
            double x,y;
            bool inside=viewport.TryToLogical(Input.mousePosition.x,Screen.height-Input.mousePosition.y,out x,out y);
            return CityInput(gameByte,inside?(int)Math.Floor(x):-32768,inside?(int)Math.Floor(y):-32768);
        }
        private void Update()
        {
            if(!IsReady)return;
            driverClock.Synchronize(DriverMicroseconds());
            if(ProtagonistInformationOpen&&protagonistWait.Poll(currentIndices,DriverMicroseconds()))Upload(currentIndices);
            if(accommodationBlack!=null){PollAccommodationBlack();return;}
            if(activityContinuation!=null){PollFacilityActivityReturn();return;}
            if(PortActivityBlocker!=null)return;
            // Source slider owns a held-button inner loop. Physical capture
            // reconciles release even when OnGUI misses outside/focus-loss Up;
            // never sample the release position or dispatch a key that frame.
            // Title drag first restores its popup through the shared F1 owner;
            // let the existing exclusive restoration poll run before capture.
            if(TrainingPointerCaptured&&!nativePort.TrainingRestoring)
            {
                int[] point=TrainingPointerPosition();bool held=Application.isFocused&&Input.GetMouseButton(0);
                // Focus loss abandons this host capture outside both hit boxes;
                // it must not turn a stale position over Yes into confirmation.
                TrainingPointer(Application.isFocused?point[0]:-1,Application.isFocused?point[1]+40:-1,false,false,held);
                if(!held)parentMenuCompletionFrame=Time.frameCount;
                return;
            }
            if(Slot8PointerCaptured)
            {
                if(slot8PhysicalPointerCapture&&(!Application.isFocused||!Input.GetMouseButton(0))){OrdinaryPointer(0,0,false);slot8PhysicalPointerCapture=false;}
                return;
            }
            if(parentMenuRestore!=null){parentMenuRestore.Poll(currentIndices,DriverMicroseconds());ParentMenuRestoreWaits=parentMenuRestore.Waits;if(parentMenuRestore.Finished){ordinaryMenu.CompleteDeferredClose(currentIndices);parentMenuRestore=null;parentMenuCompletionFrame=Time.frameCount;CompleteOrdinaryMenuInput(parentMenuResult);}Upload(currentIndices);return;}
            if(slot8Visit!=null&&slot8Visit.Restoring){slot8Visit.Poll(currentIndices,DriverMicroseconds());PublishSlot8();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(slot8Visit!=null&&!SystemMenuOpen&&slot8Visit.Poll(currentIndices,DriverMicroseconds()))Upload(currentIndices);
            // Source3359 has distinct3343 release and332D fresh-activity boundaries.
            if(row5Visit!=null&&row5Visit.ReleaseInput(currentIndices,!Input.anyKey,DriverMicroseconds())){PublishRow5();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(row5Visit!=null&&row5Visit.Busy){row5Visit.Poll(currentIndices,DriverMicroseconds());PublishRow5();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(row5Visit!=null&&!SystemMenuOpen&&parentMenuCompletionFrame!=Time.frameCount&&row5Visit.Poll(currentIndices,DriverMicroseconds())){PublishRow5();Upload(currentIndices);}
            if(row3Visit!=null&&row3Visit.Restoring){row3Visit.Poll(currentIndices,0,DriverMicroseconds());PublishRow3();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(row3Visit!=null&&!SystemMenuOpen&&parentMenuCompletionFrame!=Time.frameCount&&row3Visit.Poll(currentIndices,0,DriverMicroseconds())){PublishRow3();Upload(currentIndices);}
            if(serviceVisit!=null&&serviceVisit.Busy){serviceVisit.Poll(currentIndices,DriverMicroseconds());PublishService();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(serviceVisit!=null&&!SystemMenuOpen&&serviceVisit.Poll(currentIndices,DriverMicroseconds())){PublishService();Upload(currentIndices);}
            if(drinkVisit!=null&&drinkVisit.Busy){drinkVisit.Poll(currentIndices,DriverMicroseconds());PublishDrink();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(drinkVisit!=null&&!SystemMenuOpen&&drinkVisit.Poll(currentIndices,DriverMicroseconds()))Upload(currentIndices);
            if(crewDistribution!=null&&crewDistribution.Restoring){crewDistribution.Poll(currentIndices,DriverMicroseconds());PublishCrewDistribution();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(crewHire!=null&&crewHire.Busy){crewHire.Poll(currentIndices,DriverMicroseconds());PublishCrewHire();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(crewHire!=null&&!SystemMenuOpen&&crewHire.Poll(currentIndices,DriverMicroseconds()))Upload(currentIndices);
            if(cityPaletteReturn!=null){cityPaletteReturn.Poll(DriverMicroseconds());ordinaryState=cityPaletteReturn.State();palette=JohnPortPaletteState.DisplayRgb(ordinaryState);Upload(currentIndices);parentMenuCompletionFrame=Time.frameCount;if(cityPaletteReturn.Finished)cityPaletteReturn=null;return;}
            if(storageVisit!=null&&storageVisit.Stage!=JohnPortStorageVisit.Phase.Menu&&storageVisit.Stage!=JohnPortStorageVisit.Phase.RefusalWait){PollStorageVisit();return;}
            if(storageVisit!=null&&storageVisit.Stage==JohnPortStorageVisit.Phase.RefusalWait&&!SystemMenuOpen)PollStorageVisit();
            if(nativePort!=null&&nativePort.TrainingRestoring){nativePort.PollTraining(currentIndices,0,DriverMicroseconds());ordinaryState=nativePort.State();parentMenuCompletionFrame=Time.frameCount;Upload(currentIndices);return;}
            if(nativePort!=null&&nativePort.TrainingOpen&&!SystemMenuOpen&&parentMenuCompletionFrame!=Time.frameCount){bool changed=nativePort.PollTraining(currentIndices,0,DriverMicroseconds());ordinaryState=nativePort.State();if(changed)Upload(currentIndices);}
            if(nativePort!=null&&nativePort.WaitingHint&&!SystemMenuOpen&&nativePort.PollHint(currentIndices,DriverMicroseconds()))Upload(currentIndices);
            if(countryInformation!=null&&(countryInformation.Stage==JohnCountryInformationVisit.Phase.SelectorRestore||countryInformation.Stage==JohnCountryInformationVisit.Phase.ConfirmationRestore))
            {
                // Source44C4 has not returned the selected row yet. Do not open
                // F10, poll facility input/RNG, or reuse final-frame Enter below.
                if(!SystemMenuOpen){countryInformation.PollWait(currentIndices,DriverMicroseconds());PublishCountryInformation();Upload(currentIndices);}
                return;
            }
            if(countryInformation!=null&&!SystemMenuOpen&&countryInformation.PollWait(currentIndices,DriverMicroseconds()))Upload(currentIndices);
            if(Input.GetKeyDown(KeyCode.F10)){if(SystemMenuOpen)CloseSystemMenu();else OpenSystemMenu();return;}
            if(SystemMenuOpen)
            {
                int key=Input.GetKeyDown(KeyCode.Escape)?27:Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)?13:Input.GetKeyDown(KeyCode.Y)?89:Input.GetKeyDown(KeyCode.N)?78:Input.GetKeyDown(KeyCode.Q)?81:0;
                if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Tab))key=9;
                if(key!=0)SystemKey(key);return;
            }
            if(portChat!=null)
            {
                // One5A24 poll per host frame, including idle0. Never also run
                // ordinary-key/idle RNG below, nor consume final796D-frame input.
                int chatKey=Input.GetKeyDown(KeyCode.Escape)?27:Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)?13:Input.GetKeyDown(KeyCode.UpArrow)?30:Input.GetKeyDown(KeyCode.DownArrow)?31:Input.GetKeyDown(KeyCode.LeftArrow)?29:Input.GetKeyDown(KeyCode.RightArrow)?28:Input.GetKeyDown(KeyCode.Alpha0)||Input.GetKeyDown(KeyCode.Keypad0)?48:0;
                PollPortChat(chatKey);return;
            }
            if(OperationMenuOpen)
            {
                int key=Input.GetKeyDown(KeyCode.Escape)?27:Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)?13:Input.GetKeyDown(KeyCode.Alpha0)||Input.GetKeyDown(KeyCode.Keypad0)?48:Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.Keypad8)||Input.GetKeyDown(KeyCode.Alpha8)?30:Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Keypad2)||Input.GetKeyDown(KeyCode.Alpha2)?31:Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Keypad6)||Input.GetKeyDown(KeyCode.Alpha6)?28:Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.Keypad4)||Input.GetKeyDown(KeyCode.Alpha4)?29:0;
                if(key!=0)OperationKey(key);return;
            }
            if(OrdinaryOpen)
            {
                if(slot8Visit!=null||crewDistribution!=null||crewHire!=null||drinkVisit!=null||serviceVisit!=null||row3Visit!=null||row5Visit!=null)
                {
                    bool crewNumeric=(row5Visit!=null&&row5Visit.Numeric)||(drinkVisit!=null&&drinkVisit.Stage==JohnDrinkVisit.Phase.Quantity)||(crewDistribution!=null&&crewDistribution.Stage==JohnCrewDistributionVisit.Phase.Quantity)||(crewHire!=null&&crewHire.Stage==JohnCrewHireVisit.Phase.Quantity);
                    int key=Input.GetKeyDown(KeyCode.Escape)?27:Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)?13:0;
                    if(crewNumeric||(slot8Visit!=null&&slot8Visit.Stage==JohnSlot8Visit.Phase.Quantity))
                    {
                        for(int digit=0;digit<=9;digit++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+digit))||Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0+digit)))key=48+digit;
                        if(Input.GetKeyDown(KeyCode.Comma))key=44;
                        if(Input.GetKeyDown(KeyCode.Period)&&Input.GetKey(KeyCode.LeftShift))key=62;
                        if(Input.GetKeyDown(KeyCode.Slash)&&Input.GetKey(KeyCode.LeftShift))key=63;
                        // Keep typed operators separate from navigation/Space ACK.
                        //542E period normalizes to '=' in the source calculator.
                        string numericText=Input.inputString;
                        if(!string.IsNullOrEmpty(numericText)&&"0123456789*/+-,=>?.".IndexOf(numericText[0])>=0)key=numericText[0];
                        if(Input.GetKeyDown(KeyCode.KeypadMultiply))key=42;
                        if(Input.GetKeyDown(KeyCode.KeypadDivide))key=47;
                        if(Input.GetKeyDown(KeyCode.KeypadPlus))key=43;
                        if(Input.GetKeyDown(KeyCode.KeypadMinus))key=45;
                        if(Input.GetKeyDown(KeyCode.KeypadEquals)||Input.GetKeyDown(KeyCode.KeypadPeriod))key=61;
                    }
                    else if(Input.GetKeyDown(KeyCode.Space))key=13;
                    else if(Input.GetKeyDown(KeyCode.UpArrow))key=30;
                    else if(Input.GetKeyDown(KeyCode.DownArrow))key=31;
                    else if(Input.GetKeyDown(KeyCode.LeftArrow))key=29;
                    else if(Input.GetKeyDown(KeyCode.RightArrow))key=28;
                    else if(Input.GetKeyDown(KeyCode.Alpha0)||Input.GetKeyDown(KeyCode.Keypad0))key=48;
                    //542E blocks for actual numeric input. An idle Unity frame
                    // is not a returned NUL key (which clears5597's operator flag).
                    if(key!=0||(slot8Visit!=null&&slot8Visit.Stage==JohnSlot8Visit.Phase.Menu)||(crewDistribution!=null&&!crewNumeric)||(crewHire!=null&&!crewNumeric))OrdinaryKey(key);return;
                }
                int k=Input.GetKeyDown(KeyCode.Escape)?27:Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)?13:Input.GetKeyDown(KeyCode.UpArrow)?30:Input.GetKeyDown(KeyCode.DownArrow)?31:Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.Keypad4)?29:Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Keypad6)?28:Input.GetKeyDown(KeyCode.Alpha0)||Input.GetKeyDown(KeyCode.Keypad0)?48:-1;
                if(k<0&&storageVisit!=null&&storageVisit.Stage==JohnPortStorageVisit.Phase.RefusalWait&&!string.IsNullOrEmpty(Input.inputString))k=Input.inputString[0];
                if(k>=0)OrdinaryKey(k);return;
            }
            if(!TradeOpen&&!StoryOpen&&!DialogueOpen)
            {
                if(Input.GetKeyDown(KeyCode.Escape)){OpenSystemMenu();return;}
            }
            if(TradeOpen)
            {
                int ascii=Input.GetKeyDown(KeyCode.Escape)?27:Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)?48:(Input.GetKeyDown(KeyCode.Return)||(Input.GetKeyDown(KeyCode.Space)&&BuyStage!=JohnBuyFlowStage.Quantity&&BuyStage!=JohnBuyFlowStage.HagglingOffer))?13:0;
                if(ascii==0)
                {
                    if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.Keypad8)||Input.GetKeyDown(KeyCode.Alpha8))ascii=0x1e;
                    else if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Keypad2)||Input.GetKeyDown(KeyCode.Alpha2))ascii=0x1f;
                    else if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.Keypad4)||Input.GetKeyDown(KeyCode.Alpha4))ascii=0x1d;
                    else if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Keypad6)||Input.GetKeyDown(KeyCode.Alpha6))ascii=0x1c;
                    else if(Input.GetKeyDown(KeyCode.KeypadEnter))ascii=13;
                }
                if(BuyStage==JohnBuyFlowStage.Quantity||BuyStage==JohnBuyFlowStage.HagglingOffer)
                {
                    // Direct5597 input owns digits, not menu navigation/cancel.
                    for(int digit=0;digit<=9;digit++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+digit))||Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0+digit)))ascii=48+digit;
                    if(Input.GetKeyDown(KeyCode.Comma))ascii=44;
                    if(Input.GetKeyDown(KeyCode.Period)&&Input.GetKey(KeyCode.LeftShift))ascii=62;
                    if(Input.GetKeyDown(KeyCode.Slash)&&Input.GetKey(KeyCode.LeftShift))ascii=63;
                }
                PollTradeMenu(Input.GetMouseButton(0),Input.GetMouseButtonDown(0),ascii);return;
            }
            if(StoryOpen)
            {
                if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))AdvanceStory(13);
                else if(Input.GetKeyDown(KeyCode.Escape))AdvanceStory(27);
                else if(Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))AdvanceStory(48);
                return;
            }
            if(DialogueOpen)
            {
                if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))CloseDialogue(13);
                else if(Input.GetKeyDown(KeyCode.Escape))CloseDialogue(27);
                else if(Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))CloseDialogue(48);
                return;
            }
            if(AutomaticWalkingInput)
            {
                int function=Input.GetKeyDown(KeyCode.F1)?0x16:Input.GetKeyDown(KeyCode.F2)?0x14:Input.GetKeyDown(KeyCode.F3)?0x02:Input.GetKeyDown(KeyCode.F4)?0x19:0;
                if(function!=0){PointerCityInput(function);return;}
                string typed=Input.inputString;
                for(int i=0;i<typed.Length;i++)if(typed[i]!=0){PointerCityInput(typed[i]);return;}
                if(Input.GetKeyDown(KeyCode.KeypadEnter)){PointerCityInput(13);return;}
            }
            if(!AutomaticWalkingInput || Time.unscaledTime<nextStep)return;
            int dx=0,dy=0;
            if(Input.GetKey(KeyCode.UpArrow))dy=-1;
            else if(Input.GetKey(KeyCode.RightArrow))dx=1;
            else if(Input.GetKey(KeyCode.DownArrow))dy=1;
            else if(Input.GetKey(KeyCode.LeftArrow))dx=-1;
            nextStep=Time.unscaledTime+0.14f;
            if(dx==0 && dy==0)TryCityIdleStep();
            else PointerCityInput(dy<0?30:dx>0?28:dy>0?31:29);
        }
        public bool TryCityIdleStep()
        {
            if(!IsReady || ParentMenuInputBlocked || cityPaletteReturn!=null || SystemMenuOpen || OperationMenuOpen || DialogueOpen || StoryOpen || TradeOpen || OrdinaryOpen || careerRandom==null)return false;
            // Original1BA8F..1BADE: two60E0 draws cancel phase XOR, then6269(FFFF).
            // No player displacement, contact cooldown, facility entry, or time advancement.
            // Uses the existing modern0.14s input cadence, not a claimed original PIT rate.
            people.Advance(cityTime,walking.ViewX,walking.ViewY,walking.X,walking.Y,careerRandom.Next,walking.TerrainAllows);
            currentIndices=walking.Render(baseIndices);Upload(currentIndices);IdleCityPolls++;
            return true;
        }
        public bool TryCityStep(int dx,int dy)
        {
            if(!IsReady || ParentMenuInputBlocked || cityPaletteReturn!=null || SystemMenuOpen || OperationMenuOpen || DialogueOpen || StoryOpen || TradeOpen || OrdinaryOpen || Math.Abs(dx)+Math.Abs(dy)!=1)return false;
            // Only an aligned NPC is a face-in-place request. A diagonal 3x3
            // footprint must retain the source side probes, not freeze movement.
            if(people.FacingContact(walking.X,walking.Y,dx,dy,cityTime))
            {
                walking.TurnInPlace(dx,dy);
                currentIndices=walking.Render(baseIndices);Upload(currentIndices);
                return false;
            }
            int contact;
            bool admitted=walking.SolveCardinal(dx,dy,ref contactCounter,(x,y)=>people.Contact(x,y,cityTime),out contact,false);
            if(!admitted)return false;
            // Source AX1 admits the common tail, even without displacement.
            // NPC update precedes outer facility admission and Y+1.
            if(careerRandom!=null)people.Advance(cityTime,walking.ViewX,walking.ViewY,walking.X,walking.Y,careerRandom.Next,walking.TerrainAllows);
            currentIndices=walking.Render(baseIndices);
            return CompleteCityStep();
        }
        public bool TryTalkToNpc()
        {
            if(!IsReady||ParentMenuInputBlocked||SystemMenuOpen||OperationMenuOpen||DialogueOpen||StoryOpen||TradeOpen||OrdinaryOpen)return false;
            int direction=walking.Facing;
            int contact=people.Contact(walking.X+(direction==1?1:direction==3?-1:0),walking.Y+(direction==0?-1:direction==2?1:0),cityTime);
            if(contact==0)return false;
            // Read the live target on each press; no remembered NPC, forced clock,
            // shared cooldown reset, displacement or RNG poll.
            byte[] npcState=Slot7State??initializedState;
                int id=npcState==null?-1:JohnCityMessages.SelectParameterFree(contact,npcState[0xcae],npcState[0x534]);
                LastNpcContact=contact;LastNpcMessage=-1;
                if(id>=0)dialogue.Open(currentIndices,id);
                else if(npcState!=null&&(contact==3||contact==4||contact==5||contact==7||contact==8))
                {
                    if(remainingNpcText==null)remainingNpcText=new JohnCityNpcText(CityResource("john-city-npc-remaining.bytes"));
                    byte[] raw=remainingNpcText.Resolve(contact,npcState,out id);
                    dialogue.Open(currentIndices,delegate(byte[] target){remainingNpcText.Draw(target,raw);});
                }
                if(id>=0){LastNpcMessage=id;Upload(currentIndices);Debug.Log("JOHN_NPC_DIALOGUE contact="+contact+" message="+id.ToString("x")+" cell="+walking.X+","+walking.Y+" time="+cityTime+" counter="+contactCounter+"; explicit-facing-confirm/no movement tail");}
                else Debug.Log("JOHN_NPC_BRANCH_PENDING contact="+contact+"; no fabricated parameters/state");
                return id>=0;
        }
        private bool CompleteCityStep()
        {
            if(walking.Facility>=0)musicFacility=walking.Facility;
            // Source1B772 facility entry draw follows6269. Only the exercised
            // admitted facilities are covered; other business admission is pending.
            int entryDraw=-1;
            byte[] entranceState=Slot7State??initializedState;
            if(entranceState!=null&&(entranceState[0xcd6]&~0x90)==0&&(walking.Facility==1||walking.Facility==2||walking.Facility==3||walking.Facility==5||walking.Facility==9||walking.Facility==10))
            {if(careerRandom!=null){entryDraw=careerRandom.Next(3);RetainFacilityActivity(entryDraw);}BeginInitialFacility(walking.Facility,entranceState);return true;}
            if(walking.Facility==4||walking.Facility==6||walking.Facility==8){BeginWildcardFacility(entranceState);return true;}
            if(careerRandom!=null && (walking.Facility==0 || walking.Facility==1 || walking.Facility==2 || walking.Facility==7 || ((walking.Facility==3 || walking.Facility==5) && Event11Complete))){entryDraw=careerRandom.Next(3);RetainFacilityActivity(entryDraw);}
            if(walking.Facility==3 && Event11Complete && careerRandom!=null){BeginPortBlock(entryDraw);return true;}
            if(walking.Facility==5 && Event11Complete && careerRandom!=null){BeginSlot5Blocked();return true;}
            if(Event10Complete && !Event11Complete && (walking.Facility==2 || walking.Facility==7))
            {
                BeginEvent11(walking.Facility==7);return true;
            }
            if(Event11Complete && walking.Facility==2){walking.MoveBelowFacility(2);currentIndices=walking.Render(baseIndices);Upload(currentIndices);Debug.Log("JOHN_POST11_SLOT2_PENDING no replay");return true;}
            if(walking.Facility==1 && Slot7Complete && !Event09Complete)
            {
                BeginEvent09();return true;
            }
            if(Event09Complete && walking.Facility==7 && event10==null)
            {
                BeginEvent10();return true;
            }
            if(walking.Facility==1 && Event10Complete)
            { BeginOrdinarySlot1();return true; }
            if(Event09Complete && walking.Facility==1)
            {
                BeginSlot1Message3F();return true;
            }
            if(walking.Facility==7 && slot7==null)
            {
                BeginSlot7();return true;
            }
            if(walking.Facility==7 && Slot7Complete)
            {
                BeginSlot7Revisit();return true;
            }
            if(walking.Facility==0)
            {
                if(Event11Complete && careerRandom!=null){BeginNormalTrade(entryDraw);return true;}
                if(Slot7Complete)
                {
                    // Preserve progression; the next-state matcher/handler is not recovered yet.
                    int facility=walking.Facility;walking.MoveBelowFacility(facility);
                    currentIndices=walking.Render(baseIndices);Upload(currentIndices);
                    Debug.Log("JOHN_POST_SLOT7_BRANCH_PENDING facility="+facility+"; flag/ship/companion preserved, no initial-event replay or fabricated admission");
                    return true;
                }
                BeginFirstTradeVisit();return true;
            }
            if(walking.Facility==1 || walking.Facility==2)
            {
                // The bounded adapter admitted this covered entrance above; an
                // unsupported business branch must not leave us on its trigger.
                int pending=walking.Facility;walking.MoveBelowFacility(pending);
                currentIndices=walking.Render(baseIndices);Upload(currentIndices);
                Debug.Log("JOHN_FACILITY_HANDLER_PENDING slot="+pending+"; source return Y+1/no fabricated business");return true;
            }
            Upload(currentIndices);
            Debug.Log("JOHN_CITY_STEP cell="+walking.X+","+walking.Y+" facilitySlot="+walking.Facility+"; source cardinal/dual-side solver; full animation pending");
            return true;
        }
        private void BeginInitialFacility(int slot,byte[] retained)
        {
            byte[] bank=CityResource("john-facility-entrances.bytes");
            var visit=new JohnInitialFacilityVisit(CityResource("john-first-trade-event.bytes"),retained,cityTime,slot,bank,slot==9?CityResource("john-facility9-entrance.bytes"):null,slot==10?CityResource("john-facility10-entrance.bytes"):null);
            walking.MoveBelowFacility(slot);initialFacility=visit;ordinaryState=visit.State();
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));slot7Window.LoadFacilityEntrance(bank,slot);
            if(slot==9)slot7Window.LoadFacility9Glyphs(CityResource("john-facility9-entrance.bytes"));
            if(slot==10)slot7Window.LoadFacility10Glyphs(CityResource("john-facility10-entrance.bytes"));
            currentIndices=walking.Render(baseIndices);new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes")).DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);PrintInitialFacility();Upload(currentIndices);
            Debug.Log("JOHN_INITIAL_FACILITY_OPEN slot="+slot+" message="+visit.Message.ToString("x")+"/actual-source-entrance/no-eligibility-override");
        }
        private void PrintInitialFacility(){slot7Window.Print(currentIndices,initialFacility.Slot,initialFacility.Portrait,initialFacility.RawMessage(initialFacility.Message),Selection.GivenName,Selection.Surname);}
        private void BeginWildcardFacility(byte[] retained)
        {
            if(retained==null)return;int slot=walking.Facility;
            // B8D2 precedes8EBC/public admission/visit increment. Retain
            // ordering as well as value, even when current public work is RNG-free.
            PendingWildcardActivityDuration=0;
            if(careerRandom!=null){RetainFacilityActivity(careerRandom.Next(3));PendingWildcardActivityDuration=PendingFacilityActivityDuration;}
            byte[] state;
            if(slot==6)
            {
                state=(byte[])retained.Clone();state[0xde6]=state[0xde7]=0;
                state=new JohnPublicFacility6(state,cityTime).State();
            }
            else
            {
                var common=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"),retained);common.ExecutePublic();state=common.State();
            }
            int visits=(state[0xcba]|state[0xcbb]<<8)+1;state[0xcba]=(byte)visits;state[0xcbb]=(byte)(visits>>8);
            state[0xb876]=(byte)slot;
            wildcardFacility=new JohnWildcardEntrance(state,cityTime);ordinaryState=wildcardFacility.State();walking.MoveBelowFacility(slot);
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));byte[] bank=CityResource("john-facility-entrances.bytes");slot7Window.LoadFacilityEntrance(bank,slot);
            currentIndices=walking.Render(baseIndices);new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes")).DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);PrintWildcardFacility(bank);Upload(currentIndices);
            Debug.Log("JOHN_WILDCARD_FACILITY_OPEN slot="+slot+" message="+wildcardFacility.Message.ToString("x")+"/original-EB/no-career-RNG-substitute");
        }
        private void BeginSpecialOrdinaryMenu(int menuId)
        {
            var source=new JohnOrdinaryMenuResources(CityResource("john-ordinary-menus.bytes"));
            specialOrdinaryMenu=menuId;ordinaryScreen=null;ordinaryEntry=null;slot5Blocked=null;
            ordinaryMenu=new JohnFacility1MenuScreen(CityResource("john-dialogue-ui.bytes"),source.MenuRows,source.Glyph);
            if(menuId==4)
            {
                int value=careerRandom.Next(0x3fff)|0xc000;ordinaryState[0xbdc6]=(byte)value;ordinaryState[0xbdc7]=(byte)(value>>8);
            }
            OpenSpecialOrdinaryMenu();OrdinaryOpen=true;OrdinaryNotice=false;
            Debug.Log("JOHN_ORDINARY_SPECIAL_MENU id="+menuId+"/original-rows-and-disabled-mask/Esc-return/sleep-and-services-pending");
        }
        private int SpecialOrdinaryMask()
        {
            if(specialOrdinaryMenu!=4)return 0;
            for(int i=0;i<6;i++)if(ordinaryState[0x117a+32*i+10]==ordinaryState[0xcae])return 2;
            return 0;
        }
        private void OpenSpecialOrdinaryMenu(){ordinaryMenu.Open(currentIndices,specialOrdinaryMenu,false,SpecialOrdinaryMask());}
        private void PrintWildcardFacility(byte[] bank)
        {
            using(var r=new BinaryReader(new MemoryStream(bank,false))){r.ReadBytes(8);int n=r.ReadUInt16();r.ReadBytes(n*(15232+2));n=r.ReadUInt16();for(int i=0;i<n;i++){int id=r.ReadUInt16();byte[] raw=r.ReadBytes(r.ReadUInt16());if(id==wildcardFacility.Message){slot7Window.Print(currentIndices,wildcardFacility.Slot,wildcardFacility.Portrait,raw,Selection.GivenName,Selection.Surname);return;}}}throw new InvalidDataException("Wildcard message missing");
        }
        private void BeginSlot5Blocked()
        {
            walking.MoveBelowFacility(5);
            try
            {
                var visit=new JohnSlot5BlockedVisit(CityResource("john-slot5-blocked.bytes"),CityResource("john-dialogue-ui.bytes"),CityResource("john-trade-screen.bytes"),Slot7State,cityTime);
                byte[] c=walking.Render(baseIndices);visit.Draw(c,Selection==null?"约翰":Selection.GivenName);
                slot5Blocked=visit;ordinaryScreen=null;ordinaryMenu=null;ordinaryEntry=null;
                ordinaryState=visit.State();OrdinaryOpen=true;OrdinaryNotice=false;currentIndices=c;Upload(c);
                Debug.Log("JOHN_SLOT5_BLOCKED original SNR1.MES58/$n/C000/oneC7 thenF8return0; public AD10 clear; no forced admission");
            }
            catch(NotSupportedException e){currentIndices=walking.Render(baseIndices);Upload(currentIndices);Debug.Log("JOHN_SLOT5_PENDING "+e.Message);}
        }
        private void BeginOrdinarySlot1()
        {
            walking.MoveBelowFacility(1);
            try
            {
                var entry=new JohnOrdinarySlot1Entry(CityResource("john-first-trade-event.bytes"),Slot7State,cityTime);
                if(!entry.PortraitGreeting)throw new NotSupportedException("Only real initial greeting11 is integrated");
                var screen=new JohnOrdinaryGreeting11Screen(CityResource("john-ordinary-greeting11.bytes"),CityResource("john-dialogue-ui.bytes"),CityResource("john-trade-screen.bytes"));
                var resources=new JohnFacility1Resources(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Facility1Resources","facility1-resources.bytes")));
                var menu=new JohnFacility1MenuScreen(CityResource("john-dialogue-ui.bytes"),resources);
                byte[] c=walking.Render(baseIndices);screen.DrawFacility(c);screen.Begin(c,Selection==null?"约翰":Selection.GivenName);
                slot5Blocked=null;specialOrdinaryMenu=0;ordinaryEntry=entry;ordinaryScreen=screen;ordinaryMenu=menu;ordinaryState=entry.State();OrdinaryOpen=true;OrdinaryNotice=false;
                currentIndices=c;Upload(c);Debug.Log("JOHN_ORDINARY_SLOT1 greeting11/portrait61/real qualifiers2BDE+2BF1/public+John returns1; no forced eligibility");
            }
            catch(NotSupportedException e){currentIndices=walking.Render(baseIndices);Upload(currentIndices);Debug.Log("JOHN_ORDINARY_PENDING "+e.Message);}
        }
        public bool OrdinaryKey(int key)
        {
            // F10 suspends the facility owner; dismissing the system overlay must
            // not acknowledge its saved greeting, exit its menu, or close a notice.
            if(!OrdinaryOpen || SystemMenuOpen||ParentMenuInputBlocked||TrainingPointerCaptured)return false;
            if(row5Visit!=null){bool used=row5Visit.Key(currentIndices,key,DriverMicroseconds());PublishRow5();if(used)Upload(currentIndices);return used;}
            if(row3Visit!=null){bool wasWaiting=row3Visit.Waiting,wasTable=row3Visit.TableOpen;bool used=row3Visit.Poll(currentIndices,key,DriverMicroseconds());if(used&&(wasWaiting!=row3Visit.Waiting||wasTable!=row3Visit.TableOpen||row3Visit.Finished))parentMenuCompletionFrame=Time.frameCount;PublishRow3();if(used)Upload(currentIndices);return used;}
            if(serviceVisit!=null){bool used=serviceVisit.Key(currentIndices,key);PublishService();if(used)Upload(currentIndices);return used;}
            if(drinkVisit!=null){bool used=drinkVisit.Key(currentIndices,key);PublishDrink();if(used)Upload(currentIndices);return used;}
            if(crewHire!=null){bool used=crewHire.Key(currentIndices,key);PublishCrewHire();if(used)Upload(currentIndices);return used;}
            if(crewDistribution!=null){bool used=crewDistribution.Key(currentIndices,key);PublishCrewDistribution();if(used)Upload(currentIndices);return used;}
            if(slot8Visit!=null){bool used=slot8Visit.Key(currentIndices,key);PublishSlot8();if(used)Upload(currentIndices);return used;}
            if(portChat!=null)return PollPortChat(key);
            if(storageVisit!=null){if(!storageVisit.Key(currentIndices,key))return false;ordinaryState=storageVisit.State();Upload(currentIndices);return true;}
            if(nativePort!=null)
            {
                if(OrdinaryNotice){if(key!=13&&key!=27&&key!=48)return false;OrdinaryNotice=false;nativePort.ResumeMenu(currentIndices);ordinaryState=nativePort.State();Upload(currentIndices);return true;}
                bool wasWaiting=nativePort.TrainingWaiting;int result;if(!nativePort.Key(currentIndices,key,out result,DriverMicroseconds()))return false;if(wasWaiting&&!nativePort.TrainingWaiting)parentMenuCompletionFrame=Time.frameCount;CompleteNativePortInput(result);return true;
            }
            if(slot5Blocked!=null)
            {
                if(!slot5Blocked.Complete(currentIndices,key))return false;
                ordinaryState=slot5Blocked.State();slot5Blocked=null;OrdinaryOpen=false;
                BeginFacilityActivityReturn(ordinaryState);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(portSupport!=null)
            {
                if(!portSupport.Key(currentIndices,key))return false;
                if(portSupport.Finished){portSupport=null;OpenSpecialOrdinaryMenu();}
                Upload(currentIndices);return true;
            }
            if(countryInformation!=null)
            {
                bool used=false;try{used=countryInformation.Key(currentIndices,key);}finally{PublishCountryInformation();}
                return used;
            }
            if(OrdinaryNotice){if(key==13||key==27||key==48){OrdinaryNotice=false;return true;}return false;}
            if(ordinaryScreen!=null&&ordinaryScreen.Waiting)
            {
                if(!ordinaryScreen.Complete(currentIndices,key))return false;
                ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());Upload(currentIndices);return true;
            }
            int row;if(specialOrdinaryMenu==1||specialOrdinaryMenu==4){if(!ordinaryMenu.KeyDeferred(currentIndices,key,out row))return false;return BeginParentMenuRestore(row);}
            if(specialOrdinaryMenu==0&&(ordinaryMenu.Selection==0||ordinaryMenu.Selection==1||ordinaryMenu.Selection==2||ordinaryMenu.Selection==4)&&key==13){if(!ordinaryMenu.KeyDeferred(currentIndices,key,out row))return false;return BeginParentMenuRestore(row);}
            if(!ordinaryMenu.Key(currentIndices,key,out row))return false;
            return CompleteOrdinaryMenuInput(row);
        }
        // Original59D7->507E checks left OR right button without a text hit
        // rectangle. This acknowledgement must not fall through to menu input.
        public bool OrdinaryWaitMouse(int button)
        {
            if(!OrdinaryOpen||SystemMenuOpen||ParentMenuInputBlocked||OrdinaryNotice||(button!=0&&button!=1))return false;
            if(row5Visit!=null)
            {
                if(row5Visit.Stage==JohnFacility1Row5Visit.Phase.PoorWait)return OrdinaryKey(13);
                var opening=row5Visit.OpeningOwner;
                if(row5Visit.Stage!=JohnFacility1Row5Visit.Phase.Opening||opening==null||opening.Stage!=JohnRow5OpeningVisit.Phase.Round)return false;
                var blackjack=opening.RoundOwner;
                if(blackjack!=null)return (blackjack.Stage==JohnRow5BlackjackVisit.Phase.ResultWait||blackjack.Stage==JohnRow5BlackjackVisit.Phase.PoorWait||blackjack.Stage==JohnRow5BlackjackVisit.Phase.CommentWait)&&OrdinaryKey(13);
                var dice=opening.DiceOwner;
                return dice!=null&&(dice.Stage==JohnRow5DiceVisit.Phase.IntroWait||dice.Stage==JohnRow5DiceVisit.Phase.ResultWait||dice.Stage==JohnRow5DiceVisit.Phase.PoorWait||dice.Stage==JohnRow5DiceVisit.Phase.GainWait||dice.Stage==JohnRow5DiceVisit.Phase.LossWait)&&OrdinaryKey(13);
            }
            if(row3Visit!=null)return row3Visit.Waiting&&OrdinaryKey(13);
            if(serviceVisit!=null)return OrdinaryWaiting&&OrdinaryKey(13);
            if(drinkVisit!=null)return drinkVisit.EventOwner!=null&&drinkVisit.EventOwner.Stage==JohnDrinkEventVisit.Phase.Wait&&OrdinaryKey(13);
            if(crewHire!=null)return crewHire.Stage==JohnCrewHireVisit.Phase.Wait&&OrdinaryKey(13);
            if(slot8Visit!=null)return slot8Visit.Stage==JohnSlot8Visit.Phase.Wait&&OrdinaryKey(13);
            if(portChat!=null)return (portChat.Stage==JohnPortChatVisit.Phase.GreetingWait||portChat.Stage==JohnPortChatVisit.Phase.InformationWait||(portChat.Stage==JohnPortChatVisit.Phase.Hiring&&portChat.Hiring!=null&&(portChat.Hiring.Stage==JohnPortChatHiringVisit.Phase.PlayerWait||portChat.Hiring.Stage==JohnPortChatHiringVisit.Phase.ResponseWait)))&&OrdinaryKey(13);
            if(storageVisit!=null&&storageVisit.Stage==JohnPortStorageVisit.Phase.RefusalWait)return OrdinaryKey(13);
            if(nativePort!=null&&(nativePort.WaitingHint||nativePort.TrainingWaiting))return OrdinaryKey(13);
            if(countryInformation!=null&&countryInformation.Stage!=JohnCountryInformationVisit.Phase.Countries&&countryInformation.Stage!=JohnCountryInformationVisit.Phase.Confirmation&&countryInformation.Stage!=JohnCountryInformationVisit.Phase.Finished)return OrdinaryKey(13);
            return false;
        }
        public bool OrdinaryPointer(int x,int y,bool held)
        {
            if(!OrdinaryOpen||SystemMenuOpen||ParentMenuInputBlocked||slot8Visit==null)return false;
            bool used=slot8Visit.Pointer(currentIndices,x,y,held);
            if(!held)slot8PhysicalPointerCapture=false;
            if(used)Upload(currentIndices);return used;
        }
        // Logical bank coordinates, transformed from physical window by GameViewport.
        public bool OrdinaryClick(int x,int y)
        {
            if(!OrdinaryOpen || SystemMenuOpen || ParentMenuInputBlocked || OrdinaryWaiting || OrdinaryNotice)return false;
            if(row5Visit!=null||row3Visit!=null)return false;
            if(serviceVisit!=null){bool used=serviceVisit.Click(currentIndices,x,y);PublishService();if(used)Upload(currentIndices);return used;}
            if(drinkVisit!=null){if(drinkVisit.Stage!=JohnDrinkVisit.Phase.Quantity)return false;int key=JohnQuantityScreen.Hit(x,y);return key>=0&&OrdinaryKey(key);}
            if(crewHire!=null){if(crewHire.Stage!=JohnCrewHireVisit.Phase.Quantity)return false;int key=JohnQuantityScreen.Hit(x,y);return key>=0&&OrdinaryKey(key);}
            if(crewDistribution!=null){if(crewDistribution.Stage!=JohnCrewDistributionVisit.Phase.Quantity)return false;int key=JohnQuantityScreen.Hit(x,y);return key>=0&&OrdinaryKey(key);}
            if(slot8Visit!=null){bool used=slot8Visit.Click(currentIndices,x,y);PublishSlot8();if(used)Upload(currentIndices);return used;}
            if(portSupport!=null||portChat!=null)return false; // TABLE pointer adapter not yet admitted.
            if(storageVisit!=null){bool used=storageVisit.Click(currentIndices,x,y);ordinaryState=storageVisit.State();Upload(currentIndices);return used;}
            if(nativePort!=null){int result;if(!nativePort.Click(currentIndices,x,y,out result))return false;CompleteNativePortInput(result);return true;}
            if(countryInformation!=null){bool used=false;try{used=countryInformation.Click(currentIndices,x,y);}finally{PublishCountryInformation();}return used;}
            int row;if(specialOrdinaryMenu==1||specialOrdinaryMenu==4){if(!ordinaryMenu.ClickDeferred(currentIndices,x,y,out row))return false;return BeginParentMenuRestore(row);}
            if(specialOrdinaryMenu==0&&((y>=160&&y<200)||(y>=208&&y<224)||(y>=256&&y<272))){if(!ordinaryMenu.ClickDeferred(currentIndices,x,y,out row))return false;return BeginParentMenuRestore(row);}
            if(!ordinaryMenu.Click(currentIndices,x,y,out row))return false;
            return CompleteOrdinaryMenuInput(row);
        }
        private void BeginNativeInitialPort()
        {
            byte[] c=walking.Render(baseIndices);new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes")).DrawFacility(c);slot7Window.DrawPicture(c);
            var resources=new JohnNativePortResources(CityResource("john-native-port.bytes"));resources.LoadPrefix(CityResource("john-native-port-prefix.bytes"));
            try
            {
                nativeTrainingRandomFrame=-1;
                var visit=new JohnNativePortVisit(ordinaryState,c,CityResource("john-dialogue-ui.bytes"),resources,careerRandom.Next,driverClock,
                    delegate(byte[] ds,int[] actors){var training=JohnNativePortTrainingVisit.Create(ds,actors,CityResource,delegate(byte ch){return informationAscii.Glyph(ch);},resources,NativeTrainingRandom,driverClock);training.PointerPosition=TrainingPointerPosition;return training;});
                nativePort=visit;ordinaryState=visit.State();ordinaryScreen=null;ordinaryMenu=null;specialOrdinaryMenu=0;OrdinaryOpen=true;OrdinaryNotice=false;currentIndices=c;
                Debug.Log("JOHN_NATIVE_PORT_OPEN actual8993/source-training-entry/roster="+visit.RosterCount+"/MENU9-mask="+visit.DisabledMask+"/source-prefix-no-forced-eligibility/business-callbacks-pending");
            }
            catch(NotSupportedException e){Debug.Log("JOHN_NATIVE_PORT_PENDING "+e.Message);}
        }
        private void CompleteNativePortInput(int row)
        {
            ordinaryState=nativePort.State();
            if(nativePort.Finished){nativePort=null;OrdinaryOpen=false;OrdinaryNotice=false;BeginFacilityActivityReturn(ordinaryState);nextStep=Time.unscaledTime+0.14f;}
            else if(row==2){BeginStorageVisit();}
            else if(row>=0){OrdinaryNotice=true;Debug.Log("JOHN_NATIVE_PORT_CALLBACK_PENDING row="+row+"/no-fabricated-service");}
            Upload(currentIndices);
        }
        bool SameCurrentPalette(){byte[] target=new JohnPortPaletteState(CityResource("john-port-palettes.bytes")).CityTarget(cityTime);for(int i=0;i<48;i++)if(ordinaryState[0xbcd6+i]!=target[i])return false;return true;}
        private void BeginStorageVisit()
        {
            var resources=new JohnNativePortResources(CityResource("john-native-port.bytes"));resources.LoadStorage(CityResource("john-port-storage.bytes"));
            var ascii=new JohnInformationAsciiFallback(CityResource("windows-information-ascii.bytes"),true);
            try{storageVisit=new JohnPortStorageVisit(ordinaryState,currentIndices,CityResource("john-dialogue-ui.bytes"),resources,new JohnPortPaletteState(CityResource("john-port-palettes.bytes")),driverClock,delegate(byte c){return ascii.Glyph(c);});ordinaryState=storageVisit.State();Debug.Log("JOHN_STORAGE_OPEN source871B/actual-noactive-nostored/real-palette-F1/menu8/NOT-transfers-or-DOSphase");}
            catch(NotSupportedException e){OrdinaryNotice=true;Debug.Log("JOHN_STORAGE_PENDING "+e.Message);}
        }
        private void PollStorageVisit()
        {
            storageVisit.Poll(currentIndices,DriverMicroseconds());ordinaryState=storageVisit.State();palette=JohnPortPaletteState.DisplayRgb(ordinaryState);
            if(storageVisit.Stage==JohnPortStorageVisit.Phase.RedrawFacility)
            {
                currentIndices=walking.Render(baseIndices);new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes")).DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);storageVisit.CompleteFacilityRedraw();
            }
            if(storageVisit.Stage==JohnPortStorageVisit.Phase.Finished)
            {
                var resources=new JohnNativePortResources(CityResource("john-native-port.bytes"));var text=new JohnPostedQuoteScreen(CityResource("john-dialogue-ui.bytes"));text.DrawPortText(currentIndices,resources.Message(0x38),resources.Glyph,24,null);
                Debug.Log("JOHN_STORAGE_RETURN source871B/796D-strip-waits="+storageVisit.RestoreWaits+"/8EBC-black-redraw-99E8-complete/parentMENU9");storageVisit=null;nativePort.ResumeMenu(currentIndices,ordinaryState);ordinaryState=nativePort.State();
            }
            Upload(currentIndices);
        }
        private void BeginCountryInformation()
        {
            byte[] marker=CityResource("windows-country-marker.bytes");
            using(var h=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(h.ComputeHash(marker)).Replace("-","").ToLowerInvariant()!="ebcbe39530930b2d9d521c1a0a6afdd951d7aad2e0971a192eae1bf151d9a321")throw new InvalidDataException("Windows compatibility marker identity");
            countryInformation=new JohnCountryInformationVisit(ordinaryState,currentIndices,CityResource,delegate(byte ch){return ch==42?(byte[])marker.Clone():informationAscii.Glyph(ch);},driverClock);
            ordinaryState=countryInformation.State();Upload(currentIndices);
            Debug.Log("JOHN_COUNTRY_INFORMATION_OPEN D321/source-B5CE-six-countries/physical-Y40/real-modal/no-charge-before-approval");
        }
        private void PublishCountryInformation()
        {
            if(countryInformation==null)return;
            ordinaryState=countryInformation.State();
            if(countryInformation.Paid){purchaseMoneyVisible=true;PaintPublishedMoney(baseIndices);PaintPublishedMoney(currentIndices);}
            if(countryInformation.Stage==JohnCountryInformationVisit.Phase.Finished){countryInformation=null;OpenSpecialOrdinaryMenu();}
            Upload(currentIndices);
        }
        private void BeginSlot8()
        {
            byte[] percent=CityResource("windows-port-percent.bytes");
            using(var hash=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(percent)).Replace("-","").ToLowerInvariant()!="b5d9b53131044d62d30c4a3acb217436a28bd32aa6a73e87675d5c9be57d35fd")throw new InvalidDataException("Slot8 percent compatibility identity");
            slot8Visit=new JohnSlot8Visit(ordinaryState,currentIndices,CityResource,delegate(byte ch){return ch==37?(byte[])percent.Clone():informationAscii.Glyph(ch);},driverClock,Slot8MenuRandom);
            slot8RandomFrame=-1;ordinaryScreen=null;ordinaryEntry=null;ordinaryMenu=null;specialOrdinaryMenu=0;OrdinaryOpen=true;OrdinaryNotice=false;
            Debug.Log("JOHN_SLOT8_OPEN source9511/MENU0-fourrows/no-eligibility-override");
        }
        private void PublishSlot8()
        {
            if(slot8Visit==null)return;ordinaryState=slot8Visit.State();purchaseMoneyVisible=true;PaintPublishedMoney(baseIndices);PaintPublishedMoney(currentIndices);
            if(slot8Visit.Stage!=JohnSlot8Visit.Phase.Finished)return;
            slot8Visit=null;OrdinaryOpen=false;BeginFacilityActivityReturn(ordinaryState);nextStep=Time.unscaledTime+0.14f;
            Debug.Log("JOHN_SLOT8_RETURN originalA4-490B/B303/no-forced-state");
        }
        private void BeginPortSupport()
        {
            byte[] marker=CityResource("windows-country-marker.bytes"),percent=CityResource("windows-port-percent.bytes");
            using(var h=System.Security.Cryptography.SHA256.Create())
            {
                if(BitConverter.ToString(h.ComputeHash(marker)).Replace("-","").ToLowerInvariant()!="ebcbe39530930b2d9d521c1a0a6afdd951d7aad2e0971a192eae1bf151d9a321"||BitConverter.ToString(h.ComputeHash(percent)).Replace("-","").ToLowerInvariant()!="b5d9b53131044d62d30c4a3acb217436a28bd32aa6a73e87675d5c9be57d35fd")throw new InvalidDataException("Support compatibility ASCII identity");
            }
            portSupport=new JohnPortSupportVisit(ordinaryState,currentIndices,CityResource,delegate(byte ch){return ch==42?(byte[])marker.Clone():ch==37?(byte[])percent.Clone():informationAscii.Glyph(ch);});
            Upload(currentIndices);Debug.Log("JOHN_PORT_SUPPORT_OPEN original8EC3/six-country-percent/controlling-country-marker/no-mutation");
        }
        private void BeginPortChat()
        {
            var text=new JohnPortChatResources(CityResource("john-port-chat.bytes"));
            var faces=new JohnPortChatPortraits(CityResource("john-port-chat-portraits.bytes"));
            portChat=new JohnPortChatVisit(ordinaryState,currentIndices,CityResource("john-dialogue-ui.bytes"),text,faces,new Func<int,int>(careerRandom.Next),driverClock);
            portChat.ConnectInformation(CityResource("john-port-chat-information.bytes"));
            var hiringAscii=new JohnInformationAsciiFallback(CityResource("windows-information-ascii.bytes"),true);
            portChat.ConnectHiring(CityResource("john-port-chat-hiring.bytes"),CityResource("john-facility-entrances.bytes"),CityResource("john-price-choice.bytes"),delegate(byte c){return hiringAscii.Glyph(c);});
            ordinaryState=portChat.State();OrdinaryNotice=false;Upload(currentIndices);
            Debug.Log("JOHN_PORT_CHAT_OPEN actual2FBA30A2/TABLE86/shared5A24poll/FF-fleet-conversation/6710port0-information/6978AX0-hiring; pointer TABLE adapter and storytasks pending");
        }
        private bool PollPortChat(int key)
        {
            if(portChat==null||SystemMenuOpen)return false;
            int pending=portChat.UnsupportedBusinessRow;
            bool used=portChat.Poll(currentIndices,key,DriverMicroseconds());ordinaryState=portChat.State();
            if(portChat.UnsupportedBusinessRow!=pending)Debug.Log("JOHN_PORT_CHAT_BUSINESS_PENDING row="+portChat.UnsupportedBusinessRow+"; no guessed callback/no original eligibility override");
            if(portChat.Finished){portChat=null;OpenSpecialOrdinaryMenu();}
            Upload(currentIndices);return used;
        }
        private void BeginService()
        {
            byte[] facility=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Facility1Resources","facility1-resources.bytes"));
            byte[] brackets=CityResource("windows-service-parentheses.bytes");
            using(var hash=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(brackets)).Replace("-","").ToLowerInvariant()!="981a51b526cc91ad9cc9710c3d90e671841b5c4e290de5b17db88b62d925660d")throw new InvalidDataException("Service WindowsDefault parentheses identity");
            serviceVisit=new JohnServiceVisit(ordinaryState,currentIndices,CityResource,facility,delegate(byte ch){if(ch==40||ch==41){byte[] g=new byte[8];Array.Copy(brackets,(ch-40)*8,g,0,8);return g;}return informationAscii.Glyph(ch);},driverClock,careerRandom.Next,Slot8MenuRandom);
            slot8RandomFrame=-1;OrdinaryNotice=false;PublishService();Upload(currentIndices);
            Debug.Log("JOHN_SERVICE_OPEN source75A7-MSG92-ACK-before-fee10/currentAEEE/no-template-or-eligibilityforcing");
        }
        private void PublishService()
        {
            if(serviceVisit==null)return;ordinaryState=serviceVisit.State();purchaseMoneyVisible=true;PaintPublishedMoney(baseIndices);PaintPublishedMoney(currentIndices);
            if(serviceVisit.Stage!=JohnServiceVisit.Phase.Finished)return;
            byte[] primitives=CityResource("john-dialogue-ui.bytes");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);}
            serviceVisit=null;ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());parentMenuCompletionFrame=Time.frameCount;
            Debug.Log("JOHN_SERVICE_RETURN sourceMENU0EEsc-79F9-B6E0-parentMENU0F/no-refund-or-second-fee");
        }
        private void BeginDrink()
        {
            var facilityText=new JohnFacility1Resources(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Facility1Resources","facility1-resources.bytes")));
            drinkVisit=new JohnDrinkVisit(ordinaryState,currentIndices,CityResource,delegate(byte ch){return informationAscii.Glyph(ch);},driverClock,careerRandom.Next,facilityText.Glyph);
            OrdinaryNotice=false;PublishDrink();Upload(currentIndices);
            Debug.Log("JOHN_DRINK_OPEN source6186-MSG13-numeric0/no-extraACK/no-forced-eligibility");
        }
        private void PublishDrink()
        {
            if(drinkVisit==null)return;ordinaryState=drinkVisit.State();purchaseMoneyVisible=true;PaintPublishedMoney(baseIndices);PaintPublishedMoney(currentIndices);
            if(drinkVisit.Stage!=JohnDrinkVisit.Phase.Finished)return;
            byte[] primitives=CityResource("john-dialogue-ui.bytes");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);}
            drinkVisit=null;ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());parentMenuCompletionFrame=Time.frameCount;
            Debug.Log("JOHN_DRINK_RETURN source6009-one-final796D/79F9-B6E0-parentMENU0F");
        }
        private void BeginCrewHire()
        {
            byte[] slash=CityResource("windows-crew-slash.bytes");
            using(var hash=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(slash)).Replace("-","").ToLowerInvariant()!="a4046a7bc9570159ec9ebdefb61913ec18fb3b3e53a1ff2fc7edd87a1e752930")throw new InvalidDataException("Crew WindowsDefault slash identity");
            crewHire=new JohnCrewHireVisit(ordinaryState,currentIndices,CityResource,delegate(byte ch){return ch==47?(byte[])slash.Clone():informationAscii.Glyph(ch);},driverClock,Slot8MenuRandom);
            slot8RandomFrame=-1;OrdinaryNotice=false;PublishCrewHire();Upload(currentIndices);
            Debug.Log("JOHN_CREW_HIRE_OPEN source56F5-57D8-5A46/no-eligibility-override");
        }
        private void PublishCrewHire()
        {
            if(crewHire==null)return;ordinaryState=crewHire.State();palette=JohnPortPaletteState.DisplayRgb(ordinaryState);
            purchaseMoneyVisible=true;PaintPublishedMoney(baseIndices);PaintPublishedMoney(currentIndices);
            if(crewHire.Stage!=JohnCrewHireVisit.Phase.Finished)return;
            byte[] primitives=CityResource("john-dialogue-ui.bytes");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);}
            crewHire=null;ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());parentMenuCompletionFrame=Time.frameCount;
            Debug.Log("JOHN_CREW_HIRE_RETURN source5BB6-weight-CB0-only-positive/79F9-B6E0-parentMENU0F");
        }
        private void BeginCrewDistribution()
        {
            byte[] slash=CityResource("windows-crew-slash.bytes");
            using(var hash=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(slash)).Replace("-","").ToLowerInvariant()!="a4046a7bc9570159ec9ebdefb61913ec18fb3b3e53a1ff2fc7edd87a1e752930")throw new InvalidDataException("Crew WindowsDefault slash identity");
            crewDistribution=new JohnCrewDistributionVisit(ordinaryState,currentIndices,CityResource,delegate(byte ch){return ch==47?(byte[])slash.Clone():informationAscii.Glyph(ch);},driverClock,Slot8MenuRandom);
            slot8RandomFrame=-1;ordinaryState=crewDistribution.State();OrdinaryNotice=false;Upload(currentIndices);
            Debug.Log("JOHN_CREW_DISTRIBUTION_OPEN source5C3E-5A46mode0/actualTABLE87/no-eligibility-override");
        }
        private void PublishCrewDistribution()
        {
            if(crewDistribution==null)return;ordinaryState=crewDistribution.State();
            if(crewDistribution.Stage!=JohnCrewDistributionVisit.Phase.Finished)return;
            // 79F9:B6E0 -> B5F6 lower-pattern repaint, before MENU0F rebuild.
            byte[] primitives=CityResource("john-dialogue-ui.bytes");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){
                int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;
                currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);
            }
            crewDistribution=null;ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());parentMenuCompletionFrame=Time.frameCount;
            Debug.Log("JOHN_CREW_DISTRIBUTION_RETURN source5C3E-zero-crew-state/parentMENU0F/no-money-or-dailyflag-write");
        }
        private void BeginRow5()
        {
            byte[] brackets=CityResource("windows-service-parentheses.bytes"),ranks=CityResource("windows-card-ranks.bytes");
            using(var hash=System.Security.Cryptography.SHA256.Create()){
                if(BitConverter.ToString(hash.ComputeHash(brackets)).Replace("-","").ToLowerInvariant()!="981a51b526cc91ad9cc9710c3d90e671841b5c4e290de5b17db88b62d925660d"||BitConverter.ToString(hash.ComputeHash(ranks)).Replace("-","").ToLowerInvariant()!="52194db18bce95eb37e66d475c7ac27d7b60cf18f5eae38e330c76164adca7ca")throw new InvalidDataException("Row5 WindowsDefault compatibility glyph identity");
            }
            row5Visit=new JohnFacility1Row5Visit(ordinaryState,currentIndices,CityResource,driverClock,Slot8MenuRandom,careerRandom.Next,delegate(int ch){if(ch==40||ch==41){byte[] g=new byte[8];Array.Copy(brackets,(ch-40)*8,g,0,8);return g;}int rank=ch==74?0:ch==81?1:ch==75?2:-1;if(rank>=0){byte[] g=new byte[8];Array.Copy(ranks,rank*8,g,0,8);return g;}return informationAscii.Glyph(ch);});slot8RandomFrame=-1;ordinaryState=row5Visit.State;OrdinaryNotice=false;Upload(currentIndices);
            Debug.Log(row5Visit.Stage==JohnFacility1Row5Visit.Phase.PoorWait?"JOHN_ROW5_POOR_OPEN source7729-7E15-MSG3F2-490B/noGRAPH1B-menu-palette":"JOHN_ROW5_OPEN source7701/GRAPH1B/DATA1entry9/directAF72AF7B/nonzero-cash-selector-originalprompts/blackjack-source0695/dice-source1BD0");
        }
        private void PublishRow5()
        {
            if(row5Visit==null)return;ordinaryState=row5Visit.State;palette=JohnPortPaletteState.DisplayRgb(ordinaryState);
            if(row5Visit.Blocker!=null){Debug.LogError("JOHN_ROW5_IMPLEMENTATION_LIMIT "+row5Visit.Blocker);return;}
            if(row5Visit.Stage!=JohnFacility1Row5Visit.Phase.Finished)return;
            byte[] primitives=CityResource("john-dialogue-ui.bytes");for(int y=0;y<256;y++)for(int x=0;x<384;x++){
                int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;
                currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);
            }
            bool poor=row5Visit.GameData==null;int poorWaits=row5Visit.PoorRestoreWaits;int waits=row5Visit.MenuRestoreWaits;row5Visit=null;ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());parentMenuCompletionFrame=Time.frameCount;
            Debug.Log(poor?"JOHN_ROW5_POOR_RETURN source773D-single796D/79F9-B6E0/MENU0F lower-waits="+poorWaits:"JOHN_ROW5_CANCEL_RETURN source77D3-black-facility-99E8/79F9-B6E0/MENU0F selector-waits="+waits+"/not-game-round-certification");
        }
        private void BeginRow3()
        {
            row3Visit=new JohnFacility1Row3Visit(ordinaryState,currentIndices,CityResource,ch=>informationAscii.Glyph(ch),maximum=>maximum==100?Slot8MenuRandom(maximum):careerRandom.Next(maximum),driverClock);
            slot8RandomFrame=-1;ordinaryState=row3Visit.State;OrdinaryNotice=false;Upload(currentIndices);
            Debug.Log("JOHN_ROW3_OPEN source1FD9:6B6F/3048-flagged-TABLE86/no-eligibility-override");
        }
        private void PublishRow3()
        {
            if(row3Visit==null)return;ordinaryState=row3Visit.State;if(!row3Visit.Finished)return;
            // Source callback returns to79F9 B6E0 lower pattern, then799F menu.
            byte[] primitives=CityResource("john-dialogue-ui.bytes");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){
                int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;
                currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);
            }
            int replies=row3Visit.Replies;row3Visit=null;ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());parentMenuCompletionFrame=Time.frameCount;
            Debug.Log("JOHN_ROW3_RETURN source6B6F/TABLE86-Esc-796D/79F9-B6E0/MENU0F replies="+replies);
        }
        private int CurrentCrewMenuMask()
        {
            // Source799F rebuilds conditions on every callback, not only entry.
            int fleet=ordinaryState[0xc2d4]|ordinaryState[0xc2d5]<<8,active=0;
            for(int i=0;i<10;i++)if((ordinaryState[fleet+43+9*i+8]&0x30)==0x10)active++;
            int mask=(ordinaryState[0xa14c]|ordinaryState[0xa14d]<<8)|((ordinaryState[0xcb0]&1)!=0?1:0)|((ordinaryState[0xaeee]|ordinaryState[0xaeef]<<8)==0?0x10:0)|(active==0?3:0);
            ordinaryState[0xa14c]=(byte)mask;return mask;
        }
        private bool CompleteOrdinaryMenuInput(int row)
        {
            // Selector4556 clears the word after restore, before dispatch.
            if(specialOrdinaryMenu==0&&ordinaryEntry!=null&&row>=0){ordinaryState[0xa14c]=0;ordinaryState[0xa14d]=0;}
            if(row==0&&specialOrdinaryMenu==0&&ordinaryEntry!=null){BeginCrewHire();return true;}
            if(row==1&&specialOrdinaryMenu==0&&ordinaryEntry!=null){BeginCrewDistribution();return true;}
            if(row==2&&specialOrdinaryMenu==0&&ordinaryEntry!=null){BeginDrink();return true;}
            if(row==3&&specialOrdinaryMenu==0&&ordinaryEntry!=null){BeginRow3();return true;}
            if(row==4&&specialOrdinaryMenu==0&&ordinaryEntry!=null){BeginService();return true;}
            if(row==5&&specialOrdinaryMenu==0&&ordinaryEntry!=null){BeginRow5();return true;}
            if(row==0&&specialOrdinaryMenu==4){BeginPortChat();return true;}
            if(row==1&&specialOrdinaryMenu==4){BeginPortSupport();return true;}
            if(row==2&&specialOrdinaryMenu==4){
                // Original8EB8 sets sleep, converges actual current to black,
                // then MENU4's 9021 tail exits rather than reopening MENU4.
                ordinaryState[0xcb0]|=128;
                accommodationBlack=new JohnPaletteTransition(ordinaryState,new byte[48],driverClock);
                Debug.Log("JOHN_ACCOMMODATION_BEGIN source8EB8/CB080/sharedIRQ99F2/no-date-or-duration-write");return true;
            }
            if(row==1&&specialOrdinaryMenu==1){BeginCountryInformation();return true;}
            if(row==255)
            {
                specialOrdinaryMenu=0;OrdinaryOpen=false;
                BeginFacilityActivityReturn(ordinaryState);nextStep=Time.unscaledTime+0.14f;return true;}
            if(row>=0){if(specialOrdinaryMenu!=0)OpenSpecialOrdinaryMenu();else ordinaryMenu.Open(currentIndices,15,false,CurrentCrewMenuMask());OrdinaryNotice=true;}
            Upload(currentIndices);return true;
        }
        private void PollAccommodationBlack()
        {
            parentMenuCompletionFrame=Time.frameCount;accommodationBlack.Poll(DriverMicroseconds());
            ordinaryState=accommodationBlack.State();palette=JohnPortPaletteState.DisplayRgb(ordinaryState);Upload(currentIndices);
            if(!accommodationBlack.Finished)return;
            accommodationBlack=null;
            // Source9021 B6E0 lower pattern before the enclosing B516/B303.
            byte[] primitives=CityResource("john-dialogue-ui.bytes");
            for(int y=0;y<256;y++)for(int x=0;x<384;x++){
                int dx=x%128,dy=y%64,at=dx<64?0x3ca0+dy*8+dx/8:(dy<32?0x3da0:0x3ca0)+(dy%32)*8+(dx-64)/8;
                currentIndices[(176+y)*640+96+x]=(byte)((primitives[at]>>(7-x%8))&1);
            }
            specialOrdinaryMenu=0;OrdinaryOpen=false;OrdinaryNotice=false;
            Debug.Log("JOHN_ACCOMMODATION_BLACK_COMPLETE source9021-B6E0/exit-MENU4/no-reopen");
            BeginFacilityActivityReturn(ordinaryState);
        }
        private byte[] CityResource(string name)
        {return File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"OriginalCity",name));}
        private void BeginPortBlock(int draw)
        {
            var retained=Slot7State;
            portBlock=new JohnPortBlock(CityResource("john-port-block.bytes"),CityResource("john-first-trade-event.bytes"),retained,cityTime,draw);ordinaryState=null;
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));slot7Window.LoadPortBlock(CityResource("john-port-block.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);
            walking.MoveBelowFacility(3);PrintPortBlock();Upload(currentIndices);
            Debug.Log("JOHN_PORT_BLOCK slot3/GRAPH9/0088slot0 then0089slot2portrait0; no nativeMENU9/no forced departure");
        }
        private void PrintPortBlock()
        {slot7Window.Print(currentIndices,portBlock.Slot,0,portBlock.Raw(),Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);}
        private void BeginNormalTrade(int entryDraw)
        {
            walking.MoveBelowFacility(0);
            try
            {
                var retained=Slot7State;
                var nextTrade=new JohnTradeEntry(CityResource("john-first-trade-event.bytes"),retained,cityTime,entryDraw);
                byte[] retainedLog=TradeLogState;
                ordinaryState=null;portBlock=null;tradeEntry=nextTrade;buyEntry=null;buyPresentation=null;
                tradePurchaseSnapshot=new JohnPostedPurchaseSnapshot(nextTrade.State(),retainedLog);
                tradeScreen=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));
                tradeScreen.DrawFacility(currentIndices);tradeScreen.DrawWelcome0(currentIndices,CityResource("john-trade-welcome.bytes"));
                if(purchaseMoneyVisible)PaintPublishedMoney(currentIndices);
                tradeScreen.OpenMenu(currentIndices,tradeEntry.EligibleShips);tradeScreen.BeginSelection(currentIndices);Upload(currentIndices);
                Debug.Log("JOHN_NORMAL_TRADE welcome0000/no C7/real eligible="+tradeEntry.EligibleShips+" duration="+tradeEntry.Duration+"; source XOR7 selection/keyboard; callbacks pending, Esc/0 returns city");
            }
            catch(NotSupportedException e)
            {
                tradeEntry=null;currentIndices=walking.Render(baseIndices);Upload(currentIndices);
                Debug.Log("JOHN_NORMAL_TRADE_PENDING "+e.Message);
            }
        }
        public bool PollTradeMenu(bool pressed,bool down,int ascii)
        {
            if(!TradeOpen||SystemMenuOpen||ParentMenuInputBlocked)return false;
            if(buyPresentation!=null)
            {
                if(buyPresentation.GenericPollRequired)
                {if(!tradePoll.Step(careerRandom,pressed,down))return false;TradeMenuPolls++;}
                bool consumed=false;
                try
                {
                    consumed=buyPresentation.Key(ascii);
                    if(buyPresentation.Flow.Stage==JohnBuyFlowStage.ShipTable&&!buyPresentation.GenericPollRequired)
                        buyPresentation.ContinuePostedControls();
                    if(buyPresentation.Flow.Stage==JohnBuyFlowStage.HagglingPending)
                        buyPresentation.ContinueHagglingControls();
                }
                finally
                {
                    // Publish the SAME immutable DS+log reference even if redraw
                    // fails after commit. Never keep old money with a new journal.
                    bool committed=!object.ReferenceEquals(tradePurchaseSnapshot,buyPresentation.Flow.Snapshot);
                    tradePurchaseSnapshot=buyPresentation.Flow.Snapshot;
                    if(committed)
                    {
                        // Source8894/869F paints both persistent pages. Preserve
                        // its two money bands in the city's static underlay too,
                        // so walking/facility restore cannot resurrect old text.
                        purchaseMoneyVisible=true;PaintPublishedMoney(baseIndices);
                    }
                    currentIndices=buyPresentation.Canvas;Upload(currentIndices);
                }
                if(buyPresentation.Flow.Stage==JohnBuyFlowStage.Closed)
                {
                    buyPresentation=null;buyEntry=null;
                    tradeScreen.OpenMenu(currentIndices,tradeEntry.EligibleShips);tradeScreen.BeginSelection(currentIndices);Upload(currentIndices);
                }
                return consumed;
            }
            if(buyEntry!=null)
            {
                // 147AB is a wait, not13D90: do not consume a menu RNG draw.
                if(buyEntry.AdvanceIntro(ascii))
                {
                    var fallback=new JohnInformationAsciiFallback(CityResource("windows-information-ascii.bytes"),true);
                    buyPresentation=new JohnBuyPresentation(tradePurchaseSnapshot,CityResource,fallback.Glyph,24);
                    var portMessages=new JohnPortMessages(CityResource("john-port-messages.bytes"));
                    buyPresentation.EnablePortMessages(id=>portMessages.Format(id),portMessages.Glyph);
                    buyPresentation.EnableSimpleHaggling();
                    buyPresentation.Open(currentIndices);currentIndices=buyPresentation.Canvas;Upload(currentIndices);
                    Debug.Log("JOHN_BUY_GOODS_READY "+JohnWindowsAsciiFallback.Provenance+"; user-authorized compatibility ASCII only; original PAT/graphics unchanged; adapter text step24");return true;
                }
                return false;
            }
            if(!tradePoll.Step(careerRandom,pressed,down))return false;
            TradeMenuPolls++;
            if(tradeScreen.MoveSelection(currentIndices,ascii)){Upload(currentIndices);return true;}
            if(ascii==13)
            {
                if(tradeScreen.Selection!=0){Debug.Log("JOHN_TRADE_CALLBACK_PENDING index="+tradeScreen.Selection+" no fabricated transaction");return false;}
                try
                {
                    var nextBuy=new JohnBuyEntry(tradePurchaseSnapshot.State());
                    tradeScreen.Choose(currentIndices,0);buyEntry=nextBuy;
                    tradeScreen.DrawBuyIntro(currentIndices,CityResource("john-buy-intro.bytes"),buyEntry.Message);Upload(currentIndices);
                    Debug.Log("JOHN_BUY_INTRO message="+buyEntry.Message.ToString("x4")+" source147AB wait/no economic writes/no extra RNG");return true;
                }
                catch(NotSupportedException e){Debug.Log("JOHN_BUY_ENTRY_PENDING "+e.Message);return false;}
            }
            if(!tradeEntry.Cancel(ascii))return false;
            tradeScreen.Cancel(currentIndices,ascii);cityTime=tradeEntry.ReturnedTime;RefreshInformationClock();
            if(tradePurchaseSnapshot!=null)
            {byte[] returned=tradePurchaseSnapshot.State();returned[0x535]=cityTime;tradePurchaseSnapshot=new JohnPostedPurchaseSnapshot(returned,tradePurchaseSnapshot.TradeLogState());}
            BeginFacilityActivityReturn(tradePurchaseSnapshot.State(),true);
            Debug.Log("JOHN_NORMAL_TRADE_RETURN cell="+walking.X+","+walking.Y+" time="+cityTime+"; no callback/no extra6269");return true;
        }
        private void BeginFirstTradeVisit()
        {
            // This is the proven initial, direct-slot0 path. No ordinary trade-menu admission.
            firstVisit=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"),Slot7State??initializedState);
            storyWindow=new JohnFirstStoryWindow(CityResource("john-dialogue-ui.bytes"),CityResource("john-first-story-glyphs.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));
            facility.DrawFacility(currentIndices);
            walking.MoveBelowFacility(0);
            firstVisit.ExecutePublic();firstVisit.BeginJohn();ordinaryState=firstVisit.State();
            storyWindow.Print(currentIndices,firstVisit.RawMessage(firstVisit.PendingMessage),Selection==null?"\u6cd5\u96f7\u5c14":Selection.Surname);
            Upload(currentIndices);
            Debug.Log("JOHN_FIRST_TRADE public33instructions/return1/no text; SNR1 message="+StoryMessage+"; menu not admitted; returnCell="+walking.X+","+walking.Y);
        }
        private void BeginSlot7()
        {
            byte[] retained=Slot7State??initializedState;
            var publicEvent=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"),retained);
            publicEvent.ExecutePublic(); // Preserve previous entrance visits and John flag4.
            slot7=new JohnSlot7Event(CityResource("john-slot7-event.bytes"),publicEvent.State());ordinaryState=null;
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));
            facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);
            walking.MoveBelowFacility(7);slot7.Begin();PrintSlot7();Upload(currentIndices);
            Debug.Log("JOHN_SLOT7_BEGIN entry69,49 return69,50;33C7; no ordinary handler");
        }
        private void BeginEvent11(bool prompt)
        {
            byte[] retained=Slot7State;event11=new JohnEvent11(CityResource("john-event11.bytes"),retained,cityTime,prompt);ordinaryState=null;
            var common=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"));common.ExecutePublic();
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));slot7Window.LoadRevisit(CityResource("john-slot7-revisit.bytes"));slot7Window.LoadEvent11(CityResource("john-event11.bytes"),!prompt);
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);walking.MoveBelowFacility(prompt?7:2);
            PrintEvent11();Upload(currentIndices);
        }
        private void PrintEvent11(){slot7Window.Print(currentIndices,event11.Slot,event11.Portrait,event11.Raw(event11.Message),Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);}
        private void BeginSlot1Message3F()
        {
            byte[] retained=Slot7State;
            if(retained==null||(retained[0xcd6]&0x23)!=0x21)throw new NotSupportedException("MSG3F requires retained stage21");
            var common=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"),retained);common.ExecutePublic();
            byte[] entered=common.State();
            // Actual entry/public/John writes, not a fictitious all-DS-no-write wait.
            int y=(entered[0xcba]|entered[0xcbb]<<8)+1;entered[0xcba]=(byte)y;entered[0xcbb]=(byte)(y>>8);entered[0x535]=cityTime;
            entered[0xde6]=1;entered[0xde7]=0; // original 0C3F0001
            entered[0xd5c]=1;entered[0xd5d]=0; // active C001 window
            ordinaryState=entered;
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));
            slot7Window.LoadEvent09(CityResource("john-slot1-event09.bytes"));
            slot1Message3FRaw=slot7Window.LoadEntranceMessage3F(CityResource("john-entrance-messages.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));
            facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);walking.MoveBelowFacility(1);
            slot7Window.Print(currentIndices,1,98,slot1Message3FRaw,Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);
            slot1Message3F=true;Upload(currentIndices);
            Debug.Log("JOHN_SLOT1_MSG3F stage21/public0C3F/slot1/portrait98/one wait; actual entry+public+V63 writes/no eligibility override");
        }
        private void BeginEvent10()
        {
            byte[] retained=Slot7State;
            event10=new JohnEvent10(CityResource("john-event10.bytes"),retained,cityTime);ordinaryState=null;
            var common=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"));common.ExecutePublic();
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));slot7Window.LoadEvent10(CityResource("john-event10.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);
            walking.MoveBelowFacility(7);event10.Begin();PrintEvent10();Upload(currentIndices);
        }
        private void PrintEvent10()
        {
            slot7Window.Print(currentIndices,event10.Slot,event10.Portrait,event10.Raw(event10.Message),Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);
        }
        private void BeginEvent09()
        {
            var common=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"));common.ExecutePublic();
            event09=new JohnSlot1Event09(CityResource("john-slot1-event09.bytes"),Slot7State);
            // Publish the new story owner only after construction succeeds. An
            // intervening ordinary visit must not shadow its retained DS writes.
            ordinaryState=null;
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));
            slot7Window.LoadEvent09(CityResource("john-slot1-event09.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));
            facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);walking.MoveBelowFacility(1);
            event09.Begin();PrintEvent09();Upload(currentIndices);
            Debug.Log("JOHN_EVENT09_BEGIN slot1/54,34 return54,35/time24 allowed; audio13 request pending");
        }
        private void PrintEvent09()
        {
            if(event09.WindowsClosedPulse)slot7Window.Finish(currentIndices);
            slot7Window.Print(currentIndices,event09.Slot,event09.Portrait,event09.Raw(event09.Message),Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);
        }
        private void BeginSlot7Revisit()
        {
            byte[] state=Slot7State;
            if((state[0xcd6]&33)!=1)throw new NotSupportedException("Only post07 flag0=1/flag5=0 revisit recovered.");
            var common=new JohnFirstTradeEvent(CityResource("john-first-trade-event.bytes"));common.ExecutePublic();
            slot7Window=new JohnSlot7Window(CityResource("john-dialogue-ui.bytes"),CityResource("john-slot7-ui.bytes"));
            byte[] raw=slot7Window.LoadRevisit(CityResource("john-slot7-revisit.bytes"));
            var facility=new JohnTradeScreen(CityResource("john-trade-screen.bytes"),CityResource("john-dialogue-ui.bytes"));
            facility.DrawFacility(currentIndices);slot7Window.DrawPicture(currentIndices);walking.MoveBelowFacility(7);
            slot7Window.Print(currentIndices,1,6,raw,Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);
            slot7Revisit=true;Upload(currentIndices);
            Debug.Log("JOHN_SLOT7_REVISIT message0000/slot1/portrait6/oneC7; no business writes");
        }
        private void PrintSlot7()
        {
            slot7Window.Print(currentIndices,slot7.Slot,slot7.Portrait,slot7.Raw(slot7.Message),Selection==null?"约翰":Selection.GivenName,Selection==null?"法雷尔":Selection.Surname);
        }
        public bool AdvanceStory(int ascii)
        {
            if(SystemMenuOpen||ParentMenuInputBlocked||!StoryOpen || (ascii!=13 && ascii!=27 && ascii!=32 && ascii!=48))return false;
            if(initialFacility!=null&&!initialFacility.Finished)
            {
                initialFacility.CompleteWait();ordinaryState=initialFacility.State();
                if(initialFacility.WindowsClosedPulse)slot7Window.Finish(currentIndices);
                if(initialFacility.Finished){slot7Window.Finish(currentIndices);currentIndices=walking.Render(baseIndices);if(initialFacility.Facility==3&&initialFacility.ScriptReturn==1)BeginNativeInitialPort();if(initialFacility.ScriptReturn==0)BeginFacilityActivityReturn(initialFacility.State());else if(!OrdinaryOpen){PortActivityBlocker="Admitted initial facility callback not implemented; NOT a completed outer activity";Debug.LogError("JOHN_ACTIVITY_RETURN_LIMIT "+PortActivityBlocker);}Debug.Log("JOHN_INITIAL_FACILITY_RETURN slot="+initialFacility.Facility+"/source-return"+initialFacility.ScriptReturn+(initialFacility.ScriptReturn==0?"/no-fake-business":nativePort!=null?"/native8993-menu9-connected/services-pending":"/original-callback-pending/no-fabricated-service"));}
                else PrintInitialFacility();Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(wildcardFacility!=null&&!wildcardFacility.Finished)
            {
                wildcardFacility.CompleteWait();ordinaryState=wildcardFacility.State();
                if(wildcardFacility.Finished)
                {
                    slot7Window.Finish(currentIndices);
                    if(ordinaryState[0xb876]==4)BeginSpecialOrdinaryMenu(4);
                    else if(ordinaryState[0xb876]==6&&wildcardFacility.ScriptReturn!=0)BeginSpecialOrdinaryMenu(1);
                    else if(ordinaryState[0xb876]==8&&wildcardFacility.ScriptReturn!=0)BeginSlot8();
                    else BeginFacilityActivityReturn(wildcardFacility.State());
                    Debug.Log("JOHN_WILDCARD_FACILITY_RETURN script="+wildcardFacility.ScriptReturn+"/special-menu-dispatched-where-source-admits/services-pending");
                }
                else PrintWildcardFacility(CityResource("john-facility-entrances.bytes"));Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(slot1Message3F)
            {
                slot7Window.Finish(currentIndices);slot1Message3F=false;slot1Message3FRaw=null;BeginFacilityActivityReturn(ordinaryState);
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;
                Debug.Log("JOHN_SLOT1_MSG3F_RETURN oneC7/F8/F2 return0; same career/state retained");return true;
            }
            if(ascii==32)return false;
            if(portBlock!=null && !portBlock.Finished)
            {
                portBlock.CompleteWait();
                if(portBlock.Finished){slot7Window.Finish(currentIndices);BeginFacilityActivityReturn(portBlock.State(),true);Debug.Log("JOHN_PORT_BLOCK_RETURN twoC7/return0/flag2B/no nativeMENU9/time="+cityTime);}
                else PrintPortBlock();
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(event11!=null && !event11.Finished)
            {
                event11.CompleteWait();if(event11.Finished){slot7Window.Finish(currentIndices);BeginFacilityActivityReturn(event11.State());Debug.Log("JOHN_EVENT11_RETURN flag="+event11.State()[0xcd6]+" ship="+event11.State()[0x2ea9]+" source return0");}else PrintEvent11();
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(event10!=null && !event10.Finished)
            {
                event10.CompleteWait();if(event10.Finished){slot7Window.Finish(currentIndices);BeginFacilityActivityReturn(event10.State());Debug.Log("JOHN_EVENT10_RETURN17waits/flag23/byte2E57=34/D5C0/ship20/return0");}else PrintEvent10();
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(event09!=null && !event09.Finished)
            {
                event09.CompleteWait();
                if(event09.MoneySourceRefreshPending){purchaseMoneyVisible=true;JohnMoneyDisplay.Draw(baseIndices,event09.Money,delegate(byte ch){return informationAscii.Glyph(ch);});}
                if(event09.Finished)
                {
                    slot7Window.Finish(currentIndices);BeginFacilityActivityReturn(event09.State());
                    Debug.Log("JOHN_EVENT09_RETURN 23C7/money+1000/flag21/D5C1/V0=2C00/two bytes100/ship20 retained; return0");
                }
                else PrintEvent09();
                if(event09.MoneySourceRefreshPending){JohnMoneyDisplay.Draw(currentIndices,event09.Money,delegate(byte ch){return informationAscii.Glyph(ch);});Debug.Log("JOHN_EVENT09_MONEY "+event09.Money+"; source8787-87C3/two-original-money-bands/WindowsDefault-compatibility");}
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            if(slot7Revisit)
            {
                slot7Window.Finish(currentIndices);slot7Revisit=false;BeginFacilityActivityReturn(Slot7State);
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;
                Debug.Log("JOHN_SLOT7_REVISIT_RETURN oneC7/FE/F8F2 return0; shipflags20/flags01 unchanged; city69,50");return true;
            }
            if(slot7!=null && !slot7.Finished)
            {
                slot7.CompleteWait();
                if(slot7.Finished)
                {
                    slot7Window.Finish(currentIndices);BeginFacilityActivityReturn(slot7.State());
                    if(!slot7.Flag0 || !slot7.ShipCreated || !slot7.CompanionJoined || slot7.ScriptReturn!=0)throw new InvalidDataException("Slot7 final effects.");
                    Debug.Log("JOHN_SLOT7_RETURN waits33/shipflags20/companion69/flag0=1/return0 city="+walking.X+","+walking.Y);
                }
                else PrintSlot7();
                Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
            }
            firstVisit.CompleteWait();ordinaryState=firstVisit.State();
            if(firstVisit.Finished)
            {
                storyWindow.Finish(currentIndices);
                if(firstVisit.HandlerAllowed)throw new InvalidOperationException("Initial John event unexpectedly admitted ordinary trade handler.");
                BeginFacilityActivityReturn(firstVisit.State());
                Debug.Log("JOHN_FIRST_TRADE_RETURN fourC7/F8/F2 return0; city="+walking.X+","+walking.Y+"; no transaction/menu bypass");
            }
            else
            {
                storyWindow.Print(currentIndices,firstVisit.RawMessage(firstVisit.PendingMessage),Selection==null?"\u6cd5\u96f7\u5c14":Selection.Surname);
                Debug.Log("JOHN_STORY_MESSAGE "+StoryMessage+"; Esc advances wait, not event cancel");
            }
            Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;return true;
        }
        public bool CloseDialogue(int ascii)
        {
            if(!IsReady || SystemMenuOpen || ParentMenuInputBlocked || !dialogue.Close(currentIndices,ascii))return false;
            Upload(currentIndices);nextStep=Time.unscaledTime+0.14f;
            Debug.Log("JOHN_NPC_CLOSED restored saved296x132 rectangle; key="+ascii);
            return true;
        }
        private void Upload(byte[] indices)
        {
            for(int y=0;y<480;y++)for(int x=0;x<640;x++)
            {
                int p=indices[y*640+x]*3;
                expected[(479-y)*640+x]=new Color32(palette[p],palette[p+1],palette[p+2],255);
            }
            image.SetPixels32(expected);image.Apply(false,false);
        }
        private void OnGUI()
        {
            if(image==null)return;
            GUI.depth=-1000;GUI.color=Color.white;
            // This source adapter uses a 640x480 logical canvas. Output window
            // size and future replacement-texture resolution are independent.
            var viewport=new GameViewport(Screen.width,Screen.height,640,480,false);
            float scale=(float)viewport.Scale;
            GUI.DrawTexture(new Rect((float)viewport.X,(float)viewport.Y,(float)viewport.Width,(float)viewport.Height),image,ScaleMode.StretchToFill,false);
            if(ParentMenuInputBlocked)return;
            if(AutomaticWalkingInput)
            {
                Matrix4x4 oldMatrix=GUI.matrix;
                // Capture physical GUI coordinates before applying logical matrix.
                Vector2 screenMouse=Event.current.mousePosition;
                if(nativePort!=null&&nativePort.TrainingChoice&&!SystemMenuOpen)
                {
                    Event e=Event.current;
                    if((e.type==EventType.MouseDown&&(e.button==0||e.button==1))||((e.type==EventType.MouseDrag||e.type==EventType.MouseUp)&&e.button==0&&TrainingPointerCaptured))
                    {
                        int px=(int)Math.Floor((screenMouse.x-viewport.X)/viewport.Scale),py=(int)Math.Floor((screenMouse.y-viewport.Y)/viewport.Scale);
                        TrainingPointer(px,py,e.type==EventType.MouseDown&&e.button==0,e.type==EventType.MouseDown&&e.button==1,e.type!=EventType.MouseUp&&e.button==0);e.Use();
                    }
                    return;
                }
                if(Slot8PointerCaptured)
                {
                    Event pointerEvent=Event.current;
                    if((pointerEvent.type==EventType.MouseDrag||pointerEvent.type==EventType.MouseUp)&&pointerEvent.button==0)
                    {
                        // Captured source loop has NO Y bound. Invert once,
                        // without viewport rejection/clamping in letterbox space.
                        int px=(int)Math.Floor((screenMouse.x-viewport.X)/viewport.Scale);
                        int py=(int)Math.Floor((screenMouse.y-viewport.Y)/viewport.Scale);
                        OrdinaryPointer(px,py,pointerEvent.type!=EventType.MouseUp);
                        pointerEvent.Use();
                    }
                    return;
                }
                GUI.matrix=Matrix4x4.TRS(new Vector3((float)viewport.X,(float)viewport.Y,0),Quaternion.identity,new Vector3(scale,scale,1));
                if(!SystemMenuOpen&&!StoryOpen&&!TradeOpen&&!DialogueOpen&&!OrdinaryOpen)
                {
                    if(OperationMenuOpen)
                    {
                        Event e=Event.current;
                        // Leave notice left-clicks for its explicit GUI button;
                        // consuming MouseDown here would make that button inert.
                        if(e.type==EventType.MouseDown&&(e.button==0||e.button==1)&&(!OperationNoticeOpen||e.button==1))
                        {
                            // Right cancel is position-independent, including
                            // letterbox/outside popup. Left selection still uses
                            // the existing half-open viewport and row hit test.
                            if(e.button==1)OperationPointer(1,0,0);
                            else if(ProtagonistInformationOpen)OperationPointer(0,0,0); //507E ACK ignores coordinates, including letterbox.
                            else
                            {
                                double logicalX,logicalY;
                                if(viewport.TryToLogical(screenMouse.x,screenMouse.y,out logicalX,out logicalY))OperationPointer(0,(int)Math.Floor(logicalX),(int)Math.Floor(logicalY));
                            }
                            e.Use();
                        }
                    }
                    else
                    {
                        Event e=Event.current;
                        if(e.type==EventType.MouseDown&&e.button==0)
                        {
                            double logicalX,logicalY;
                            if(viewport.TryToLogical(screenMouse.x,screenMouse.y,out logicalX,out logicalY)&&CityInput(255,(int)Math.Floor(logicalX),(int)Math.Floor(logicalY)))e.Use();
                        }
                    }
                }
                if(Event.current.type==EventType.MouseDown&&OrdinaryWaitMouse(Event.current.button))Event.current.Use();
                if(OrdinaryOpen&&!SystemMenuOpen&&!OrdinaryWaiting&&!OrdinaryNotice)
                {
                    Event e=Event.current;
                    if(e.type==EventType.MouseDown&&e.button==0)
                    {
                        double logicalX,logicalY;
                        if(viewport.TryToLogical(screenMouse.x,screenMouse.y,out logicalX,out logicalY)){OrdinaryClick((int)Math.Floor(logicalX),(int)Math.Floor(logicalY));slot8PhysicalPointerCapture=Slot8PointerCaptured;}
                        e.Use();
                    }
                }
                if(OrdinaryNotice&&!SystemMenuOpen)
                {
                    GUI.Box(new Rect(136,140,368,200),"业务尚未接通（兼容提示）");
                    GUI.Label(new Rect(156,176,328,80),"未执行任何业务。这是试玩兼容提示，不是原版对话。");
                    if(GUI.Button(new Rect(196,280,248,40),"返回原菜单 / Enter / Esc / 0"))OrdinaryKey(27);
                }
                if(OperationNoticeOpen)
                {
                    GUI.Box(new Rect(136,140,368,200),"操作尚未接通（兼容提示）");
                    GUI.Label(new Rect(156,176,328,80),OperationNoticeText);
                    if(GUI.Button(new Rect(196,280,248,40),"返回原菜单 / Enter / Esc / 0"))OperationKey(27);
                }
                else if(GUI.Button(new Rect(500,8,132,28),"系统 / F10"))OpenSystemMenu();
                if(SystemMenuOpen)
                {
                    GUI.Box(new Rect(152,130,336,220),"试玩系统菜单（兼容操作）");
                    GUI.Label(new Rect(172,170,300,48),quitConfirmation?"退出游戏？当前进度不会保存。":"F10随时打开，Esc返回游戏。");
                    if(quitConfirmation)
                    {
                        if(GUI.Button(new Rect(180,240,120,40),(quitChoice.YesSelected?"> ":"")+"是 / Y"))SystemKey(89);
                        if(GUI.Button(new Rect(340,240,120,40),(!quitChoice.YesSelected?"> ":"")+"否 / N"))SystemKey(78);
                    }
                    else
                    {
                        if(GUI.Button(new Rect(180,240,120,40),"退出游戏 / Enter"))SystemKey(13);
                        if(GUI.Button(new Rect(340,240,120,40),"继续 / Esc"))CloseSystemMenu();
                    }
                }
                GUI.matrix=oldMatrix;
            }
            if(StoryOpen||OrdinaryWaiting)
            {
                var cells=OrdinaryWaiting?(nativePort!=null||storageVisit!=null?new JohnStoryNameCell[0]:slot5Blocked!=null?slot5Blocked.ModernNameCells:ordinaryScreen.ModernNameCells):(initialFacility!=null&&!initialFacility.Finished) || (wildcardFacility!=null&&!wildcardFacility.Finished) || slot1Message3F || (portBlock!=null && !portBlock.Finished) || (event11!=null && !event11.Finished) || (event10!=null && !event10.Finished) || (event09!=null && !event09.Finished) || slot7Revisit || (slot7!=null && !slot7.Finished)?slot7Window.ModernNameCells:storyWindow.ModernNameCells;
                if(cells.Length>0)
                {
                    if(modernStoryNameFont==null)modernStoryNameFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},16);
                    var style=new GUIStyle(GUI.skin.label){font=modernStoryNameFont,fontSize=Mathf.Max(1,Mathf.RoundToInt(16*scale)),padding=new RectOffset(0,0,0,0),wordWrap=false};
                    style.normal.textColor=new Color32(palette[0],palette[1],palette[2],255);
                    foreach(var cell in cells)GUI.Label(new Rect((float)viewport.ScreenX(cell.X),(float)viewport.ScreenY(cell.Y),20*scale,24*scale),cell.Text,style);
                }
            }
        }
        private IEnumerator Capture()
        {
            yield return null;yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();
            bool ok=true;
            try
            {
                if(Screen.width!=640 || Screen.height!=480)throw new InvalidDataException("Capture requires 640x480.");
                var capture=new Texture2D(640,480,TextureFormat.RGB24,false);
                capture.ReadPixels(new Rect(0,0,640,480),0,0,false);capture.Apply();
                Color32[] actual=capture.GetPixels32();int different=0;
                for(int i=0;i<actual.Length;i++)
                    if(actual[i].r!=expected[i].r || actual[i].g!=expected[i].g || actual[i].b!=expected[i].b)different++;
                string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-sea2JohnCityCapture");
                string folder=at>=0?Path.GetFullPath(args[at+1]):Path.GetFullPath("Builds/JohnCityPlayerValidation");
                Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,"john-city-player.png"),capture.EncodeToPNG());
                Destroy(capture);
                if(different!=0)throw new InvalidDataException("GPU capture differs at "+different+" /307200 pixels.");
                Debug.Log("PASS JOHN_CITY_PLAYER 307200 actual GPU RGB pixels exact; SHA-locked portable bank; screenshot captured");
            }
            catch(Exception e){ok=false;Debug.LogError("JOHN_CITY_CAPTURE_FAILED "+e.Message);}
            Application.Quit(ok?0:1);
        }
        private void OnDestroy(){if(image!=null)Destroy(image);if(modernStoryNameFont!=null)Destroy(modernStoryNameFont);}
    }
}
