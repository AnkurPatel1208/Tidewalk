using System.IO;
using Tidewalk.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Builds all Phase 6 UI screens into Game.unity using TextMeshPro (LiberationSans SDF
    /// from TMP Essential Resources — easily swapped with Quicksand/Nunito Google Fonts OFL):
    /// Main Menu, Level Select (world cards + radial progress rings), World Levels Grid,
    /// pure minimal HUD, Pause, Win card with animated stars, Settings, and SaveSystem.
    /// </summary>
    public static class TidewalkPhase6Setup
    {
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string TexturesDir = "Assets/_Project/Art/Textures";

        [MenuItem("Tidewalk/Build Phase 6 Full UI into Game Scene")]
        public static void BuildFullUi()
        {
            if (!Directory.Exists(TexturesDir))
                Directory.CreateDirectory(TexturesDir);

            CreateProgressRingSprite($"{TexturesDir}/UI_ProgressRing.png", 128);
            CreateStarSprite($"{TexturesDir}/UI_Star.png", 128);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            var pill = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexturesDir}/UI_RoundedPill.png");
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexturesDir}/UI_Circle.png");
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexturesDir}/UI_ProgressRing.png");
            var star = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexturesDir}/UI_Star.png");
            var tmpFont = LoadDefaultTmpFont();
            Font legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var gm = Object.FindAnyObjectByType<GameManager>();
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var vb = Object.FindAnyObjectByType<LevelVisualBuilder>();
            var ih = Object.FindAnyObjectByType<InputHandler>();
            var ll = Object.FindAnyObjectByType<LevelLoader>();
            var am = Object.FindAnyObjectByType<AudioManager>();
            var hm = Object.FindAnyObjectByType<HapticsManager>();
            var ripple = Object.FindAnyObjectByType<TapRippleIndicator>(FindObjectsInactive.Include);

            if (gm == null)
            {
                Debug.LogError("[Tidewalk] Game.unity missing GameManager. Run Phase 4 & 5 setup first.");
                return;
            }

            // Ensure SaveSystem exists on Systems root
            var systemsGo = gm.gameObject;
            var saveSys = systemsGo.GetComponent<SaveSystem>();
            if (saveSys == null) saveSys = systemsGo.AddComponent<SaveSystem>();

            // Rebuild HUD_Canvas cleanly (preserving Audio/VFX/Temple systems)
            var oldCanvas = GameObject.Find("HUD_Canvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);
            var oldUiMgr = GameObject.Find("UIManager");
            if (oldUiMgr != null) Object.DestroyImmediate(oldUiMgr);

            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRt = safeGo.GetComponent<RectTransform>();
            StretchFull(safeRt);
            safeGo.AddComponent<SafeAreaFitter>();

            // =========================================================================
            // 1. PURE IN-GAME HUD (only Water Gauge, Pause, Hint, Level Number + toast)
            // =========================================================================
            CanvasGroup hudGroup = CreateFullScreenGroup(safeRt, "HUD_Panel");
            RectTransform hudRt = hudGroup.GetComponent<RectTransform>();

            TextMeshProUGUI hudLvl = CreateTmp(hudRt, "LevelLabel", "1  ·  First Step", tmpFont, 34f,
                TextAlignmentOptions.Left, new Color(1f, 0.98f, 0.96f, 0.95f));
            var lvlRt = hudLvl.rectTransform;
            lvlRt.anchorMin = new Vector2(0f, 1f);
            lvlRt.anchorMax = new Vector2(0.72f, 1f);
            lvlRt.pivot = new Vector2(0f, 1f);
            lvlRt.anchoredPosition = new Vector2(46f, -44f);
            lvlRt.sizeDelta = new Vector2(0f, 68f);

            Button hudHintBtn = CreateCircleBtn(hudRt, "HintButton", "?", circle, tmpFont, new Vector2(-148f, -44f));
            Button hudPauseBtn = CreateCircleBtn(hudRt, "PauseButton", "II", circle, tmpFont, new Vector2(-44f, -44f));
            WaterGaugeUI gaugeUI = CreateWaterGauge(hudRt, pill, circle);

            // Minimal bottom hint toast (keeps GameManager's existing Text reference working!)
            var toastGo = new GameObject("HintToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            toastGo.transform.SetParent(hudRt, false);
            var toastRt = toastGo.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 0f);
            toastRt.anchorMax = new Vector2(0.5f, 0f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.anchoredPosition = new Vector2(0f, 84f);
            toastRt.sizeDelta = new Vector2(760f, 84f);
            var toastBg = toastGo.GetComponent<Image>();
            toastBg.sprite = pill;
            toastBg.type = Image.Type.Sliced;
            toastBg.color = new Color(0.16f, 0.18f, 0.30f, 0.66f);
            var toastGroup = toastGo.GetComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            var toastTextGo = new GameObject("ToastText", typeof(RectTransform), typeof(Text));
            toastTextGo.transform.SetParent(toastRt, false);
            var toastText = toastTextGo.GetComponent<Text>();
            toastText.font = legacyFont;
            toastText.fontSize = 29;
            toastText.alignment = TextAnchor.MiddleCenter;
            toastText.color = new Color(1f, 0.98f, 0.94f, 0.96f);
            toastText.raycastTarget = false;
            StretchFull(toastText.rectTransform, 24f, 8f);

            // =========================================================================
            // 2. MAIN MENU (floats cleanly over live animated floating temple)
            // =========================================================================
            CanvasGroup menuGroup = CreateFullScreenGroup(safeRt, "MainMenu_Panel");
            RectTransform menuRt = menuGroup.GetComponent<RectTransform>();

            TextMeshProUGUI logo = CreateTmp(menuRt, "Title", "TIDEWALK", tmpFont, 92f,
                TextAlignmentOptions.Center, new Color(1f, 0.98f, 0.95f, 0.98f));
            logo.characterSpacing = 18f;
            var logoRt = logo.rectTransform;
            logoRt.anchorMin = new Vector2(0.05f, 0.78f);
            logoRt.anchorMax = new Vector2(0.95f, 0.91f);
            logoRt.offsetMin = Vector2.zero; logoRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tagline = CreateTmp(menuRt, "Tagline", "raise the sea  ·  find the arch", tmpFont, 26f,
                TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.90f, 0.78f));
            tagline.characterSpacing = 4f;
            var tagRt = tagline.rectTransform;
            tagRt.anchorMin = new Vector2(0.1f, 0.74f);
            tagRt.anchorMax = new Vector2(0.9f, 0.79f);
            tagRt.offsetMin = Vector2.zero; tagRt.offsetMax = Vector2.zero;

            Button playBtn = CreatePillBtn(menuRt, "PlayButton", "Play", pill, tmpFont,
                new Color(0.38f, 0.80f, 0.79f, 0.94f), new Vector2(0f, -450f), new Vector2(460f, 108f), 38f, out TextMeshProUGUI playLbl);
            Button levelsBtn = CreatePillBtn(menuRt, "LevelsButton", "Levels", pill, tmpFont,
                new Color(0.17f, 0.19f, 0.32f, 0.74f), new Vector2(0f, -582f), new Vector2(460f, 92f), 32f, out _);
            Button menuSetBtn = CreatePillBtn(menuRt, "SettingsButton", "Settings", pill, tmpFont,
                new Color(0.17f, 0.19f, 0.32f, 0.54f), new Vector2(0f, -696f), new Vector2(320f, 76f), 28f, out _);

            // =========================================================================
            // 3. LEVEL SELECT (10 scrollable world palette cards + radial rings)
            // =========================================================================
            CanvasGroup lvlSelGroup = CreateFullScreenGroup(safeRt, "LevelSelect_Panel");
            RectTransform lvlSelRt = lvlSelGroup.GetComponent<RectTransform>();
            AddBackdrop(lvlSelRt, new Color(0.10f, 0.12f, 0.22f, 0.76f));

            Button lvlSelBack = CreateCircleBtn(lvlSelRt, "BackButton", "<", circle, tmpFont, new Vector2(-44f, -44f));
            TextMeshProUGUI worldsHdr = CreateTmp(lvlSelRt, "Header", "Worlds", tmpFont, 54f,
                TextAlignmentOptions.Left, Color.white);
            worldsHdr.rectTransform.anchorMin = new Vector2(0f, 1f);
            worldsHdr.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            worldsHdr.rectTransform.pivot = new Vector2(0f, 1f);
            worldsHdr.rectTransform.anchoredPosition = new Vector2(56f, -42f);
            worldsHdr.rectTransform.sizeDelta = new Vector2(0f, 84f);

            RectTransform worldsContent = CreateScrollVertical(lvlSelRt, "WorldsScroll", 156f, 60f, 44f, 22f);

            // =========================================================================
            // 4. WORLD LEVELS GRID (20 buttons per world)
            // =========================================================================
            CanvasGroup worldLvlsGroup = CreateFullScreenGroup(safeRt, "WorldLevels_Panel");
            RectTransform worldLvlsRt = worldLvlsGroup.GetComponent<RectTransform>();
            AddBackdrop(worldLvlsRt, new Color(0.10f, 0.12f, 0.22f, 0.80f));

            Button worldLvlsBack = CreateCircleBtn(worldLvlsRt, "BackButton", "<", circle, tmpFont, new Vector2(-44f, -44f));
            TextMeshProUGUI worldLvlsTitle = CreateTmp(worldLvlsRt, "WorldTitle", "1  ·  Still Pool", tmpFont, 44f,
                TextAlignmentOptions.Left, Color.white);
            worldLvlsTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            worldLvlsTitle.rectTransform.anchorMax = new Vector2(0.78f, 1f);
            worldLvlsTitle.rectTransform.pivot = new Vector2(0f, 1f);
            worldLvlsTitle.rectTransform.anchoredPosition = new Vector2(56f, -44f);
            worldLvlsTitle.rectTransform.sizeDelta = new Vector2(0f, 80f);

            var gridGo = new GameObject("LevelsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(worldLvlsRt, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.06f, 0.10f);
            gridRt.anchorMax = new Vector2(0.94f, 0.86f);
            gridRt.offsetMin = Vector2.zero; gridRt.offsetMax = Vector2.zero;
            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(204f, 152f);
            grid.spacing = new Vector2(24f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;

            // =========================================================================
            // 5. PAUSE OVERLAY
            // =========================================================================
            CanvasGroup pauseGroup = CreateFullScreenGroup(safeRt, "Pause_Panel");
            RectTransform pauseRt = pauseGroup.GetComponent<RectTransform>();
            AddBackdrop(pauseRt, new Color(0.08f, 0.10f, 0.18f, 0.56f));
            RectTransform pauseCard = CreateModalCard(pauseRt, pill, new Vector2(680f, 700f));

            TextMeshProUGUI pauseTitle = CreateTmp(pauseCard, "PauseTitle", "Paused", tmpFont, 50f, TextAlignmentOptions.Center, Color.white);
            pauseTitle.rectTransform.anchoredPosition = new Vector2(0f, 246f);
            pauseTitle.rectTransform.sizeDelta = new Vector2(560f, 80f);
            Button pResume = CreatePillBtn(pauseCard, "ResumeBtn", "Resume", pill, tmpFont,
                new Color(0.38f, 0.80f, 0.79f, 0.94f), new Vector2(0f, 128f), new Vector2(460f, 92f), 32f, out _);
            Button pRestart = CreatePillBtn(pauseCard, "RestartBtn", "Restart", pill, tmpFont,
                new Color(1f, 1f, 1f, 0.18f), new Vector2(0f, 22f), new Vector2(460f, 84f), 30f, out _);
            Button pLevels = CreatePillBtn(pauseCard, "LevelsBtn", "Levels", pill, tmpFont,
                new Color(1f, 1f, 1f, 0.14f), new Vector2(0f, -76f), new Vector2(460f, 84f), 30f, out _);
            Button pSettings = CreatePillBtn(pauseCard, "SettingsBtn", "Settings", pill, tmpFont,
                new Color(1f, 1f, 1f, 0.14f), new Vector2(0f, -174f), new Vector2(460f, 84f), 30f, out _);
            Button pMenu = CreatePillBtn(pauseCard, "MenuBtn", "Main Menu", pill, tmpFont,
                new Color(1f, 1f, 1f, 0.10f), new Vector2(0f, -272f), new Vector2(360f, 72f), 26f, out _);

            // =========================================================================
            // 6. SETTINGS OVERLAY
            // =========================================================================
            CanvasGroup settingsGroup = CreateFullScreenGroup(safeRt, "Settings_Panel");
            RectTransform settingsRt = settingsGroup.GetComponent<RectTransform>();
            AddBackdrop(settingsRt, new Color(0.08f, 0.10f, 0.18f, 0.64f));
            RectTransform setCard = CreateModalCard(settingsRt, pill, new Vector2(740f, 820f));

            TextMeshProUGUI setTitle = CreateTmp(setCard, "SettingsTitle", "Settings", tmpFont, 50f, TextAlignmentOptions.Center, Color.white);
            setTitle.rectTransform.anchoredPosition = new Vector2(0f, 315f);
            setTitle.rectTransform.sizeDelta = new Vector2(560f, 80f);

            Slider musicSlider = CreateSliderRow(setCard, "Music", pill, circle, tmpFont, 195f);
            Slider sfxSlider = CreateSliderRow(setCard, "Sound Effects", pill, circle, tmpFont, 75f);
            Toggle muteToggle = CreateToggleRow(setCard, "Mute All Audio", pill, circle, tmpFont, -45f);
            Toggle hapticsToggle = CreateToggleRow(setCard, "Haptic Feedback", pill, circle, tmpFont, -140f);

            Button resetBtn = CreatePillBtn(setCard, "ResetBtn", "Reset Progress", pill, tmpFont,
                new Color(0.84f, 0.36f, 0.38f, 0.72f), new Vector2(0f, -245f), new Vector2(420f, 76f), 26f, out TextMeshProUGUI resetLbl);
            Button setBackBtn = CreatePillBtn(setCard, "DoneBtn", "Done", pill, tmpFont,
                new Color(0.38f, 0.80f, 0.79f, 0.94f), new Vector2(0f, -342f), new Vector2(380f, 84f), 30f, out _);

            // =========================================================================
            // 7. WIN CARD (soft slide-up card + 3 animated star Images)
            // =========================================================================
            CanvasGroup winGroup = CreateFullScreenGroup(safeRt, "Win_Panel");
            RectTransform winRootRt = winGroup.GetComponent<RectTransform>();
            var winCardGo = new GameObject("WinCard", typeof(RectTransform), typeof(Image));
            winCardGo.transform.SetParent(winRootRt, false);
            var winCardRt = winCardGo.GetComponent<RectTransform>();
            winCardRt.anchorMin = new Vector2(0.5f, 0.16f);
            winCardRt.anchorMax = new Vector2(0.5f, 0.16f);
            winCardRt.sizeDelta = new Vector2(780f, 410f);
            var winBg = winCardGo.GetComponent<Image>();
            winBg.sprite = pill;
            winBg.type = Image.Type.Sliced;
            winBg.color = new Color(0.15f, 0.16f, 0.29f, 0.88f);

            TextMeshProUGUI winTitle = CreateTmp(winCardRt, "WinTitle", "Temple Complete", tmpFont, 48f,
                TextAlignmentOptions.Center, new Color(1f, 0.97f, 0.90f, 1f));
            winTitle.rectTransform.anchoredPosition = new Vector2(0f, 140f);
            winTitle.rectTransform.sizeDelta = new Vector2(680f, 70f);

            var starImages = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                var stGo = new GameObject($"Star_{s}", typeof(RectTransform), typeof(Image));
                stGo.transform.SetParent(winCardRt, false);
                var stRt = stGo.GetComponent<RectTransform>();
                stRt.anchoredPosition = new Vector2((s - 1) * 116f, 52f);
                stRt.sizeDelta = new Vector2(88f, 88f);
                var stImg = stGo.GetComponent<Image>();
                stImg.sprite = star;
                stImg.color = new Color(1f, 0.85f, 0.36f, 1f);
                starImages[s] = stImg;
            }

            TextMeshProUGUI winMoves = CreateTmp(winCardRt, "WinMoves", "4 moves  ·  Par 4", tmpFont, 28f,
                TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.72f, 0.92f));
            winMoves.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            winMoves.rectTransform.sizeDelta = new Vector2(600f, 52f);

            Button wReplay = CreatePillBtn(winCardRt, "WinReplayBtn", "Replay", pill, tmpFont,
                new Color(1f, 1f, 1f, 0.18f), new Vector2(-180f, -118f), new Vector2(280f, 88f), 30f, out _);
            Button wNext = CreatePillBtn(winCardRt, "WinNextBtn", "Next", pill, tmpFont,
                new Color(0.38f, 0.80f, 0.79f, 0.94f), new Vector2(180f, -118f), new Vector2(280f, 88f), 30f, out _);
            Button wLevels = CreatePillBtn(winCardRt, "WinLevelsBtn", "Levels", pill, tmpFont,
                new Color(1f, 1f, 1f, 0.08f), new Vector2(0f, -180f), new Vector2(200f, 44f), 22f, out _);

            // Wire GameManager (leave legacy win/levelLabel null so UIManager owns them cleanly).
            gm.ConfigureReferences(
                ll, vb, pc, ih, gaugeUI, ripple, hm,
                null, toastGroup, toastText, null, null, null, null);
            EditorUtility.SetDirty(gm);

            // Wire UIManager
            var uiMgrGo = new GameObject("UIManager");
            var uiMgr = uiMgrGo.AddComponent<UIManager>();
            uiMgr.Configure(
                gm, saveSys, am, hm,
                menuGroup, hudGroup, lvlSelGroup, worldLvlsGroup, pauseGroup, settingsGroup, winGroup,
                hudLvl, hudPauseBtn, hudHintBtn,
                playBtn, playLbl, levelsBtn, menuSetBtn,
                worldsContent, lvlSelBack, worldLvlsTitle, gridRt, worldLvlsBack,
                pResume, pRestart, pLevels, pSettings, pMenu,
                starImages, winMoves, wNext, wReplay, wLevels,
                musicSlider, sfxSlider, muteToggle, hapticsToggle, resetBtn, resetLbl, setBackBtn,
                pill, circle, ring, star, tmpFont);
            EditorUtility.SetDirty(uiMgr);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Built Phase 6 complete TMP UI, SaveSystem, Level Select, Pause, Win, and Settings in Game.unity.");
        }

        private static TMP_FontAsset LoadDefaultTmpFont()
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            return TMP_Settings.defaultFontAsset;
        }

        private static CanvasGroup CreateFullScreenGroup(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            return go.GetComponent<CanvasGroup>();
        }

        private static void AddBackdrop(RectTransform parent, Color col)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = true;
        }

        private static RectTransform CreateModalCard(RectTransform parent, Sprite pill, Vector2 size)
        {
            var go = new GameObject("Card", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = pill;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.15f, 0.16f, 0.29f, 0.90f);
            return rt;
        }

        private static RectTransform CreateScrollVertical(RectTransform parent, string name, float top, float bottom, float side, float spacing)
        {
            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(parent, false);
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(side, bottom);
            sRt.offsetMax = new Vector2(-side, -top);
            var sBg = scrollGo.GetComponent<Image>();
            sBg.color = new Color(0f, 0f, 0f, 0.01f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(0, 0, 8, 28);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = sRt;
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            return cRt;
        }

        private static WaterGaugeUI CreateWaterGauge(RectTransform parent, Sprite pill, Sprite circle)
        {
            var container = new GameObject("WaterGauge", typeof(RectTransform), typeof(WaterGaugeUI));
            container.transform.SetParent(parent, false);
            var contRt = container.GetComponent<RectTransform>();
            contRt.anchorMin = new Vector2(1f, 0.5f);
            contRt.anchorMax = new Vector2(1f, 0.5f);
            contRt.pivot = new Vector2(1f, 0.5f);
            contRt.anchoredPosition = new Vector2(-42f, -10f);
            contRt.sizeDelta = new Vector2(116f, 540f);

            var tubeBg = new GameObject("GlassTube", typeof(RectTransform), typeof(Image));
            tubeBg.transform.SetParent(contRt, false);
            var tubeRt = tubeBg.GetComponent<RectTransform>();
            StretchFull(tubeRt, 22f, 20f);
            var tubeImg = tubeBg.GetComponent<Image>();
            tubeImg.sprite = pill;
            tubeImg.type = Image.Type.Sliced;
            tubeImg.color = new Color(0.95f, 0.98f, 1f, 0.24f);

            var trackGo = new GameObject("FillTrack", typeof(RectTransform), typeof(Mask), typeof(Image));
            trackGo.transform.SetParent(tubeRt, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            StretchFull(trackRt, 8f, 10f);
            var maskImg = trackGo.GetComponent<Image>();
            maskImg.sprite = pill;
            maskImg.type = Image.Type.Sliced;
            maskImg.color = new Color(0.14f, 0.24f, 0.36f, 0.28f);

            var fillGo = new GameObject("WaterFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackRt, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(1f, 0.35f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0.38f, 0.82f, 0.82f, 0.84f);
            fillImg.raycastTarget = false;

            var marks = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float norm = Mathf.Lerp(0.14f, 0.94f, i / 3f);
                var markGo = new GameObject($"SnapMark_{i}", typeof(RectTransform), typeof(Image));
                markGo.transform.SetParent(tubeRt, false);
                var mRt = markGo.GetComponent<RectTransform>();
                mRt.anchorMin = new Vector2(0f, norm);
                mRt.anchorMax = new Vector2(1f, norm);
                mRt.offsetMin = new Vector2(16f, -2f);
                mRt.offsetMax = new Vector2(-16f, 2f);
                var mImg = markGo.GetComponent<Image>();
                mImg.color = new Color(1f, 1f, 1f, 0.85f);
                mImg.raycastTarget = false;
                marks[i] = mImg;
            }

            var handleGo = new GameObject("GaugeHandle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(trackRt, false);
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.anchorMin = new Vector2(0.5f, 0.35f);
            handleRt.anchorMax = new Vector2(0.5f, 0.35f);
            handleRt.sizeDelta = new Vector2(44f, 44f);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = circle;
            handleImg.color = new Color(1f, 0.99f, 0.96f, 0.96f);
            handleImg.raycastTarget = false;

            var gaugeUI = container.GetComponent<WaterGaugeUI>();
            gaugeUI.ConfigureReferences(trackRt, fillRt, handleRt, contRt, fillImg, marks, handleImg);
            return gaugeUI;
        }

        private static Slider CreateSliderRow(RectTransform card, string label, Sprite pill, Sprite circle, TMP_FontAsset font, float y)
        {
            TextMeshProUGUI lbl = CreateTmp(card, $"{label}_Lbl", label, font, 28f, TextAlignmentOptions.Left, Color.white);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, y + 28f);
            lbl.rectTransform.sizeDelta = new Vector2(560f, 40f);

            var go = new GameObject($"{label}_Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(card, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, y - 16f);
            rt.sizeDelta = new Vector2(560f, 36f);

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(rt, false);
            StretchFull(bg.GetComponent<RectTransform>(), 0f, 10f);
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = pill; bgImg.type = Image.Type.Sliced; bgImg.color = new Color(1f, 1f, 1f, 0.22f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(rt, false);
            StretchFull(fillArea.GetComponent<RectTransform>(), 0f, 10f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            StretchFull(fill.GetComponent<RectTransform>());
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = pill; fillImg.type = Image.Type.Sliced; fillImg.color = new Color(0.38f, 0.80f, 0.79f, 0.94f);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(rt, false);
            StretchFull(handleArea.GetComponent<RectTransform>(), 0f, -4f); // Exact 44px height (36 + 8)
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(44f, 0f); // Slider stretches Y to 44px -> exact 44x44 circle!
            var hImg = handle.GetComponent<Image>();
            hImg.sprite = circle; hImg.color = Color.white;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.7f;
            return slider;
        }

        private static Toggle CreateToggleRow(RectTransform card, string label, Sprite pill, Sprite circle, TMP_FontAsset font, float y)
        {
            var go = new GameObject($"{label}_Toggle", typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(card, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(560f, 64f);

            TextMeshProUGUI lbl = CreateTmp(rt, "Label", label, font, 28f, TextAlignmentOptions.Left, Color.white);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero; lbl.rectTransform.offsetMax = Vector2.zero;

            var box = new GameObject("SwitchBg", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(rt, false);
            var bRt = box.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0.5f); bRt.anchorMax = new Vector2(1f, 0.5f);
            bRt.anchoredPosition = new Vector2(-46f, 0f);
            bRt.sizeDelta = new Vector2(92f, 50f);
            var bImg = box.GetComponent<Image>();
            bImg.sprite = pill; bImg.type = Image.Type.Sliced; bImg.color = new Color(1f, 1f, 1f, 0.25f);

            var check = new GameObject("Check", typeof(RectTransform), typeof(Image));
            check.transform.SetParent(bRt, false);
            var cRt = check.GetComponent<RectTransform>();
            StretchFull(cRt, 4f, 4f);
            var cImg = check.GetComponent<Image>();
            cImg.sprite = pill; cImg.type = Image.Type.Sliced; cImg.color = new Color(0.38f, 0.80f, 0.79f, 0.96f);

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = bImg;
            toggle.graphic = cImg;
            toggle.isOn = true;
            return toggle;
        }

        private static Button CreateCircleBtn(RectTransform parent, string name, string glyph, Sprite circle, TMP_FontAsset font, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(82f, 82f);
            var img = go.GetComponent<Image>();
            img.sprite = circle;
            img.color = new Color(0.96f, 0.98f, 1f, 0.28f);

            TextMeshProUGUI lbl = CreateTmp(rt, "Label", glyph, font, 34f, TextAlignmentOptions.Center, Color.white);
            StretchFull(lbl.rectTransform);
            return go.GetComponent<Button>();
        }

        private static Button CreatePillBtn(RectTransform parent, string name, string text, Sprite pill, TMP_FontAsset font,
            Color bg, Vector2 pos, Vector2 size, float fontSize, out TextMeshProUGUI labelOut)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = pill; img.type = Image.Type.Sliced; img.color = bg;

            labelOut = CreateTmp(rt, "Label", text, font, fontSize, TextAlignmentOptions.Center, Color.white);
            StretchFull(labelOut.rectTransform, 12f, 4f);
            return go.GetComponent<Button>();
        }

        private static TextMeshProUGUI CreateTmp(RectTransform parent, string name, string content, TMP_FontAsset font, float size, TextAlignmentOptions align, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            return t;
        }

        private static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void CreateProgressRingSprite(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float ring = 1f - Mathf.Clamp01((Mathf.Abs(d - 0.80f) - 0.065f) / 0.03f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(ring * 255f));
                }
            }
            SaveSpritePng(tex, px, path);
        }

        private static void CreateStarSprite(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Atan2(ny, nx) - Mathf.PI * 0.5f;
                    // Smooth 5-pointed star radial threshold
                    float mod = Mathf.Cos(a * 5f);
                    float edge = Mathf.Lerp(0.46f, 0.86f, mod * 0.5f + 0.5f);
                    float alpha = Mathf.Clamp01((edge - r) * 24f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            SaveSpritePng(tex, px, path);
        }

        private static void SaveSpritePng(Texture2D tex, Color32[] px, string path)
        {
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }
    }
}
