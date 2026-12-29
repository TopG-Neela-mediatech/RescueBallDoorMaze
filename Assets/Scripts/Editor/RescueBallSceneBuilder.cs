#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze.EditorTools
{
    /// <summary>
    /// Builds the Rescue Ball gameplay scene (landscape, UI only) and its LevelData assets from Docs/Tools/levels.json.
    /// Tools > Rescue Ball > Build Scene. Safe to re-run: it rebuilds MainCanvas and Scripts, and keeps the back button, Others, the
    /// story canvas and everything the user places by hand (HUD, rotation buttons, board, rescue column, helper, background picture).
    /// Same hierarchy as Bounce To The Rescue.
    /// </summary>
    public static class RescueBallSceneBuilder
    {
        private const string Art = "Assets/ImportedAssets/0GameAssets/RescueBall/";
        private const string NewUI = "Assets/ImportedAssets/NewUI/";
        private const string DataFolder = "Assets/ScriptableObjects/RescueBall";
        private const string FontPath = "Assets/APIs/PlayschoolFonts/Poppins/Poppins-SemiBold SDF.asset";
        private const string ConfettiPrefab = "Assets/AssetKits/ParticleImage/Demo/Prefabs/ConfettiFullscreen.prefab";
        private const string WinLosePrefab = "Assets/Prefabs/WinLosePanelCanvas.prefab";
        private const string PillWide = NewUI + "Frame 1171276660.png";   // 1000x230 white pill
        private static TMP_FontAsset font;
        private static Sprite A(string name) => S(Art + name + ".png");

        [MenuItem("Tools/Rescue Ball/Build Scene")]
        public static void Build()
        {
            ConfigurePlayer();
            ImportArt();
            SetBorder(PillWide, new Vector4(115, 115, 115, 115));
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            LevelData[] levels = BuildLevels();
            StoryData story = BuildStory(), outro = BuildOutro();

            GameObject mainCanvas = FindRoot("MainCanvas");
            Transform backButton = FindDeep(mainCanvas.transform, "PlayschoolBackButton");
            if (backButton == null) backButton = mainCanvas.GetComponentInChildren<Button>(true).transform;
            var saved = CaptureRects(mainCanvas.transform);
            Transform oldBg = FindDeep(mainCanvas.transform, "ArenaBackground");
            Sprite bg = oldBg != null && oldBg.GetComponent<Image>().sprite != null ? oldBg.GetComponent<Image>().sprite : A("BG");
            backButton.SetParent(null, false);
            for (int i = mainCanvas.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(mainCanvas.transform.GetChild(i).gameObject);
            GameObject oldScripts = FindRoot("Scripts");
            if (oldScripts != null) Object.DestroyImmediate(oldScripts);

            mainCanvas.GetComponent<Canvas>().sortingOrder = 0;
            ConfigureScaler(mainCanvas.GetComponent<CanvasScaler>());

            var r = new Refs();
            BuildCanvas(mainCanvas.transform, backButton, bg, r);
            RestoreHud(mainCanvas.transform, saved);
            BuildScripts(r);
            SetupStory(story, outro, r);
            WireAll(r, levels, mainCanvas);
            ArrangeRoots();
            EditorSceneManager.MarkSceneDirty(mainCanvas.scene);
            EditorSceneManager.SaveScene(mainCanvas.scene);
            Debug.Log("[RescueBallSceneBuilder] Scene built.\n" + AuditAspects());
        }

        // Placed by hand in the scene: a rebuild keeps these values.
        private static readonly string[] KeepPaths =
        {
            "HUD/TopBar", "HUD/TopBar/PlayschoolBackButton", "HUD/TopBar/Goals", "HUD/RotateLeft", "HUD/RotateRight",
            "LevelMain/PlayArea/Board", "LevelMain/PlayArea/Rescue", "LevelMain/PlayArea/Helper", "LevelMain/PlayArea/Tray",
        };
        private struct SavedRect { public Vector2 aMin, aMax, pivot, pos, size; public float font; public Vector3 scale; }

        private static Dictionary<string, SavedRect> CaptureRects(Transform canvas)
        {
            var d = new Dictionary<string, SavedRect>();
            foreach (string path in KeepPaths)
            {
                var rt = canvas.Find(path) as RectTransform;
                if (rt == null) continue;
                var tmp = rt.GetComponent<TextMeshProUGUI>();
                d[path] = new SavedRect { aMin = rt.anchorMin, aMax = rt.anchorMax, pivot = rt.pivot, pos = rt.anchoredPosition, size = rt.sizeDelta, scale = rt.localScale, font = tmp != null ? tmp.fontSize : 0f };
            }
            return d;
        }

        private static void RestoreHud(Transform canvas, Dictionary<string, SavedRect> saved)
        {
            foreach (var kv in saved)
            {
                var rt = canvas.Find(kv.Key) as RectTransform;
                if (rt == null) continue;
                SavedRect v = kv.Value;
                rt.anchorMin = v.aMin; rt.anchorMax = v.aMax; rt.pivot = v.pivot; rt.anchoredPosition = v.pos; rt.sizeDelta = v.size; rt.localScale = v.scale;
                var tmp = rt.GetComponent<TextMeshProUGUI>();
                if (tmp != null && v.font > 0f) tmp.fontSize = v.font;
            }
        }

        private static void ConfigureScaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;   // height: every landscape phone is 1080 units tall, TabSwitcher fits narrower tablets
        }


        #region Assets
        private static void ConfigurePlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static string[] ArtFiles() => System.IO.Directory.GetFiles(Art, "*.png", System.IO.SearchOption.AllDirectories);

        /// <summary>Every PNG of the art folder: single sprite, no mipmaps, full rect.</summary>
        private static void ImportArt()
        {
            AssetDatabase.Refresh();
            foreach (string f in ArtFiles())
            {
                var importer = AssetImporter.GetAtPath(f.Replace('\\', '/')) as TextureImporter;
                if (importer == null) continue;
                var st = new TextureImporterSettings();
                importer.ReadTextureSettings(st);
                bool bigEnough = !f.Contains("BG.png") || importer.maxTextureSize == 2048;
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && !importer.mipmapEnabled
                    && st.spriteMeshType == SpriteMeshType.FullRect && bigEnough) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = f.Contains("BG.png") || f.Contains("board_") ? 2048 : 1024;
                importer.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(st);
                importer.SaveAndReimport();
            }
        }

        private static void SetBorder(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogError("Missing texture " + path); return; }
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteBorder != border) { importer.spriteBorder = border; dirty = true; }
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings); dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        private static Sprite SpriteAt(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return S(path);
        }

        private static Sprite S(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) { sprite = sp; break; }
            if (sprite == null) Debug.LogError("Missing sprite " + path);
            return sprite;
        }
        private static Vector2 Fit(Sprite sprite, Vector2 box)
        {
            if (sprite == null) return box;
            float aspect = sprite.rect.width / sprite.rect.height;
            return box.x / box.y > aspect ? new Vector2(box.y * aspect, box.y) : new Vector2(box.x, box.x / aspect);
        }

        private static T CreateOrReplace<T>(string path) where T : ScriptableObject
        {
            if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects")) AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/ScriptableObjects", "RescueBall");
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }
        #endregion

        #region Levels
        [System.Serializable] private class LevelJson
        {
            public int n; public string title, objective, tip;
            public TileRect[] carve; public TilePoint start, goal; public SwitchSpec[] switches; public TilePoint[] gates, holes; public ShutterSpec[] shutters;
        }
        [System.Serializable] private class LevelFile { public LevelJson[] levels; }

        // The user's rule (not the GDD's): animals are trapped, the robot is the rescuer and never stuck himself. All animals are the animated rigs of the server's Asset Library.
        private static readonly (RescueKind kind, string friend, string title)[] Rescues =
        {
            (RescueKind.Door, "Monkey", "Open the Workshop Door"), (RescueKind.Pen, "Dog", "Free the Puppy"), (RescueKind.Lift, "teddy", "Lower Teddy's Lift"),
            (RescueKind.Boat, "Duck", "Launch the Toy Boat"), (RescueKind.Exit, "Deer", "Open the Final Rescue Exit"),
            (RescueKind.Cage, "Cat", "Free the Kitten"), (RescueKind.Pen, "Rabbit", "Garden Gate Hop"), (RescueKind.Lift, "Otter", "Shutter Dash"),
            (RescueKind.Boat, "Bear", "Bear's Boat"), (RescueKind.Exit, "Elephant", "The Grand Rescue"),
        };

        private static LevelData[] BuildLevels()
        {
            var file = JsonUtility.FromJson<LevelFile>(System.IO.File.ReadAllText("Docs/Tools/levels.json"));
            var all = new LevelData[file.levels.Length];
            for (int i = 0; i < all.Length; i++)
            {
                LevelJson j = file.levels[i];
                var d = CreateOrReplace<LevelData>($"{DataFolder}/Level{j.n}.asset");
                d.title = Rescues[i].title; d.objective = j.objective; d.tip = j.tip; d.rescue = Rescues[i].kind; d.friend = Rescues[i].friend;
                d.board = A("board_" + j.n);
                d.carve = j.carve; d.start = j.start; d.goal = j.goal; d.switches = j.switches; d.gates = j.gates; d.holes = j.holes; d.shutters = j.shutters;
                EditorUtility.SetDirty(d);
                all[i] = d;
            }
            AssetDatabase.SaveAssets();
            return all;
        }
        #endregion

        #region Story
        // Captions = the voice lines slide1-3 / outro1 in AudioXL (Docs/Tools/make_audio_script.py).
        private static StoryData BuildStory() => BuildStoryData("RescueBallStory", new (string, string)[]
        {
            (Art + "Story/story_1.png", "Oh no! The little monkey is stuck behind the door! Let's help Robot save it!"),
            (Art + "Story/story_2.png", "Roll the red ball into the green pocket, and the door will open!"),
            (Art + "Story/story_3.png", "Hold a blue button to turn the maze. The ball always rolls down!"),
        });
        private static StoryData BuildOutro() => BuildStoryData("RescueBallOutro", new (string, string)[]
        {
            (Art + "Story/outro_1.png", "Hooray! All our friends are free! You are a Rescue Ball Champion!"),
        });
        private static readonly Color StoryInk = new Color32(0x4A, 0x22, 0x00, 255);
        private const string StoryBg = "Assets/ImportedAssets/StoryMode/UI_BGs_0005.png";

        private static StoryData BuildStoryData(string assetName, (string fg, string caption)[] slides)
        {
            var story = CreateOrReplace<StoryData>(DataFolder + "/" + assetName + ".asset");
            story.slides = new StorySlide[slides.Length];
            for (int i = 0; i < slides.Length; i++)
            {
                story.slides[i] = new StorySlide
                {
                    backgroundSprite = SpriteAt(StoryBg),   // the story prefab's own orange BG (not the game BG)
                    foregroundSprite = SpriteAt(slides[i].fg),
                    captionText = slides[i].caption,
                    displayDuration = slides[i].caption.Length > 90 ? 7f : 4.5f,   // long lines stay up until they have been said
                    transitionIn = SlideTransitionType.FadeIn,
                    transitionOut = SlideTransitionType.FadeOut
                };
            }
            story.isSkippable = true;
            EditorUtility.SetDirty(story);
            return story;
        }
        #endregion

        #region Hierarchy
        private class Refs
        {
            public RectTransform playArea, hud, board, ghost, tray, rescue, hand;
            public Image helper; public Button backButton;
            public AnimalStage animals; public MazeCamera camera; public MazeView maze; public RescueView rescueView; public ArtLibrary art;
            public RotateButton left, right; public TapToSkip tap;
            public GameObject goals; public GameObject[] pipRoots; public Image[] pipFills; public Image pocketPip, pocketTick;
            public ConfettiBurst confetti; public HUDController hudController;
            public GameManager gameManager; public LevelManager levelManager; public SoundManager soundManager;
            public MazeMissionController mission; public TutorialController tutorial; public StoryController story;
        }

        // Play area units: 1280 x 720, y down, like the prototype.
        private static Vector2 At(float x, float y) => new Vector2(x - 640f, 360f - y);
        private const float TopBarH = 124f, IconSize = 115f;

        private static void BuildCanvas(Transform canvas, Transform backButton, Sprite bg, Refs r)
        {
            RectTransform bgPanel = Stretch(Node("BGPanel", canvas));
            Image fill = Img("Background", bgPanel, null, Vector2.zero, Vector2.zero);
            Stretch(fill.rectTransform);
            fill.color = new Color32(0xFD, 0xE9, 0xCE, 255);

            RectTransform levelMain = Stretch(Node("LevelMain", canvas));
            r.camera = levelMain.gameObject.AddComponent<MazeCamera>();
            r.playArea = Node("PlayArea", levelMain, Vector2.zero, new Vector2(1280, 720));
            Image room = Img("ArenaBackground", r.playArea, bg, Vector2.zero, new Vector2(1280, 720));
            room.gameObject.AddComponent<BackgroundCover>();

            r.helper = Img("Helper", r.playArea, A("robot"), At(118, 572), new Vector2(228, 228));
            UiKit.Pivot(r.helper.rectTransform, new Vector2(.5f, 0f));
            r.helper.rectTransform.anchoredPosition = At(118, 572);
            r.rescue = Node("Rescue", r.playArea, At(1106, 350), Vector2.zero);
            r.rescueView = r.rescue.gameObject.AddComponent<RescueView>();

            r.tray = Node("Tray", r.playArea, At(590, 694), Vector2.zero);
            r.board = Node("Board", r.playArea, At(590, 362), Vector2.zero);
            r.board.localScale = Vector3.one * 1.22f;   // the turning corners stay on the screen
            r.ghost = Node("Ghost", r.playArea, At(590, 362), Vector2.zero);
            r.ghost.localScale = r.board.localScale;
            r.ghost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            r.ghost.SetSiblingIndex(r.board.GetSiblingIndex());   // it turns out from behind the real board
            r.maze = r.playArea.gameObject.AddComponent<MazeView>();
            r.art = r.playArea.gameObject.AddComponent<ArtLibrary>();
            // the collection tray (only seen when a ball falls), in front of the board
            r.tray.SetAsLastSibling();
            Img("Picture", r.tray, A("tray"), Vector2.zero, new Vector2(190, 54));

            BuildHud(canvas, backButton, r);

            RectTransform layer = Stretch(Node("ConfettiLayer", canvas));
            r.confetti = layer.gameObject.AddComponent<ConfettiBurst>();
            var fx = AssetDatabase.LoadAssetAtPath<GameObject>(ConfettiPrefab);
            GameObject inst = fx != null ? (GameObject)PrefabUtility.InstantiatePrefab(fx, layer) : null;
            if (inst != null)
            {
                foreach (Graphic g in inst.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                inst.SetActive(false);
            }
            else Debug.LogError("Missing confetti prefab " + ConfettiPrefab);
            BindArray(r.confetti, "effects", inst);
        }

        private static void BuildHud(Transform canvas, Transform backButton, Refs r)
        {
            r.hud = Stretch(Node("HUD", canvas));
            Image tap = Img("TapArea", r.hud, null, Vector2.zero, Vector2.zero, raycast: true);
            Stretch(tap.rectTransform); tap.color = new Color(1, 1, 1, 0);
            r.tap = tap.gameObject.AddComponent<TapToSkip>();

            RectTransform top = Node("TopBar", r.hud);
            top.anchorMin = new Vector2(0f, 1f); top.anchorMax = new Vector2(1f, 1f); top.pivot = new Vector2(0.5f, 1f);
            top.anchoredPosition = Vector2.zero; top.sizeDelta = new Vector2(0f, TopBarH);

            // back button: the user's size and place from Bounce To The Rescue
            backButton.SetParent(top, false);
            backButton.name = "PlayschoolBackButton";
            var backImg = backButton.GetComponent<Image>();
            backImg.sprite = S(NewUI + "BackButton.png"); backImg.preserveAspect = true;
            var backRt = (RectTransform)backButton;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0f, 0.5f); backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(60f, -50f);
            backRt.sizeDelta = Fit(backImg.sprite, new Vector2(IconSize, IconSize));
            r.backButton = backButton.GetComponent<Button>();

            // goal pill where the lives pill sits in the other games: switch 1, 2, 3, green pocket
            Image pill = Sliced("Goals", top, S(PillWide), Vector2.zero, new Vector2(430, 105), 230f / 105f);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = pill.rectTransform.pivot = new Vector2(1f, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(-75f, -50f);
            r.goals = pill.gameObject;
            r.pipRoots = new GameObject[3]; r.pipFills = new Image[3];
            var layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter; layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false; layout.spacing = 6; layout.padding = new RectOffset(24, 24, 0, 0);
            var fitter = pill.gameObject.AddComponent<ContentSizeFitter>();   // the pill is as long as its goals; its right end stays put
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            for (int i = 0; i < 3; i++)
            {
                RectTransform pip = Node("Goal" + (i + 1), pill.rectTransform, Vector2.zero, new Vector2(104, 72));
                r.pipFills[i] = Img("Fill", pip, A("ui_circle"), new Vector2(-16, 0), new Vector2(70, 70));
                Txt("Number", r.pipFills[i].rectTransform, (i + 1).ToString(), Vector2.zero, new Vector2(70, 70), 44, new Color32(0x3C, 0x1A, 0x78, 255));
                Img("Arrow", pip, A("ui_triangle"), new Vector2(38, 0), new Vector2(24, 24)).color = new Color32(0x7D, 0x24, 0xB8, 255);
                r.pipRoots[i] = pip.gameObject;
            }
            RectTransform pocket = Node("Pocket", pill.rectTransform, Vector2.zero, new Vector2(72, 72));
            r.pocketPip = Img("Fill", pocket, A("pocket"), Vector2.zero, new Vector2(70, 70));
            r.pocketTick = Img("Ball", pocket, A("Ball"), Vector2.zero, new Vector2(44, 44));

            r.left = Rotate("RotateLeft", r.hud, A("btn_left"), 0f);
            r.right = Rotate("RotateRight", r.hud, A("btn_right"), 1f);

            Image hand = Img("TutorialHand", r.hud, S(NewUI + "TutorialHand.png"), Vector2.zero, new Vector2(250, 250));
            hand.rectTransform.pivot = new Vector2(0.38f, 0.97f);
            r.hand = hand.rectTransform;
        }

        private static RotateButton Rotate(string name, Transform hud, Sprite s, float side)
        {
            // the touch area is bigger than the picture, for small fingers
            Image hit = Img(name, hud, null, Vector2.zero, new Vector2(340, 240), raycast: true);
            hit.color = new Color(1, 1, 1, 0);
            RectTransform rt = hit.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(side, 0f);
            rt.anchoredPosition = new Vector2(side < .5f ? 10f : -10f, 0f);
            Image pic = Img("Picture", rt, s, Vector2.zero, new Vector2(280, 164));
            var b = hit.gameObject.AddComponent<RotateButton>();
            Bind(b, ("visual", pic.rectTransform));
            return b;
        }
        #endregion

        #region Scripts + wiring
        private static void BuildScripts(Refs r)
        {
            Transform scripts = new GameObject("Scripts").transform;
            T Add<T>(string name) where T : Component
            {
                var go = new GameObject(name);
                go.transform.SetParent(scripts, false);
                return go.AddComponent<T>();
            }
            r.gameManager = Add<GameManager>("GameManager");
            r.levelManager = Add<LevelManager>("LevelManager");
            r.mission = Add<MazeMissionController>("MazeMissionController");
            r.tutorial = Add<TutorialController>("TutorialController");
            r.soundManager = Add<SoundManager>("SoundManager");
            r.animals = Add<AnimalStage>("AnimalStage");
            BuildAnimals(r.animals);
            AudioSource Source(string name, string clip, bool loop, float volume)
            {
                var a = new GameObject(name).AddComponent<AudioSource>();
                a.transform.SetParent(r.soundManager.transform, false);
                a.loop = loop; a.playOnAwake = false; a.volume = volume;
                if (clip != null) a.clip = Clip(clip);
                return a;
            }
            Bind(r.soundManager, ("bgmSource", Source("BGMSource", "bgm_arcade.mp3", true, 0.45f)), ("sfxSource", Source("SFXSource", null, false, 1f)),
                ("rollSource", Source("RollSource", "sfx_ball_roll.wav", true, 0f)));
            var so = new SerializedObject(r.soundManager);
            SerializedProperty list = so.FindProperty("sfxData");
            list.arraySize = SfxClips.Length;
            for (int i = 0; i < SfxClips.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("type").enumValueIndex = (int)SfxClips[i].type;
                e.FindPropertyRelative("clip").objectReferenceValue = Clip(SfxClips[i].file);
                e.FindPropertyRelative("volume").floatValue = SfxClips[i].volume;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Still pictures the animated animals took over from (kept for the art scripts).
        private static readonly string[] NotInGame = { "puppy", "duck", "Fox pup", "Goat lamb", "otter baby 1", "bear baby 1", "Deer fole" };

        // Rig (folder and prefab in AnimatedAnimals) and its Animator states: stuck, calling for help in the intro, just freed, happy.
        private static readonly (string name, string prefab, string stuck, string call, string freed, string happy)[] AnimalStates =
        {
            ("Dog", "Dog_Rig", "DogSadIdle", "DogBark", "DogHop", "DogHappy"),
            ("Cat", "Cat_Rig", "CatSadIdle", "CatMeow", "CatHop", "CatHappy"),
            ("Rabbit", "Rabbit", "RabbitSad", "", "RabbitHappy", "RabbitHappy"),
            ("Duck", "Duck", "DuckIdle", "", "DuckJump", "DuckJump"),
            ("Otter", "Otter", "OtterIdle", "", "OtterStandUp", "OtterStandUp"),
            ("Bear", "Bear", "BearIdle", "", "BearRoar", "BearRoar"),
            ("Monkey", "Monkey", "MonkeySad", "", "MonkeyHappy", "MonkeyHappy"),
            ("Deer", "Deer", "DeerSad", "", "DeerHappy", "DeerHappy"),
            ("Elephant", "Elephant", "ElephantSad", "", "ElephantHappy", "ElephantHappy"),
            ("robot", "Robot_Rig", "Idle", "Sad", "Dance", "Dance"),   // Robot Rescue's robot, see BuildRobot
        };
        private const string AnimalFolder = "Assets/ImportedAssets/AnimatedAnimals/";

        private static void BuildAnimals(AnimalStage stage)
        {
            stage.transform.position = new Vector3(0f, 1000f, 0f);   // far outside every other camera
            var cam = new GameObject("StageCamera").AddComponent<Camera>();
            cam.transform.SetParent(stage.transform, false);
            cam.transform.localPosition = new Vector3(0f, 0f, -10f);
            cam.orthographic = true; cam.orthographicSize = 10f; cam.nearClipPlane = 1f; cam.farClipPlane = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.depth = -10f;
            cam.allowHDR = false; cam.allowMSAA = false;
            cam.gameObject.SetActive(false);

            BuildRobot();
            const string matPath = AnimalFolder + "AnimalPicture.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("RescueBall/Premultiplied UI")); AssetDatabase.CreateAsset(mat, matPath); }
            Bind(stage, ("stageCamera", cam), ("pictureMaterial", mat));

            var so = new SerializedObject(stage);
            SerializedProperty list = so.FindProperty("animals");
            list.arraySize = AnimalStates.Length;
            for (int i = 0; i < AnimalStates.Length; i++)
            {
                var a = AnimalStates[i];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{AnimalFolder}{a.name}/{a.prefab}.prefab");
                if (prefab == null) { Debug.LogError("Missing animal " + a.prefab); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = Vector3.zero;
                Bounds b = default; bool first = true;
                foreach (SpriteRenderer s in go.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (s.sprite == null) continue;
                    if (first) { b = s.bounds; first = false; } else b.Encapsulate(s.bounds);
                }
                Object.DestroyImmediate(go);
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = a.name;
                e.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                e.FindPropertyRelative("feet").vector2Value = new Vector2(b.center.x, b.min.y);
                e.FindPropertyRelative("size").vector2Value = b.size;
                e.FindPropertyRelative("stuck").stringValue = a.stuck;
                e.FindPropertyRelative("call").stringValue = a.call;
                e.FindPropertyRelative("freed").stringValue = a.freed;
                e.FindPropertyRelative("happy").stringValue = a.happy;
                bool robot = a.name == "robot";
                e.FindPropertyRelative("sadFace").objectReferenceValue = robot ? AssetDatabase.LoadAssetAtPath<Sprite>(AnimalFolder + "robot/Worried.png") : null;
                e.FindPropertyRelative("happyFace").objectReferenceValue = robot ? AssetDatabase.LoadAssetAtPath<Sprite>(AnimalFolder + "robot/Normal.png") : null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // The robot of Robot Rescue: the yellow set of the Train The Robo rig, with a worried / smiling face on its screen.
        private static void BuildRobot()
        {
            const string folder = AnimalFolder + "robot/";
            var bot = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(folder + "TrainTheRobo.prefab"));
            PrefabUtility.UnpackPrefabInstance(bot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            bot.name = "Robot_Rig";
            bot.transform.position = Vector3.zero;
            var red = new List<GameObject>();
            foreach (Transform t in bot.transform)
                if (t.GetComponent<SpriteRenderer>() != null) { if (t.name.EndsWith("_1")) t.gameObject.SetActive(true); else red.Add(t.gameObject); }
            foreach (GameObject g in red) Object.DestroyImmediate(g);
            // AnimalStage picks the states itself. The controller's triggers are on from the start: left in, all four moves fire by themselves.
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(folder + "RobotRescueBot.controller");
            var machine = controller.layers[0].stateMachine;
            foreach (var t in machine.anyStateTransitions) machine.RemoveAnyStateTransition(t);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            bot.GetComponent<Animator>().runtimeAnimatorController = controller;
            Transform faceBone = bot.transform.Find("Base_Bone/Body_Bone/Face_Bone");
            Transform old = faceBone.Find("Face");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var screen = bot.transform.Find("Screen_1").GetComponent<SpriteRenderer>();
            var sr = new GameObject("Face").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(faceBone, false);
            sr.transform.position = new Vector3(.06f, 15.91f, 0f);   // the middle of the screen in the rest pose
            sr.transform.rotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one * .9f;
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Worried.png");
            sr.sortingLayerID = screen.sortingLayerID; sr.sortingOrder = screen.sortingOrder + 1;
            PrefabUtility.SaveAsPrefabAsset(bot, folder + "Robot_Rig.prefab");
            Object.DestroyImmediate(bot);
        }

        private static AudioClip Clip(string file)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ImportedAssets/00Sounds/" + file);
            if (c == null) Debug.LogError("Missing sound " + file);
            return c;
        }

        // Where each clip came from: Audio Script .md, section 5.
        private static readonly (SoundManager.SfxType type, string file, float volume)[] SfxClips =
        {
            (SoundManager.SfxType.Click, "sfx_button_click.mp3", 0.8f),
            (SoundManager.SfxType.WallTap, "sfx_bumper_knock.wav", 0.35f),
            (SoundManager.SfxType.Switch, "sfx_floor_switch.mp3", 0.9f),
            (SoundManager.SfxType.Gate, "sfx_gate_sparkle.wav", 0.7f),
            (SoundManager.SfxType.Shutter, "sfx_lever_pull.mp3", 0.45f),
            (SoundManager.SfxType.Pocket, "sfx_switch_chime.mp3", 0.9f),
            (SoundManager.SfxType.Fall, "sfx_miss.mp3", 0.7f),
            (SoundManager.SfxType.Reload, "sfx_sparkle.wav", 0.5f),
            (SoundManager.SfxType.Mechanism, "sfx_gate_sparkle.wav", 0.8f),
            (SoundManager.SfxType.Latch, "sfx_latch.mp3", 0.9f),
            (SoundManager.SfxType.Cheer, "sfx_kids_cheer.mp3", 0.8f),
            (SoundManager.SfxType.Confetti, "sfx_confetti.wav", 0.8f),
        };

        private static void SetupStory(StoryData story, StoryData outro, Refs r)
        {
            GameObject root = FindRoot("StoryCanvas_Root");
            if (root == null) return;
            r.story = root.GetComponent<StoryController>();
            Bind(r.story, ("storyData", story), ("outroData", outro));
            root.GetComponent<Canvas>().sortingOrder = 10;
            ConfigureScaler(root.GetComponent<CanvasScaler>());
            foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true)) t.font = font;

            // Landscape layout, all on top of the park background: the storyboard picture (aspect kept) in the middle,
            // the caption straight on the BG under it (no card), dots under that.
            Transform fg = FindDeep(root.transform, "Image_Foreground");
            if (fg != null)
            {
                var rt = (RectTransform)fg;
                // as large as fits, centred, in the space above the caption (fractions of the screen: right on every aspect)
                rt.anchorMin = new Vector2(0.06f, 0.24f); rt.anchorMax = new Vector2(0.94f, 0.92f);   // equal gaps above and below
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var img = fg.GetComponent<Image>();
                img.preserveAspect = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
                PrefabUtility.RecordPrefabInstancePropertyModifications(img);
            }
            Transform cap = FindDeep(root.transform, "Caption_BG");
            if (cap != null)
            {
                var rt = (RectTransform)cap;
                rt.anchorMin = new Vector2(0.1f, 0.02f); rt.anchorMax = new Vector2(0.9f, 0.2f);   // the bottom strip under the panel
                rt.pivot = new Vector2(0.5f, 0f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var card = cap.GetComponent<Image>();
                if (card != null)
                {
                    card.color = new Color(1f, 1f, 1f, 0f);   // invisible: the text is drawn on the game BG
                    PrefabUtility.RecordPrefabInstancePropertyModifications(card);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
            }
            Transform capText = FindDeep(root.transform, "Text_Caption");
            if (capText != null)
            {
                var t = capText.GetComponent<TextMeshProUGUI>();
                t.font = font;
                t.color = StoryInk;   // dark brown: readable on the orange story BG
                t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = 54;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.Normal;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            Transform dots = FindDeep(root.transform, "Panel_SlideDots");
            if (dots != null)
            {
                var rt = (RectTransform)dots;
                rt.anchorMin = new Vector2(0.35f, 0.02f); rt.anchorMax = new Vector2(0.65f, 0.06f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }

            Transform skip = FindDeep(root.transform, "Button_Skip");
            if (skip != null)
            {
                var skipImg = skip.GetComponent<Image>();
                skipImg.sprite = S(NewUI + "skip1.png");
                skipImg.type = Image.Type.Simple;
                skipImg.color = Color.white;
                skipImg.preserveAspect = true;
                // its position / size are the user's (set by hand in the scene): never touched here
                PrefabUtility.RecordPrefabInstancePropertyModifications(skipImg);
                foreach (TextMeshProUGUI t in skip.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
            }
            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.type != Image.Type.Simple || img.transform == skip) continue;
                var rt = img.rectTransform;
                bool fullScreen = rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
                if (img.name.Contains("Background") && fullScreen) Envelope(img);
                else if (img.sprite != null || img.name == "Image_Foreground") img.preserveAspect = true;
            }
            root.SetActive(false); // LevelManager turns it on for a first launch
        }

        private static void WireAll(Refs r, LevelData[] levels, GameObject mainCanvas)
        {
            Bind(r.gameManager, ("levelManager", r.levelManager), ("soundManager", r.soundManager), ("missionController", r.mission));
            Bind(r.levelManager, ("playSchoolBackButton", r.backButton), ("storyController", r.story),
                ("winLosePanelFallbackPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(WinLosePrefab)));
            BindArray(r.levelManager, "levels", levels);

            var sprites = new List<Object>();
            foreach (string f in System.IO.Directory.GetFiles(Art, "*.png"))
            {
                string n = System.IO.Path.GetFileNameWithoutExtension(f);
                if (n != "BG" && !n.StartsWith("board_") && System.Array.IndexOf(NotInGame, n) < 0) sprites.Add(A(n));
            }
            BindArray(r.art, "sprites", sprites.ToArray());

            r.hudController = r.hud.gameObject.AddComponent<HUDController>();
            Bind(r.hudController, ("goalsRoot", r.goals), ("pocketPip", r.pocketPip), ("pocketTick", r.pocketTick));
            var hso = new SerializedObject(r.hudController);
            SerializedProperty pips = hso.FindProperty("pips");
            pips.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                pips.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue = r.pipRoots[i];
                pips.GetArrayElementAtIndex(i).FindPropertyRelative("fill").objectReferenceValue = r.pipFills[i];
            }
            hso.ApplyModifiedPropertiesWithoutUndo();

            Bind(r.maze, ("boardRoot", r.board), ("ghostRoot", r.ghost), ("tray", r.tray), ("art", r.art), ("font", font));
            Bind(r.rescueView, ("root", r.rescue), ("helper", r.helper), ("art", r.art), ("animals", r.animals));
            Bind(r.camera, ("playArea", r.playArea));
            Bind(r.tap, ("mission", r.mission));
            Bind(r.mission, ("maze", r.maze), ("rescue", r.rescueView), ("hud", r.hudController), ("confetti", r.confetti), ("tutorial", r.tutorial),
                ("introCamera", r.camera), ("leftButton", r.left), ("rightButton", r.right));
            Bind(r.tutorial, ("mission", r.mission), ("maze", r.maze), ("hand", r.hand), ("leftButton", r.left), ("rightButton", r.right));
            r.ghost.localScale = r.board.localScale; r.ghost.anchoredPosition = r.board.anchoredPosition;   // follows a hand-placed board

            TabSwitcher tab = mainCanvas.GetComponent<TabSwitcher>() ?? mainCanvas.AddComponent<TabSwitcher>();
            Bind(tab, ("canvasRect", (RectTransform)mainCanvas.transform));
            BindArray(tab, "scaleTargets", r.playArea);
            foreach (TextMeshProUGUI t in mainCanvas.GetComponentsInChildren<TextMeshProUGUI>(true)) t.font = font;

            r.hand.gameObject.SetActive(false); r.ghost.gameObject.SetActive(false); r.tray.gameObject.SetActive(false); r.goals.SetActive(false);
        }

        private static void ArrangeRoots()
        {
            string[] order = { "Others", "MainCanvas", "StoryCanvas_Root", "Scripts" };
            for (int i = 0; i < order.Length; i++)
            {
                GameObject go = FindRoot(order[i]);
                if (go != null) go.transform.SetSiblingIndex(i);
            }
        }

        private static GameObject FindRoot(string name)
        {
            foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }
        #endregion

        #region Aspect audit
        [MenuItem("Tools/Rescue Ball/Audit Image Aspects")]
        public static void AuditMenu() => Debug.Log(AuditAspects());

        public static string AuditAspects()
        {
            var sb = new StringBuilder("[Aspect audit] ");
            int bad = 0, checkedCount = 0;
            foreach (string rootName in new[] { "MainCanvas", "StoryCanvas_Root" })
            {
                GameObject root = FindRoot(rootName);
                if (root == null) continue;
                foreach (Image img in root.GetComponentsInChildren<Image>(true))
                {
                    if (img.sprite == null || img.type == Image.Type.Sliced || img.type == Image.Type.Tiled) continue;
                    if (img.GetComponent<AspectRatioFitter>() != null) continue;
                    checkedCount++;
                    Vector2 size = img.rectTransform.rect.size;
                    if (size.x <= 0 || size.y <= 0) continue;
                    float spriteAspect = img.sprite.rect.width / img.sprite.rect.height;
                    float rectAspect = size.x / size.y;
                    if (Mathf.Abs(rectAspect - spriteAspect) / spriteAspect > 0.02f && !img.preserveAspect)
                    {
                        sb.Append($"\n  {Path(img.transform)} rect {rectAspect:0.00} vs sprite {spriteAspect:0.00} STRETCHED");
                        bad++;
                    }
                }
            }
            sb.Insert(0, bad == 0 ? $"OK - {checkedCount} images, none stretched." : $"{bad} stretched image(s).");
            return sb.ToString();
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
        #endregion

        #region Helpers
        private static RectTransform Node(string name, Transform parent, Vector2? pos = null, Vector2? size = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos ?? Vector2.zero;
            rt.sizeDelta = size ?? new Vector2(100, 100);
            return rt;
        }

        private static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void Corner(RectTransform rt, Vector2 anchor, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 box, bool raycast = false)
        {
            RectTransform rt = Node(name, parent, pos, sprite != null ? Fit(sprite, box) : box);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = sprite != null;
            img.raycastTarget = raycast;
            return img;
        }

        private static Image Sliced(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, float pixelsPerUnitMultiplier)
        {
            RectTransform rt = Node(name, parent, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            img.raycastTarget = false;
            return img;
        }

        private static void Envelope(Image img)
        {
            img.preserveAspect = false;
            var fitter = img.GetComponent<AspectRatioFitter>() ?? img.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : 16f / 9f;
        }

        private static TextMeshProUGUI Txt(string name, Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color colour)
        {
            RectTransform rt = Node(name, parent, pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = colour;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static void Bind(Object target, params (string name, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var p = so.FindProperty(name);
                if (p == null) { Debug.LogError($"{target.GetType().Name}: no field '{name}'"); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindArray(Object target, string name, params Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogError($"{target.GetType().Name}: no array '{name}'"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion
    }
}
#endif
