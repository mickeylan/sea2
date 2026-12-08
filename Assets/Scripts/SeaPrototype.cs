using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Sea2.Engine;

namespace Sea2.Prototype
{
    // Presentation only. Authoritative state transitions live in VoyageModel.
    public sealed class SeaPrototype : MonoBehaviour
    {
        private readonly VoyageModel model = new VoyageModel();
        private readonly UiText text = new UiText();
        // Proven successful CRT/resource/menu lifecycle: same owner through
        // modern logical polls, original initialization and ordinary NPC updates.
        // Modern naming is authorized; this does not reproduce original CPU Hz.
        private static readonly JohnRandomTimeline inputRandom=JohnRandomTimeline.AtPostCrt();
        private readonly JohnMenuInputPoll inputPoll=new JohnMenuInputPoll();
        public long CoveredInputDraws { get { return inputRandom.DrawCount; } }
        public uint CoveredInputRandomState { get { return inputRandom.State; } }
        internal JohnRandomTimeline CareerRandom { get { return inputRandom; } }
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<GameObject> occupants = new List<GameObject>();
        private Camera view;
        private SpriteRenderer ground, actor, marker;
        private Sprite harborMap, seaMap, person, ship;
        private Font chineseFont;
        private Texture2D originalSelection, originalMenuFrame, originalSelectionCursor;
        private Texture2D originalDetailsFrame, originalDetailsPortraits;
        private Texture2D originalConfirmationFrame, originalConfirmationChoices;
        private readonly Texture2D[] selectedConfirmationChoices=new Texture2D[2];
        private bool detailConfirmation;
        private int confirmationIndex;
        private readonly ConfirmationKeyboard modernConfirmation=new ConfirmationKeyboard();
        private readonly string[] sessionNames = new string[OriginalFrontEnd.CharacterCount];
        private ManualNameEntry nameEntry;
        // Selection handoff only; original runtime initialization is not yet supplied.
        public NewGameRequest PendingNewGame { get; private set; }
        private bool renameInvalid, focusName;
        private int lastCompositionFrame = -10, manualActionFrame = -10;
        private IMECompositionMode previousImeMode;
        private GUIStyle label, heading, button, message, statLabel, valueLabel, menuGlyph, nameInput;
        private Area shownArea = (Area)(-1);
        private float nextStep;
        private bool smoke;
        private bool inputTrace;
        private string lastInputState;
        private enum FrontScreen { Menu, Characters, Details, Exit, Harbor }
        private FrontScreen front;
        // Music ownership follows the actual visible frontend, not a timer.
        public bool TitleMusicRequested { get { return isActiveAndEnabled && front!=FrontScreen.Harbor; } }
        private int menuIndex, characterIndex;
        private string frontMessage;

        private void Start()
        {
            Application.targetFrameRate = 60;
            view = new GameObject("WorldCamera").AddComponent<Camera>();
            view.transform.SetParent(transform);
            view.orthographic = true;
            view.orthographicSize = 12;
            view.rect = new Rect(0, 0, 0.73f, 1);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color32(16, 32, 48, 255);
            harborMap = CreateMap(Area.Harbor);
            seaMap = CreateMap(Area.Sea);
            person = CreateActor(false);
            ship = CreateActor(true);
            ground = MakeSprite("Map", harborMap, 0);
            ground.transform.position = new Vector3(47.5f, -47.5f, 0);
            actor = MakeSprite("Player", person, 10);
            marker = MakeSprite("ActionPoint", person, 5);
            marker.color = new Color32(90, 235, 255, 255);
            for (int i = 0; i < model.OccupantCount; i++)
            {
                SpriteRenderer npc = MakeSprite("DynamicOccupant", person, 6);
                npc.color = new Color32(255, 133, 108, 255);
                npc.transform.position = new Vector3(model.OccupantX(i), -model.OccupantY(i), 0);
                occupants.Add(npc.gameObject);
            }
            chineseFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 20);
            owned.Add(chineseFont);
            originalSelection = LoadOriginalTexture("Selection", 640, 400);
            originalMenuFrame = LoadOriginalTexture("MenuFrame", 256, 144);
            originalSelectionCursor = LoadOriginalTexture("SelectionCursor", 75, 91);
            originalDetailsFrame = LoadOriginalTexture("DetailsFrame", 368, 240);
            originalDetailsPortraits = LoadOriginalTexture("DetailsPortraits", 384, 80);
            originalConfirmationFrame = LoadOriginalTexture("ConfirmationFrame", 192, 48);
            originalConfirmationChoices = LoadOriginalTexture("ConfirmationChoices", 144, 56);
            BuildConfirmationSelectionTextures();
            RefreshView();
            string[] args = Environment.GetCommandLineArgs();
            inputTrace = Array.IndexOf(args, "-sea2InputTrace") >= 0;
            // Explicit diagnostic switch for the existing harbor-only input test.
            if (Array.IndexOf(args, "-sea2HarborTest") >= 0) front = FrontScreen.Harbor;
            int index = Array.IndexOf(args, "-sea2SmokeDir");
            if (index >= 0 && index + 1 < args.Length)
            {
                smoke = true;
                StartCoroutine(SmokeTest(args[index + 1]));
            }
            Debug.Log("Sea2 input ready");
        }

        private Texture2D LoadOriginalTexture(string name, int width, int height)
        {
            // Keep original PNG pixels: do not pass through lossy texture import.
            TextAsset source = Resources.Load<TextAsset>("OriginalUi/" + name);
            if (source == null) throw new InvalidOperationException("Original UI resource missing: " + name);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            owned.Add(texture);
            if (!texture.LoadImage(source.bytes, false) || texture.width != width || texture.height != height)
                throw new InvalidOperationException("Original UI resource dimensions incorrect: " + name);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private void BuildConfirmationSelectionTextures()
        {
            byte[] png=Resources.Load<TextAsset>("OriginalUi/ConfirmationChoices").bytes,palette=null;
            for(int at=8;at+12<=png.Length;)
            {
                long length=((long)png[at]<<24)|((long)png[at+1]<<16)|((long)png[at+2]<<8)|png[at+3];
                if(length>png.Length-at-12)throw new System.IO.InvalidDataException("Choice PNG chunk extent");
                if(png[at+4]==80&&png[at+5]==76&&png[at+6]==84&&png[at+7]==69)
                {if(length!=48||palette!=null)throw new System.IO.InvalidDataException("Choice source palette");palette=new byte[48];Array.Copy(png,at+8,palette,0,48);}
                at+=12+(int)length;
            }
            if(palette==null)throw new System.IO.InvalidDataException("Choice PNG missing source palette");
            Color32[] source=originalConfirmationChoices.GetPixels32();byte[] raw=new byte[source.Length*4];
            for(int i=0;i<source.Length;i++){raw[i*4]=source[i].r;raw[i*4+1]=source[i].g;raw[i*4+2]=source[i].b;raw[i*4+3]=source[i].a;}
            for(int selection=0;selection<2;selection++)
            {
                byte[] selected=OriginalConfirmationSelection.Apply(raw,palette,selection);
                var texture=new Texture2D(144,56,TextureFormat.RGBA32,false);owned.Add(texture);
                texture.LoadRawTextureData(selected);texture.Apply(false,false);texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
                selectedConfirmationChoices[selection]=texture;
            }
        }

        private SpriteRenderer MakeSprite(string name, Sprite sprite, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform);
            SpriteRenderer result = go.AddComponent<SpriteRenderer>();
            result.sprite = sprite;
            result.sortingOrder = order;
            return result;
        }

        private Sprite FromTexture(Texture2D texture)
        {
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false, true);
            Sprite result = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 16);
            owned.Add(result);
            owned.Add(texture);
            return result;
        }

        private Sprite CreateMap(Area area)
        {
            const int size = VoyageModel.MapSize * 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                int x = px / 16, y = py / 16, sx = px % 16, sy = py % 16;
                bool water = area == Area.Sea || y >= 73;
                Color32 color;
                if (water)
                    color = (sy == 8 && (px + y * 7) % 31 < 12)
                        ? new Color32(40, 111, 142, 255) : new Color32(23, 78, 111, 255);
                else if (VoyageModel.IsBuilding(x, y))
                    color = y % 12 <= 5 ? new Color32(153, 76, 66, 255) : new Color32(198, 167, 119, 255);
                else
                    color = (sx == 0 || sy == 0) ? new Color32(147, 151, 133, 255) : new Color32(169, 175, 154, 255);
                if (area == Area.Harbor && y >= 67 && y <= 72 && x >= 46 && x <= 50)
                    color = sy == 0 ? new Color32(105, 76, 49, 255) : new Color32(187, 141, 77, 255);
                if (area == Area.Harbor)
                {
                    for (int i = 0; i < model.OccupantCount; i++)
                        if (Math.Abs(x - model.OccupantX(i)) <= 1 && Math.Abs(y - model.OccupantY(i)) <= 1)
                            color = sx == 0 || sy == 0 ? new Color32(176, 83, 67, 255) : new Color32(191, 145, 123, 255);
                }
                if (area == Area.Sea && x >= 46 && x <= 50 && y >= 45 && y <= 48)
                    color = y == 48 ? new Color32(186, 142, 80, 255) : new Color32(75, 130, 96, 255);
                pixels[(size - py - 1) * size + px] = color;
            }
            texture.SetPixels32(pixels);
            return FromTexture(texture);
        }

        private Sprite CreateActor(bool vessel)
        {
            Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[256];
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (vessel)
                {
                    if (y >= 2 && y <= 5 && x >= y - 1 && x <= 16 - y) c = new Color32(219, 157, 77, 255);
                    if (x == 8 && y >= 4 && y <= 14) c = new Color32(93, 60, 45, 255);
                    if (y >= 7 && y <= 13 && x >= 3 && x <= 7) c = new Color32(245, 237, 206, 255);
                }
                else
                {
                    if (x >= 5 && x <= 10 && y >= 9 && y <= 14) c = new Color32(248, 213, 155, 255);
                    if (x >= 4 && x <= 11 && y >= 3 && y <= 9) c = new Color32(235, 220, 108, 255);
                    if (y <= 3 && y >= 1 && (x == 5 || x == 6 || x == 9 || x == 10)) c = new Color32(48, 55, 67, 255);
                }
                pixels[y * 16 + x] = c;
            }
            texture.SetPixels32(pixels);
            return FromTexture(texture);
        }

        // Translated original menu byte: Space aliases Enter; never applied to
        // manual naming/IME, where a space is text rather than confirmation.
        public bool FrontKey(int ascii)
        {
            if(!enabled || nameEntry!=null || front==FrontScreen.Harbor)return false;
            if(ascii==32)ascii=13;
            if(ascii!=13)return false;
            ActivateFront();return true;
        }
        private void Update()
        {
            if (smoke) return;
            if (nameEntry != null)
            {
                if (!string.IsNullOrEmpty(Input.compositionString)) lastCompositionFrame = Time.frameCount;
                // Text editing/IME never drives menu navigation or world movement.
                return;
            }
            // One modern logical input poll, not a claim of original CPU Hz.
            // Mouse held-inner iterations do not cross13D90 again; OnGUI renders
            // and modern manual naming do not consume this source menu draw.
            if (front==FrontScreen.Menu || front==FrontScreen.Characters || (front==FrontScreen.Details && detailConfirmation))
                inputPoll.Step(inputRandom,Input.GetMouseButton(0),Input.GetMouseButtonDown(0));
            if (inputTrace && Input.anyKeyDown)
                Debug.Log("Sea2 input: frame=" + Time.frameCount + ";enter=" + Input.GetKeyDown(KeyCode.Return)
                    + ";escape=" + Input.GetKeyDown(KeyCode.Escape) + ";e=" + Input.GetKeyDown(KeyCode.E)
                    + ";w=" + Input.GetKeyDown(KeyCode.W) + ";mouse=" + Input.GetMouseButtonDown(0));
            if (front != FrontScreen.Harbor)
            {
                if(front==FrontScreen.Exit)
                {
                    if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Tab))modernConfirmation.Key(9);
                    bool? answer=null;
                    if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space))answer=modernConfirmation.Key(13);
                    else if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.N))answer=false;
                    else if(Input.GetKeyDown(KeyCode.Y))answer=true;
                    if(answer.HasValue){if(answer.Value)ActivateFront();else BackFromFront();}
                    return;
                }
                if(detailConfirmation && (Input.GetKeyDown(KeyCode.Y)||Input.GetKeyDown(KeyCode.N)))
                {ResolveDetailConfirmation(Input.GetKeyDown(KeyCode.Y));return;}
                if (Input.GetKeyDown(KeyCode.Escape)) BackFromFront();
                else if (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)) FrontKey(13);
                else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow)) ChangeFrontIndex(-1);
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow)) ChangeFrontIndex(1);
                return;
            }
            if (model.Pending != Confirmation.None)
            {
                if (Input.GetKeyDown(KeyCode.Return)) model.ResolveTransition(true);
                else if (Input.GetKeyDown(KeyCode.Escape)) model.ResolveTransition(false);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) { front = FrontScreen.Menu; return; }
            if (Input.GetKeyDown(KeyCode.R)) model.FillSupply();
            if (Input.GetKeyDown(KeyCode.E)) model.RequestTransition();
            if (model.Pending != Confirmation.None || Time.unscaledTime < nextStep) return;
            int dx = 0, dy = 0;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dy = -1;
            else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dy = 1;
            else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dx = -1;
            else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dx = 1;
            if (dx != 0 || dy != 0)
            {
                model.Move(dx, dy);
                nextStep = Time.unscaledTime + 0.12f;
            }
        }

        private void LateUpdate()
        {
            RefreshView();
            if (!inputTrace) return;
            string state = "front=" + front + ";character=" + characterIndex + ";area=" + model.CurrentArea
                + ";pending=" + model.Pending + ";x=" + model.X + ";y=" + model.Y
                + ";supply=" + model.Supply + ";day=" + model.Day + ";steps=" + model.SeaSteps
                + ";notice=" + (frontMessage ?? "") + ";message=" + model.MessageId + ";";
            if (state == lastInputState) return;
            lastInputState = state;
            Debug.Log("Sea2 state: " + state);
        }

        private void TraceButton(string action)
        {
            if (inputTrace) Debug.Log("Sea2 button: " + action + ";frame=" + Time.frameCount
                + ";hot=" + GUIUtility.hotControl + ";keyboard=" + GUIUtility.keyboardControl);
        }

        private void RefreshView()
        {
            if (view == null) return;
            bool showWorld = front == FrontScreen.Harbor;
            view.cullingMask = showWorld ? -1 : 0;
            view.rect = showWorld ? new Rect(0, 0, 0.73f, 1) : new Rect(0, 0, 1, 1);
            if (shownArea != model.CurrentArea)
            {
                shownArea = model.CurrentArea;
                bool harbor = shownArea == Area.Harbor;
                ground.sprite = harbor ? harborMap : seaMap;
                actor.sprite = harbor ? person : ship;
                marker.transform.position = harbor
                    ? new Vector3(VoyageModel.DockX, -VoyageModel.DockY, 0)
                    : new Vector3(VoyageModel.BeaconX, -VoyageModel.BeaconY, 0);
                foreach (GameObject npc in occupants) npc.SetActive(harbor);
            }
            actor.transform.position = new Vector3(model.X, -model.Y, 0);
            float halfHeight = view.orthographicSize;
            float halfWidth = Mathf.Min(47, halfHeight * view.aspect);
            float cx = GridCamera.ClampAxis(model.X, VoyageModel.MapSize, halfWidth);
            float cy = GridCamera.ClampAxis(model.Y, VoyageModel.MapSize, halfHeight);
            view.transform.position = new Vector3(cx, -cy, -10);
        }

        private void PrepareStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { font = chineseFont, fontSize = 19, wordWrap = true };
            label.normal.textColor = new Color32(226, 235, 228, 255);
            heading = new GUIStyle(label) { fontSize = 26, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { font = chineseFont, fontSize = 20, wordWrap = true };
            message = new GUIStyle(label) { fontSize = 21, alignment = TextAnchor.MiddleLeft };
            nameInput = new GUIStyle(GUI.skin.textField) { font = chineseFont, fontSize = 24 };
            // Engineering alignment only: label-to-value pairing remains
            // conditional on the original text engine's state.
            statLabel = new GUIStyle(label) { alignment = TextAnchor.MiddleRight, wordWrap = false };
            // The original prints values right aligned in three columns ("%3d").
            valueLabel = new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            // Temporary Simplified OS glyphs, NOT the original 16x14 bitmap font.
            menuGlyph = new GUIStyle(label) { fontSize = 14, wordWrap = false,
                alignment = TextAnchor.UpperLeft, padding = new RectOffset(0, 0, 0, 0) };
        }

        private static void FillPanel(Rect bounds, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void ChangeFrontIndex(int delta)
        {
            if (nameEntry != null) return;
            if (front == FrontScreen.Details && detailConfirmation)
            {
                confirmationIndex = (confirmationIndex + delta + 2) % 2;
                return;
            }
            if (front == FrontScreen.Menu) menuIndex = (menuIndex + delta + OriginalFrontEnd.MenuCount) % OriginalFrontEnd.MenuCount;
            if (front == FrontScreen.Characters) characterIndex = (characterIndex + delta + OriginalFrontEnd.CharacterCount) % OriginalFrontEnd.CharacterCount;
        }

        private void ActivateFront()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-titleMusicTest")>=0)
                Debug.Log("TITLE_TEST_ACTIVATE front="+front+" row="+menuIndex+" event="+(Event.current==null?"none":Event.current.type.ToString())+" stack="+Environment.StackTrace);
            if (nameEntry != null) return;
            frontMessage = null;
            if (front == FrontScreen.Menu)
            {
                if (menuIndex == 0) frontMessage = TextIds.UnimplementedLoad;
                else if (menuIndex == 1) front = FrontScreen.Characters;
                else if (menuIndex == 2) frontMessage = TextIds.UnimplementedSettings;
                else {front = FrontScreen.Exit;modernConfirmation.Reset();}
            }
            else if (front == FrontScreen.Characters)
            {
                front = FrontScreen.Details;
                detailConfirmation = false;
            }
            else if (front == FrontScreen.Details)
            {
                if (detailConfirmation) ResolveDetailConfirmation(confirmationIndex == 0);
                else { detailConfirmation = true; confirmationIndex = 0; }
            }
            else if (front == FrontScreen.Exit) Application.Quit(0);
        }

        private void PreviewTechnicalHarbor()
        {
            // This explicit engineering button is NEVER the original yes branch.
            if (detailConfirmation || nameEntry != null) return;
            model.Reset();
            nextStep = 0;
            frontMessage = null;
            front = FrontScreen.Harbor;
        }

        private void ResolveDetailConfirmation(bool accepted)
        {
            if (front != FrontScreen.Details || !detailConfirmation) return;
            detailConfirmation = false;
            if (accepted)
            {
                PendingNewGame = null;
                nameEntry = new ManualNameEntry(CurrentCharacterName());
                renameInvalid = false; focusName = true; lastCompositionFrame = -10;
                manualActionFrame = Time.frameCount;
                previousImeMode = Input.imeCompositionMode;
                Input.imeCompositionMode = IMECompositionMode.On;
                frontMessage = null;
            }
            else { frontMessage = null; front = FrontScreen.Characters; }
        }

        private string CurrentCharacterName()
        {
            return sessionNames[characterIndex] ?? text.Get(OriginalFrontEnd.Character(characterIndex).Name.Id);
        }

        private void ReviewManualName()
        {
            if (nameEntry == null || nameEntry.Reviewing) return;
            renameInvalid = !nameEntry.TryReview();
            modernConfirmation.Reset();
            manualActionFrame = Time.frameCount;
        }

        private void ResolveManualName(bool accepted)
        {
            if (nameEntry == null) return;
            if (accepted)
            {
                if (!nameEntry.Confirm()) return;
                PendingNewGame = new NewGameRequest(characterIndex, nameEntry);
                sessionNames[characterIndex] = PendingNewGame.FullName;
                frontMessage = TextIds.NewGamePending;
            }
            else
            {
                PendingNewGame = null;
                nameEntry.Cancel(); frontMessage = null;
                front = FrontScreen.Characters;
            }
            nameEntry = null;
            Input.imeCompositionMode = previousImeMode;
            if(accepted && PendingNewGame != null && PendingNewGame.CharacterSlot == 0)
                OriginalJohnCityPlayer.Begin(PendingNewGame, this);
        }

        private void DrawManualName()
        {
            // Modern text entry authorized by the user, NOT original keyboard art.
            bool composition = !string.IsNullOrEmpty(Input.compositionString)
                || Time.frameCount <= lastCompositionFrame + 1;
            Event e = Event.current;
            if (e.type == EventType.KeyDown && !composition)
            {
                if (e.keyCode == KeyCode.Escape)
                { ResolveManualName(false); e.Use(); return; }
                if(nameEntry.Reviewing && (e.keyCode==KeyCode.LeftArrow||e.keyCode==KeyCode.RightArrow||e.keyCode==KeyCode.UpArrow||e.keyCode==KeyCode.DownArrow||e.keyCode==KeyCode.Tab))
                {if(Input.GetKeyDown(e.keyCode))modernConfirmation.Key(9);e.Use();return;}
                if(nameEntry.Reviewing && (e.keyCode==KeyCode.Y||e.keyCode==KeyCode.N))
                {if(Input.GetKeyDown(e.keyCode))ResolveManualName(e.keyCode==KeyCode.Y);e.Use();return;}
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || (nameEntry.Reviewing && e.keyCode == KeyCode.Space))
                {
                    // Ignore opening-frame propagation and OS auto-repeat.
                    if (Time.frameCount > manualActionFrame && Input.GetKeyDown(e.keyCode))
                    { if (nameEntry.Reviewing) ResolveManualName(modernConfirmation.YesSelected); else ReviewManualName(); }
                    e.Use(); return;
                }
            }
            FillPanel(new Rect(300, 145, 680, 445), new Color32(30, 43, 51, 255));
            GUI.Box(new Rect(300, 145, 680, 445), GUIContent.none);
            GUI.Label(new Rect(340, 170, 600, 52), text.Get(TextIds.RenameTitle), heading);
            if (nameEntry.Reviewing)
                GUI.Label(new Rect(340, 250, 600, 110), text.Format(TextIds.ReviewName, nameEntry.FullName), heading);
            else
            {
                GUI.Label(new Rect(340, 245, 100, 38), text.Get(TextIds.GivenName), label);
                GUI.SetNextControlName("manual-given");
                nameEntry.Given = GUI.TextField(new Rect(450, 240, 470, 46), nameEntry.Given, 64, nameInput);
                GUI.Label(new Rect(340, 315, 100, 38), text.Get(TextIds.Surname), label);
                GUI.SetNextControlName("manual-surname");
                nameEntry.Surname = GUI.TextField(new Rect(450, 310, 470, 46), nameEntry.Surname, 64, nameInput);
                if (focusName)
                {
                    GUI.FocusControl("manual-given");
                    if (e.type == EventType.Repaint) focusName = false;
                }
            }
            GUI.Label(new Rect(340, 375, 600, 110), text.Get(renameInvalid ? TextIds.RenameInvalid : TextIds.RenameHelp), label);
            GUI.enabled = !composition && Time.frameCount > manualActionFrame;
            if (GUI.Button(new Rect(340, 510, 260, 52), (nameEntry.Reviewing&&modernConfirmation.YesSelected?"> ":"")+text.Get(TextIds.Confirm), button))
            { if (nameEntry.Reviewing) ResolveManualName(true); else ReviewManualName(); }
            if (GUI.Button(new Rect(660, 510, 260, 52), (nameEntry.Reviewing&&!modernConfirmation.YesSelected?"> ":"")+text.Get(TextIds.Cancel), button)) ResolveManualName(false);
            GUI.enabled = true;
        }

        private void BackFromFront()
        {
            if (nameEntry != null) { ResolveManualName(false); return; }
            detailConfirmation = false;
            frontMessage = null;
            front = front == FrontScreen.Details ? FrontScreen.Characters : FrontScreen.Menu;
        }

        private static Rect OriginalPortraitBounds(int slot)
        {
            OriginalCharacter character = OriginalFrontEnd.Character(slot);
            return new Rect(character.PortraitX, character.PortraitY, 64, 80);
        }

        private static Matrix4x4 OriginalCanvasMatrix()
        {
            // 640x400 is the original menu's logical coordinate space, not a
            // fixed window/output texture requirement. Share presentation policy
            // with the city and inverse input mapping for HD-sized windows.
            var viewport = new GameViewport(Screen.width, Screen.height, 640, 400, true);
            float scale = (float)viewport.Scale;
            return Matrix4x4.TRS(new Vector3(Mathf.Floor((float)viewport.X),
                Mathf.Floor((float)viewport.Y), 0), Quaternion.identity,
                new Vector3(scale, scale, 1));
        }

        private void DrawOriginalSelection()
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            FillPanel(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            GUI.matrix = OriginalCanvasMatrix();
            GUI.DrawTexture(new Rect(0, 0, 640, 400), originalSelection, ScaleMode.StretchToFill, false);
            // MAIN26564 ->24524 mode80 ->232f1: four inclusive index4
            // rectangles. Texture preserves transparent center, no guessed art.
            Rect selected = OriginalPortraitBounds(characterIndex);
            GUI.DrawTexture(new Rect(selected.x - 5, selected.y - 5, 75, 91),
                originalSelectionCursor, ScaleMode.StretchToFill, true);
            // Invisible source-position hit regions, not invented button art.
            for (int i = 0; i < OriginalFrontEnd.CharacterCount; i++)
                if (GUI.Button(OriginalPortraitBounds(i), GUIContent.none, GUIStyle.none))
                { TraceButton("original-portrait-" + i); characterIndex = i; ActivateFront(); }
            GUI.matrix = previous;
        }

        private static Rect OriginalMenuRow(int row)
        {
            // MAIN238cf adds 16 before the loop. Old report omitted that add.
            return new Rect(200, 64 + row * 32, 240, 16);
        }

        private void DrawOriginalMenuSlice()
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = OriginalCanvasMatrix();
            GUI.DrawTexture(new Rect(192, 48, 256, 144), originalMenuFrame, ScaleMode.StretchToFill, false);
            // Actual selected row uses ff mask XOR7 (232ad), not the aa55
            // disabled-item stipple at DATA1 record14 offset280.
            Color32 paper = originalMenuFrame.GetPixel(16, 16);
            for (int i = 0; i < OriginalFrontEnd.MenuCount; i++)
            {
                Rect row = OriginalMenuRow(i);
                bool selected = menuIndex == i;
                if (selected) FillPanel(row, Color.black);
                menuGlyph.normal.textColor = selected ? paper : (Color)Color.black;
                string caption = text.Get(OriginalFrontEnd.Menu(i).Id);
                // Source MENU38 byte lengths22/28/20/20 include spaces. The
                // second row starts with a blank 8130 glyph, not extra wording.
                int firstX = i == 0 ? 232 : i == 1 ? 224 : 240;
                int advance = i == 0 ? 32 : 48;
                // OS font ascenders/line metrics can exceed Rect height;
                // clip explicitly so a temporary glyph cannot paint the frame.
                GUI.BeginGroup(row);
                if (caption.Length == (i == 0 ? 6 : i == 1 ? 5 : 4))
                    for (int glyph = 0; glyph < caption.Length; glyph++)
                        GUI.Label(new Rect(firstX - row.x + glyph * advance, 0, 16, 16), caption[glyph].ToString(), menuGlyph);
                else GUI.Label(new Rect(8, 0, 224, 16), caption, menuGlyph);
                GUI.EndGroup();
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                { TraceButton("original-menu-" + i); menuIndex = i; ActivateFront(); }
            }
            GUI.matrix = previous;
        }

        // MESSAGE3a7 ESC C6 -> DS8a27 -> glyph BX low byte -> opaque
        // callback10653 foreground planes. NORMAL palette6 is RGB243,162,97;
        // source window C0/B7 and age3ab C0 keep other text black on paper7.
        // F5/F1's8a29 state write is NOT interpreted as a font/shadow effect.
        private static readonly Color32 OriginalDetailHeadingColor = new Color32(243, 162, 97, 255);

        private void DrawDetailCells(string caption, int column, int y, int width = 2, int gap = 0,
            bool sourceHeading = false)
        {
            // Temporary Simplified OS glyphs. Cell geometry is source-derived;
            // this deliberately does not pass them off as original bitmap art.
            menuGlyph.normal.textColor = sourceHeading ? (Color)OriginalDetailHeadingColor : Color.black;
            for (int i = 0; i < caption.Length; i++)
            {
                Rect cell = new Rect((column + i * (width + gap)) * 8, y, width * 8, 16);
                GUI.BeginGroup(cell);
                GUI.Label(new Rect(0, 0, cell.width, 16), caption[i].ToString(), menuGlyph);
                GUI.EndGroup();
            }
        }

        private static Vector2 OriginalProfileCell(int index)
        {
            // MAIN26491 starts at column34,Y160. With window indent32/right73,
            // two-column glyphs wrap AFTER column72: first20, then21 per row.
            if (index < 20) return new Vector2((34 + index * 2) * 8, 160);
            return new Vector2((32 + (index - 20) % 21 * 2) * 8, 176 + (index - 20) / 21 * 16);
        }

        private void DrawOriginalDetails()
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            FillPanel(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            GUI.matrix = OriginalCanvasMatrix();
            GUI.DrawTexture(new Rect(0, 0, 640, 400), originalSelection, ScaleMode.StretchToFill, false);
            GUI.DrawTexture(new Rect(240, 32, 368, 240), originalDetailsFrame, ScaleMode.StretchToFill, false);
            GUI.DrawTextureWithTexCoords(new Rect(256, 48, 64, 80), originalDetailsPortraits,
                new Rect(characterIndex / 6f, 0, 1f / 6f, 1), false);
            OriginalCharacter character = OriginalFrontEnd.Character(characterIndex);
            // Do not split manual Unicode surrogate pairs/combining marks.
            if (sessionNames[characterIndex] == null) DrawDetailCells(text.Get(character.Name.Id), 41, 48);
            else
            {
                menuGlyph.normal.textColor = Color.black;
                GUI.BeginGroup(new Rect(328, 48, 272, 16));
                GUI.Label(new Rect(0, 0, 272, 16), CurrentCharacterName(), menuGlyph);
                GUI.EndGroup();
            }
            DrawDetailCells(text.Get(OriginalFrontEnd.AgeHeading.Id), 42, 80, sourceHeading: true);
            DrawDetailCells(character.Age.ToString().PadLeft(3), 47, 80, 1);
            DrawDetailCells(text.Get(OriginalFrontEnd.AgeUnitText.Id), 50, 80);
            DrawDetailCells(text.Get(OriginalFrontEnd.SkillHeadingText.Id), 42, 112, sourceHeading: true);
            for (int stat = 0; stat < OriginalFrontEnd.StatCount; stat++)
            {
                int column = (stat & 1) == 0 ? 54 : 65;
                int y = (5 + stat / 2) * 16;
                // Raw vectors/existing label pairing are unchanged. Only the
                // bounded NORMAL foreground chain is restored, not full callbacks.
                string caption = text.Get(OriginalFrontEnd.AttributeLabel((CharacterStat)stat).Id);
                DrawDetailCells(caption, column, y, 2, stat < 2 ? 0 : 2, true);
                DrawDetailCells(character.Attribute((CharacterStat)stat).ToString().PadLeft(3), column + 6, y, 1);
            }
            // MAIN26471..2648c prints the source skill string at44cols,Y128;
            // DS:a374/8ec preserves even the two identical gunnery bindings.
            DrawDetailCells(text.Get(character.Skill.Id), 44, 128);
            string profile = text.Get(character.Profile.Id);
            for (int i = 0; i < profile.Length; i++)
            {
                Vector2 cell = OriginalProfileCell(i);
                DrawDetailCells(profile[i].ToString(), (int)cell.x / 8, (int)cell.y);
            }
            if (detailConfirmation) DrawOriginalConfirmation();
            GUI.matrix = previous;
            // Engineering controls below the source choices' lowestY312.
            FillPanel(new Rect(0, 644, 1280, 156), new Color32(15, 22, 27, 255));
            GUI.enabled = !detailConfirmation && nameEntry == null;
            if (GUI.Button(new Rect(40, 650, 250, 44), text.Get(TextIds.ReturnToSelection), button)) BackFromFront();
            if (GUI.Button(new Rect(310, 650, 390, 44), text.Get(TextIds.PreviewConfirmation), button)) ActivateFront();
            if (GUI.Button(new Rect(720, 650, 520, 44), text.Get(TextIds.PreviewHarbor), button)) PreviewTechnicalHarbor();
            GUI.enabled = true;
            string notice = detailConfirmation ? TextIds.ConfirmationNotice : frontMessage ?? TextIds.FrontNotice;
            GUI.Label(new Rect(40, 706, 1200, 90), text.Get(notice), label);
            if (detailConfirmation)
                GUI.Label(new Rect(40, 760, 1200, 32), text.Get(confirmationIndex == 0 ? TextIds.Confirm : TextIds.Cancel), label);
            if (nameEntry != null) DrawManualName();
        }

        private static Rect OriginalConfirmationChoice(int slot, int choice)
        {
            // Source sentinel branch:unroundedX372;23a71 makes hitX+16+64*i,
            // hitY+22,48x20. Draw origin rounds down8 independently.
            return new Rect(388 + choice * 64, OriginalFrontEnd.ConfirmationY(slot) + 62, 48, 20);
        }

        private void DrawOriginalConfirmation()
        {
            int y = OriginalFrontEnd.ConfirmationY(characterIndex);
            GUI.DrawTexture(new Rect(320, y, 192, 48), originalConfirmationFrame, ScaleMode.StretchToFill, false);
            DrawDetailCells(text.Get(OriginalFrontEnd.ConfirmPromptText.Id), 42, y + 16);
            GUI.DrawTexture(new Rect(368, y + 40, 144, 56), selectedConfirmationChoices[confirmationIndex], ScaleMode.StretchToFill, false);
            // Source48x20 palette-XOR7 highlight now follows keyboard selection;
            // hit rectangles and bitmap positions remain the original ones.
            for (int i = 0; i < 2; i++)
                if (GUI.Button(OriginalConfirmationChoice(characterIndex, i), GUIContent.none, GUIStyle.none))
                {
                    TraceButton("original-character-confirm-" + i);
                    ResolveDetailConfirmation(i == 0);
                }
        }

        private void DrawFront()
        {
            FillPanel(new Rect(0, 0, 1280, 800), new Color32(15, 22, 27, 255));
            GUI.Label(new Rect(60, 45, 1160, 60), text.Get(TextIds.MenuTitle), heading);
            GUI.Label(new Rect(60, 675, 1160, 100), text.Get(TextIds.FrontNotice), label);
            if (front == FrontScreen.Menu)
            {
                DrawOriginalMenuSlice();
                if (frontMessage != null) GUI.Label(new Rect(60, 600, 1160, 65), text.Get(frontMessage), label);
            }
            else if (front == FrontScreen.Exit)
            {
                GUI.Label(new Rect(380, 245, 520, 70), text.Get(TextIds.ExitConfirm), heading);
                if (GUI.Button(new Rect(380, 360, 230, 60), (modernConfirmation.YesSelected?"> ":"")+text.Get(TextIds.Confirm), button)) ActivateFront();
                if (GUI.Button(new Rect(670, 360, 230, 60), (!modernConfirmation.YesSelected?"> ":"")+text.Get(TextIds.Cancel), button)) BackFromFront();
            }
            else
            {
                GUI.Label(new Rect(60, 120, 1160, 50), text.Get(TextIds.SelectCharacter), heading);
                for (int i = 0; i < OriginalFrontEnd.CharacterCount; i++)
                {
                    GUI.enabled = front == FrontScreen.Characters;
                    if (GUI.Button(new Rect(60, 185 + i * 70, 360, 58),
                        (characterIndex == i ? "> " : "") + text.Get(OriginalFrontEnd.Character(i).Name.Id), button))
                    { characterIndex = i; ActivateFront(); }
                }
                GUI.enabled = true;
                OriginalCharacter character = OriginalFrontEnd.Character(characterIndex);
                GUI.Label(new Rect(480, 185, 720, 60), text.Get(character.Name.Id), heading);
                DrawAttributes(character, 250);
                GUI.Label(new Rect(480, 425, 720, 145), text.Get(character.Profile.Id), label);
                if (front == FrontScreen.Details && GUI.Button(new Rect(480, 575, 720, 60), text.Get(TextIds.PreviewHarbor), button)) ActivateFront();
                if (GUI.Button(new Rect(60, 620, 360, 42), text.Get(front == FrontScreen.Details ? TextIds.ReturnToSelection : TextIds.BackToMenu), button)) BackFromFront();
            }
        }

        // Functional preview of the report's four-row interpretation. Label
        // pairing still needs cursor-escape evidence; this is not original
        // pixel-layout reproduction or proof of final new-voyage values.
        // The numeric source format is "%3d"; local spacing is engineering UI.
        private void DrawAttributes(OriginalCharacter character, float top)
        {
            const float rowHeight = 44f;
            const float headingX = 480f, ageValueX = 565f;
            const float labelAX = 650f, valueAX = 740f;
            const float labelBX = 900f, valueBX = 990f;

            GUI.Label(new Rect(headingX, top, 80, 30), text.Get(OriginalFrontEnd.AgeHeading.Id), label);
            GUI.Label(new Rect(ageValueX, top, 75, 30),
                character.Age.ToString().PadLeft(3) + text.Get(OriginalFrontEnd.AgeUnitText.Id), valueLabel);
            DrawStat(character, CharacterStat.Command, labelAX, valueAX, top);
            DrawStat(character, CharacterStat.Seamanship, labelBX, valueBX, top);

            float second = top + rowHeight;
            DrawStat(character, CharacterStat.Knowledge, labelAX, valueAX, second);
            DrawStat(character, CharacterStat.Intuition, labelBX, valueBX, second);

            float third = top + 2f * rowHeight;
            GUI.Label(new Rect(headingX, third, 80, 30), text.Get(OriginalFrontEnd.SkillHeadingText.Id), label);
            DrawStat(character, CharacterStat.Courage, labelAX, valueAX, third);
            DrawStat(character, CharacterStat.Swordsmanship, labelBX, valueBX, third);

            float fourth = top + 3f * rowHeight;
            DrawStat(character, CharacterStat.Charm, labelAX, valueAX, fourth);
        }

        private void DrawStat(OriginalCharacter character, CharacterStat stat, float labelX, float valueX, float y)
        {
            GUI.Label(new Rect(labelX, y, 90, 30), text.Get(OriginalFrontEnd.AttributeLabel(stat).Id), statLabel);
            GUI.Label(new Rect(valueX, y, 60, 30), character.Attribute(stat).ToString().PadLeft(3), valueLabel);
        }

        private void OnGUI()
        {
            if (view == null) return;
            PrepareStyles();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 1280f, Screen.height / 800f, 1));
            if (inputTrace && (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp))
                Debug.Log("Sea2 gui: " + Event.current.type + ";point=" + Event.current.mousePosition
                    + ";hot=" + GUIUtility.hotControl + ";keyboard=" + GUIUtility.keyboardControl);
            if (front == FrontScreen.Characters) { DrawOriginalSelection(); return; }
            if (front == FrontScreen.Details) { DrawOriginalDetails(); return; }
            if (front != FrontScreen.Harbor) { DrawFront(); return; }
            GUI.Label(new Rect(20, 20, 870, 40), text.Format(TextIds.Captain, CurrentCharacterName()), label);
            GUI.enabled = model.Pending == Confirmation.None;
            if (GUI.Button(new Rect(20, 68, 220, 42), text.Get(TextIds.BackToMenu), button)) front = FrontScreen.Menu;
            GUI.enabled = true;
            // The world camera clears only its viewport; the sidebar must clear
            // itself opaquely or old labels persist between frames/transitions.
            FillPanel(new Rect(934, 0, 346, 800), new Color32(15, 22, 27, 255));
            GUI.Box(new Rect(944, 0, 336, 800), GUIContent.none);
            GUI.Label(new Rect(966, 24, 294, 72), text.Get(TextIds.Title), heading);
            GUI.Label(new Rect(966, 112, 294, 44), text.Get(model.CurrentArea == Area.Harbor ? TextIds.Harbor : TextIds.Sea), heading);
            GUI.Label(new Rect(966, 160, 294, 55), text.Format(TextIds.DayStatus, model.Day, model.SeaSteps), label);
            GUI.Label(new Rect(966, 211, 294, 32), text.Format(TextIds.PositionStatus, model.X, model.Y), label);
            GUI.Label(new Rect(966, 249, 294, 44), text.Format(TextIds.SupplyStatus, model.Supply, VoyageModel.Capacity), heading);
            bool modal = model.Pending != Confirmation.None;
            GUI.enabled = !modal;
            if (model.CurrentArea == Area.Harbor && GUI.Button(new Rect(966, 302, 290, 44), text.Get(TextIds.FillSupply), button))
            { TraceButton("fill"); model.FillSupply(); }
            if (GUI.Button(new Rect(966, 360, 290, 44), text.Get(model.CurrentArea == Area.Harbor ? TextIds.Depart : TextIds.Return), button))
            { TraceButton("request"); model.RequestTransition(); }
            GUI.Label(new Rect(966, 428, 294, 35), text.Get(TextIds.MoveHelp), label);
            GUI.Label(new Rect(966, 469, 294, 90), text.Get(TextIds.ActionHelp), label);
            GUI.Label(new Rect(966, 568, 294, 80), text.Get(TextIds.SupplyRule), label);
            GUI.Label(new Rect(966, 657, 294, 73), text.Get(TextIds.PrototypeNotice), label);
            if (GUI.Button(new Rect(966, 746, 290, 38), text.Get(TextIds.Reset), button)) model.Reset();
            GUI.enabled = true;
            GUI.Box(new Rect(20, 694, 896, 86), GUIContent.none);
            GUI.Label(new Rect(36, 700, 858, 74), text.Get(model.MessageId), message);
            Vector3 point = view.WorldToScreenPoint(marker.transform.position);
            GUI.Label(new Rect(point.x * 1280 / Screen.width - 65, (Screen.height - point.y) * 800 / Screen.height - 60, 160, 32), text.Get(TextIds.Dock), label);
            if (model.CurrentArea == Area.Harbor)
            {
                foreach (GameObject npc in occupants)
                {
                    point = view.WorldToScreenPoint(npc.transform.position);
                    GUI.Label(new Rect(point.x * 1280 / Screen.width - 40, (Screen.height - point.y) * 800 / Screen.height - 46, 110, 30), text.Get(TextIds.Occupant), label);
                }
            }
            if (modal)
            {
                FillPanel(new Rect(300, 235, 640, 270), new Color32(30, 43, 51, 255));
                GUI.Box(new Rect(300, 235, 640, 270), GUIContent.none);
                GUI.Label(new Rect(340, 270, 560, 70), text.Get(model.Pending == Confirmation.Depart ? TextIds.DepartConfirm : TextIds.ReturnConfirm), heading);
                if (GUI.Button(new Rect(340, 390, 240, 60), text.Get(TextIds.Confirm), button))
                { TraceButton("confirm"); model.ResolveTransition(true); }
                if (GUI.Button(new Rect(660, 390, 240, 60), text.Get(TextIds.Cancel), button))
                { TraceButton("cancel"); model.ResolveTransition(false); }
            }
        }

        private static void Require(bool condition, string assertion)
        {
            if (condition) return;
            Debug.LogError("FAIL Sea2 Player smoke: " + assertion);
            Application.Quit(1);
            throw new InvalidOperationException(assertion);
        }

        private IEnumerator Capture(string directory, string name)
        {
            RefreshView();
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(directory, name + ".png");
            if (File.Exists(path)) File.Delete(path); // Never accept an earlier run's image.
            ScreenCapture.CaptureScreenshot(path);
            float deadline = Time.realtimeSinceStartup + 5;
            do { yield return new WaitForSecondsRealtime(0.1f); }
            while ((!File.Exists(path) || new FileInfo(path).Length <= 1024)
                && Time.realtimeSinceStartup < deadline);
            Require(File.Exists(path) && new FileInfo(path).Length > 1024, "fresh screenshot " + name);
        }

        // Opt-in, local validation only. Not a save/load path or normal gameplay.
        private IEnumerator SmokeTest(string directory)
        {
            Directory.CreateDirectory(directory);
            yield return null;
            Require(chineseFont.HasCharacter('\u6e2f') && chineseFont.HasCharacter('\u822a'), "Chinese glyphs available");
            Require(front == FrontScreen.Menu && model.Supply == 0, "normal startup is menu, not harbor");
            Require(originalMenuFrame != null && originalMenuFrame.width == 256 && originalMenuFrame.height == 144
                && originalMenuFrame.filterMode == FilterMode.Point, "original menu frame loaded without smoothing");
            for (int row = 0; row < 4; row++)
            {
                Rect bounds = OriginalMenuRow(row);
                Require(bounds.x == 200 && bounds.y == 64 + row * 32 && bounds.width == 240 && bounds.height == 16,
                    "source menu row includes16-pixel prologue offset");
            }
            yield return Capture(directory, "title");
            menuIndex = 0; ActivateFront();
            Require(front == FrontScreen.Menu && frontMessage == TextIds.UnimplementedLoad && model.Supply == 0, "load does not invent or read saves");
            menuIndex = 2; ActivateFront();
            Require(front == FrontScreen.Menu && frontMessage == TextIds.UnimplementedSettings, "settings pending is explicit");
            menuIndex = 3; ActivateFront();
            Require(front == FrontScreen.Exit, "exit asks for confirmation");
            BackFromFront();
            Require(front == FrontScreen.Menu, "exit cancel returns to menu");
            menuIndex = 1; ActivateFront();
            Require(front == FrontScreen.Characters, "new voyage selects characters");
            Require(originalSelection != null && originalSelection.width == 640 && originalSelection.height == 400
                && originalSelection.filterMode == FilterMode.Point, "original selection PNG loaded without smoothing");
            Require(originalSelectionCursor != null && originalSelectionCursor.width == 75
                && originalSelectionCursor.height == 91 && originalSelectionCursor.filterMode == FilterMode.Point,
                "source selection outline loaded without smoothing");
            for (int slot = 0; slot < OriginalFrontEnd.CharacterCount; slot++)
            {
                Rect bounds = OriginalPortraitBounds(slot);
                Require(bounds.x - 5 >= 0 && bounds.x + 69 < 640 && bounds.y - 5 >= 0 && bounds.y + 85 < 400,
                    "source outline remains inside logical canvas");
                Require(bounds.width == 64 && bounds.height == 80 && bounds.Contains(bounds.center), "source portrait hit region");
                for (int other = slot + 1; other < OriginalFrontEnd.CharacterCount; other++)
                    Require(!bounds.Overlaps(OriginalPortraitBounds(other)), "portrait hit regions do not overlap");
            }
            Require(OriginalDetailHeadingColor.r == 243 && OriginalDetailHeadingColor.g == 162
                && OriginalDetailHeadingColor.b == 97 && OriginalDetailHeadingColor.a == 255,
                "source C6 NORMAL heading palette,not inferred F5 effect");
            Require(originalDetailsFrame != null && originalDetailsFrame.width == 368 && originalDetailsFrame.height == 240
                && originalDetailsFrame.filterMode == FilterMode.Point, "source details variant1 frame loaded");
            Require(originalDetailsPortraits != null && originalDetailsPortraits.width == 384 && originalDetailsPortraits.height == 80
                && originalDetailsPortraits.filterMode == FilterMode.Point, "six source details portraits loaded");
            Require(OriginalProfileCell(0) == new Vector2(272, 160) && OriginalProfileCell(19) == new Vector2(576, 160)
                && OriginalProfileCell(20) == new Vector2(256, 176) && OriginalProfileCell(41) == new Vector2(256, 192),
                "source profile first20 then21 columns; conditional LF is not unconditional");
            ChangeFrontIndex(-1); Require(characterIndex == 5, "selection wraps backward");
            ChangeFrontIndex(1); Require(characterIndex == 0, "selection wraps forward");
            yield return Capture(directory, "characters");
            for (int i = 0; i < OriginalFrontEnd.CharacterCount; i++)
            {
                characterIndex = i;
                yield return Capture(directory, "selection" + i);
                ActivateFront();
                Require(front == FrontScreen.Details && model.Supply == 0 && model.Day == 1, "details never initialize voyage or charge");
                string name = text.Get(OriginalFrontEnd.Character(i).Name.Id);
                foreach (char glyph in name) Require(chineseFont.HasCharacter(glyph), "name glyph " + glyph);
                OriginalText skill = OriginalFrontEnd.Character(i).Skill;
                string skillCaption = text.Get(skill.Id);
                Require(skillCaption.Length == skill.Traditional.Length && skillCaption.Length <= 4,
                    "literal Simplified skill preserves original cell count");
                foreach (char glyph in skillCaption) Require(chineseFont.HasCharacter(glyph), "skill glyph " + glyph);
                Require(352 + skillCaption.Length * 16 <= 416, "skill text ends before charm label");
                string profile = text.Get(OriginalFrontEnd.Character(i).Profile.Id);
                Require(profile.Length == OriginalFrontEnd.Character(i).Profile.Traditional.Length,
                    "literal Simplified profile preserves original glyph-cell count");
                foreach (char glyph in profile) Require(chineseFont.HasCharacter(glyph), "profile glyph " + glyph);
                Vector2 last = OriginalProfileCell(profile.Length - 1);
                Require(last.x + 16 <= 600 && last.y + 16 <= 264, "complete profile remains inside original window");
                yield return Capture(directory, "character" + i);
                ActivateFront();
                Require(detailConfirmation && confirmationIndex == 0 && front == FrontScreen.Details,
                    "Enter opens original confirmation,not technical harbor");
                Require(originalConfirmationFrame.width == 192 && originalConfirmationFrame.height == 48
                    && originalConfirmationFrame.filterMode == FilterMode.Point
                    && originalConfirmationChoices.width == 144 && originalConfirmationChoices.height == 56
                    && originalConfirmationChoices.filterMode == FilterMode.Point, "source confirmation bitmaps point sampled");
                Require(OriginalFrontEnd.ConfirmationY(i) == (i == 0 || i == 4 ? 200 : 216), "source fullwidth profile cursor popupY");
                Rect yes = OriginalConfirmationChoice(i, 0), no = OriginalConfirmationChoice(i, 1);
                Require(yes.width == 48 && yes.height == 20 && yes.x == 388 && no.x == 452
                    && !yes.Overlaps(no), "source yes/no hit rectangles");
                PreviewTechnicalHarbor();
                Require(front == FrontScreen.Details && detailConfirmation, "modal blocks technical harbor");
                ChangeFrontIndex(-1);
                Require(confirmationIndex == 1 && characterIndex == i, "modal selection wraps independently of character");
                ChangeFrontIndex(1);
                Require(confirmationIndex == 0, "modal selection wraps forward");
                yield return Capture(directory, "character-confirm" + i);
                ActivateFront();
                Require(!detailConfirmation && front == FrontScreen.Details && nameEntry != null
                    && nameEntry.FullName == name && model.Supply == 0 && model.Day == 1,
                    "yes opens manual input with original defaults,no initialization");
                ResolveDetailConfirmation(true);
                PreviewTechnicalHarbor(); ChangeFrontIndex(1); ActivateFront();
                Require(front == FrontScreen.Details && nameEntry != null && characterIndex == i && model.Supply == 0,
                    "manual modal blocks duplicate confirmation,navigation and technical harbor");
                nameEntry.Given = "海风"; nameEntry.Surname = "远航";
                if (i == 0) yield return Capture(directory, "manual-name");
                ReviewManualName();
                Require(nameEntry.Reviewing && nameEntry.FullName == "海风·远航" && sessionNames[i] == null,
                    "review does not commit draft");
                if (i == 0) yield return Capture(directory, "manual-name-review");
                ResolveManualName(false);
                Require(front == FrontScreen.Characters && sessionNames[i] == null, "cancel leaves template/session unchanged");
                ActivateFront(); ActivateFront();
                ChangeFrontIndex(1); ActivateFront();
                Require(front == FrontScreen.Characters && characterIndex == i && !detailConfirmation,
                    "no returns to source selection without changing character");
                ActivateFront(); ActivateFront();
                BackFromFront();
                Require(front == FrontScreen.Characters && characterIndex == i, "details cancel preserves selection");
            }
            // Commit once, then reject a later edit; other slots stay unchanged.
            characterIndex = 0; ActivateFront(); ActivateFront(); ActivateFront();
            nameEntry.Given = "海风"; nameEntry.Surname = "远航";
            ReviewManualName(); ResolveManualName(true); ResolveManualName(true);
            Require(nameEntry == null && CurrentCharacterName() == "海风·远航" && front == FrontScreen.Details
                && frontMessage == TextIds.NewGamePending && model.Supply == 0 && model.Day == 1,
                "accepted manual name retained once,not world initialization");
            Require(PendingNewGame != null && PendingNewGame.CharacterSlot == 0
                && PendingNewGame.FullName == CurrentCharacterName()
                && PendingNewGame.InitializationState == NewGameInitializationState.Uninitialized,
                "confirmed John selection creates uninitialized immutable handoff");
            NewGameRequest confirmedRequest = PendingNewGame;
            ResolveManualName(true);
            Require(object.ReferenceEquals(confirmedRequest, PendingNewGame), "duplicate confirm cannot replace handoff");
            Require(OriginalFrontEnd.Character(0).Name.Simplified == "约翰·法雷尔" && sessionNames[1] == null,
                "custom name isolated from source templates and other slots");
            yield return Capture(directory, "manual-name-saved");
            ActivateFront(); ActivateFront();
            Require(nameEntry.Given == "海风" && nameEntry.Surname == "远航", "reopen prefills session name");
            nameEntry.Given = "new"; ReviewManualName(); ResolveManualName(false);
            Require(CurrentCharacterName() == "海风·远航", "later cancellation restores prior accepted name");
            BackFromFront(); Require(front == FrontScreen.Menu, "selection cancel returns to menu");
            menuIndex = 1; ActivateFront(); characterIndex = 4; ActivateFront(); PreviewTechnicalHarbor();
            Require(front == FrontScreen.Harbor && characterIndex == 4, "explicit technical harbor preview");
            yield return Capture(directory, "harbor");
            Require(!model.RequestTransition(), "empty departure rejected");
            Require(model.FillSupply() && model.RequestTransition(), "supply and prompt");
            yield return Capture(directory, "confirmation");
            Require(!model.Move(1, 0), "modal pauses movement");
            Require(!model.ResolveTransition(false) && model.Supply == 100, "cancel preserves supply");
            Require(model.RequestTransition() && model.ResolveTransition(true), "departure commit");
            Require(model.CurrentArea == Area.Sea && model.Supply == 99, "sea and supply");
            yield return Capture(directory, "sea");
            for (int i = 0; i < 6; i++) { Require(model.Move(1, 0), "east"); Require(model.Move(-1, 0), "west"); }
            Require(model.Day == 2 && model.Supply == 98, "daily maintenance");
            Require(model.Move(0, -1) && model.RequestTransition() && model.ResolveTransition(true), "return commit");
            Require(model.CurrentArea == Area.Harbor && model.Y == 69 && model.Supply == 98, "harbor restored");
            yield return Capture(directory, "returned");
            Debug.Log("PASS Sea2 Player smoke: original menu -> six sourced profiles -> cancel -> explicit technical harbor -> supply -> depart -> day -> return; name glyphs; 27 screenshots including manual editing/review/accepted; model smoke,not native IME verification");
            Application.Quit(0);
        }

        private void OnDestroy()
        {
            if (nameEntry != null) Input.imeCompositionMode = previousImeMode;
            foreach (UnityEngine.Object resource in owned) if (resource != null) Destroy(resource);
        }
    }
}
