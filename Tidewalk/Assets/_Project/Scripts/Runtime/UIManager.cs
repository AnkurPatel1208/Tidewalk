using System.Collections.Generic;
using DG.Tweening;
using Tidewalk.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tidewalk.Runtime
{
    public enum UIScreen
    {
        MainMenu = 0,
        Hud = 1,
        LevelSelect = 2,
        WorldLevels = 3,
        Pause = 4,
        Settings = 5,
        Win = 6
    }

    /// <summary>
    /// Manages all Tidewalk UI screens with smooth fade/scale transitions,
    /// world palette cards + radial progress rings, 20-level grids, animated Win stars,
    /// Pause, Settings (music/sfx/mute/haptics/reset), and live HUD over the floating temple.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class UIManager : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private SaveSystem saveSystem;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private HapticsManager hapticsManager;

        [Header("Screen CanvasGroups")]
        [SerializeField] private CanvasGroup mainMenuGroup;
        [SerializeField] private CanvasGroup hudGroup;
        [SerializeField] private CanvasGroup levelSelectGroup;
        [SerializeField] private CanvasGroup worldLevelsGroup;
        [SerializeField] private CanvasGroup pauseGroup;
        [SerializeField] private CanvasGroup settingsGroup;
        [SerializeField] private CanvasGroup winGroup;

        [Header("HUD References")]
        [SerializeField] private TextMeshProUGUI hudLevelLabel;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private CanvasGroup legacyToastGroup;
        [SerializeField] private Button hudPauseButton;
        [SerializeField] private Button hudHintButton;

        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private TextMeshProUGUI playButtonLabel;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button menuSettingsButton;

        [Header("Level Select Containers")]
        [SerializeField] private RectTransform worldCardsContent;
        [SerializeField] private Button levelSelectBackButton;
        [SerializeField] private TextMeshProUGUI worldLevelsTitle;
        [SerializeField] private RectTransform levelButtonsContent;
        [SerializeField] private Button worldLevelsBackButton;

        [Header("Pause Buttons")]
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseLevelsButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseMenuButton;

        [Header("Win Screen")]
        [SerializeField] private Image[] winStarImages = new Image[3];
        [SerializeField] private TextMeshProUGUI winMovesLabel;
        [SerializeField] private Button winNextButton;
        [SerializeField] private Button winReplayButton;
        [SerializeField] private Button winLevelsButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle muteToggle;
        [SerializeField] private Toggle hapticsToggle;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private TextMeshProUGUI resetButtonLabel;
        [SerializeField] private Button settingsBackButton;

        [Header("Shared Sprites & Font")]
        [SerializeField] private Sprite pillSprite;
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Sprite starSprite;
        [SerializeField] private TMP_FontAsset uiFont;

        private UIScreen _currentScreen = UIScreen.MainMenu;
        private UIScreen _settingsReturnScreen = UIScreen.MainMenu;
        private int _selectedWorldIndex;
        private bool _resetArmed;
        private float _resetArmTimer;
        private readonly List<GameObject> _dynamicCards = new List<GameObject>(32);
        private readonly List<GameObject> _dynamicLevelButtons = new List<GameObject>(24);
        private readonly List<Tween> _activeTweens = new List<Tween>(16);
        private readonly Dictionary<CanvasGroup, Tween> _groupTweens = new Dictionary<CanvasGroup, Tween>(8);

        private static readonly Color StarGold = new Color(1.0f, 0.85f, 0.36f, 1.0f);
        private static readonly Color StarEmpty = new Color(1.0f, 1.0f, 1.0f, 0.22f);

        public UIScreen CurrentScreen => _currentScreen;

        /// <summary>
        /// Optional external gate (e.g. AdMob rewarded ad) for the HUD Hint (?) button.
        /// Receives the action that grants and displays the hint once unlocked.
        /// </summary>
        public static System.Action<System.Action> HintAdHandler { get; set; }

        public void Configure(
            GameManager gm, SaveSystem save, AudioManager audio, HapticsManager haptics,
            CanvasGroup menu, CanvasGroup hud, CanvasGroup lvlSel, CanvasGroup worldLvls,
            CanvasGroup pause, CanvasGroup settings, CanvasGroup win,
            TextMeshProUGUI hudLvl, Button hudPause, Button hudHint,
            Button playBtn, TextMeshProUGUI playLbl, Button lvlsBtn, Button menuSetBtn,
            RectTransform worldsRoot, Button lvlBackBtn, TextMeshProUGUI wLvlsTitle, RectTransform lvlBtnsRoot, Button wLvlsBackBtn,
            Button pResume, Button pRestart, Button pLvls, Button pSet, Button pMenu,
            Image[] wStars, TextMeshProUGUI wMoves, Button wNext, Button wReplay, Button wLvls,
            Slider mSlider, Slider sSlider, Toggle mToggle, Toggle hToggle, Button resetBtn, TextMeshProUGUI resetLbl, Button setBack,
            Sprite pill, Sprite circle, Sprite ring, Sprite star, TMP_FontAsset font)
        {
            gameManager = gm; saveSystem = save; audioManager = audio; hapticsManager = haptics;
            mainMenuGroup = menu; hudGroup = hud; levelSelectGroup = lvlSel; worldLevelsGroup = worldLvls;
            pauseGroup = pause; settingsGroup = settings; winGroup = win;
            hudLevelLabel = hudLvl; hudPauseButton = hudPause; hudHintButton = hudHint;
            playButton = playBtn; playButtonLabel = playLbl; levelsButton = lvlsBtn; menuSettingsButton = menuSetBtn;
            worldCardsContent = worldsRoot; levelSelectBackButton = lvlBackBtn;
            worldLevelsTitle = wLvlsTitle; levelButtonsContent = lvlBtnsRoot; worldLevelsBackButton = wLvlsBackBtn;
            pauseResumeButton = pResume; pauseRestartButton = pRestart; pauseLevelsButton = pLvls;
            pauseSettingsButton = pSet; pauseMenuButton = pMenu;
            winStarImages = wStars; winMovesLabel = wMoves;
            winNextButton = wNext; winReplayButton = wReplay; winLevelsButton = wLvls;
            musicSlider = mSlider; sfxSlider = sSlider; muteToggle = mToggle; hapticsToggle = hToggle;
            resetProgressButton = resetBtn; resetButtonLabel = resetLbl; settingsBackButton = setBack;
            pillSprite = pill; circleSprite = circle; ringSprite = ring; starSprite = star; uiFont = font;
        }

        private void Awake()
        {
            // Lock gameplay input immediately before GameManager.Start loads the background temple!
            gameManager?.SetGameplayInputActive(false);

            SetGroupVisibleImmediate(mainMenuGroup, true);
            SetGroupVisibleImmediate(hudGroup, false);
            SetGroupVisibleImmediate(levelSelectGroup, false);
            SetGroupVisibleImmediate(worldLevelsGroup, false);
            SetGroupVisibleImmediate(pauseGroup, false);
            SetGroupVisibleImmediate(settingsGroup, false);
            SetGroupVisibleImmediate(winGroup, false);
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnLevelLoaded += HandleLevelLoaded;
                gameManager.OnLevelWon += HandleLevelWon;
                gameManager.OnPauseRequested += HandlePauseRequested;
            }

            playButton?.onClick.AddListener(OnPlayClicked);
            levelsButton?.onClick.AddListener(OpenLevelSelect);
            menuSettingsButton?.onClick.AddListener(() => OpenSettings(UIScreen.MainMenu));

            hudPauseButton?.onClick.AddListener(OpenPause);
            hudHintButton?.onClick.AddListener(OnHintClicked);

            levelSelectBackButton?.onClick.AddListener(OpenMainMenu);
            worldLevelsBackButton?.onClick.AddListener(OpenLevelSelect);

            pauseResumeButton?.onClick.AddListener(ResumeGame);
            pauseRestartButton?.onClick.AddListener(RestartFromPause);
            pauseLevelsButton?.onClick.AddListener(OpenLevelSelect);
            pauseSettingsButton?.onClick.AddListener(() => OpenSettings(UIScreen.Pause));
            pauseMenuButton?.onClick.AddListener(OpenMainMenu);

            winNextButton?.onClick.AddListener(OnWinNextClicked);
            winReplayButton?.onClick.AddListener(OnWinReplayClicked);
            winLevelsButton?.onClick.AddListener(OpenLevelSelect);

            musicSlider?.onValueChanged.AddListener(OnMusicSliderChanged);
            sfxSlider?.onValueChanged.AddListener(OnSfxSliderChanged);
            muteToggle?.onValueChanged.AddListener(OnMuteToggled);
            hapticsToggle?.onValueChanged.AddListener(OnHapticsToggled);
            resetProgressButton?.onClick.AddListener(OnResetProgressClicked);
            settingsBackButton?.onClick.AddListener(CloseSettings);
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnLevelLoaded -= HandleLevelLoaded;
                gameManager.OnLevelWon -= HandleLevelWon;
                gameManager.OnPauseRequested -= HandlePauseRequested;
            }
            KillAllTweens();
        }

        private void Start()
        {
            ApplySavedSettingsToSystems();
            RefreshPlayButtonLabel();
            // Live floating temple renders peacefully behind the Main Menu with input paused.
            gameManager?.SetGameplayInputActive(false);
            ShowScreen(UIScreen.MainMenu, immediate: true);
        }

        private void Update()
        {
            if (_resetArmed)
            {
                _resetArmTimer -= Time.unscaledDeltaTime;
                if (_resetArmTimer <= 0f)
                {
                    _resetArmed = false;
                    if (resetButtonLabel != null)
                        resetButtonLabel.text = "Reset Progress";
                }
            }
        }

        public void OpenMainMenu()
        {
            PlayChime();
            RefreshPlayButtonLabel();
            gameManager?.SetPaused(false);
            gameManager?.SetGameplayInputActive(false);
            ShowScreen(UIScreen.MainMenu);
        }

        public void OnPlayClicked()
        {
            PlayChime();
            int target = saveSystem != null ? saveSystem.Data.lastPlayedLevel : 0;
            if (gameManager?.Loader != null)
                target = Mathf.Clamp(target, 0, Mathf.Max(0, gameManager.Loader.TotalLevelCount - 1));

            gameManager?.SetPaused(false);
            gameManager?.SetGameplayInputActive(true);
            gameManager?.LoadLevel(target, recordAsLastPlayed: true);
            ShowScreen(UIScreen.Hud);
        }

        public void OpenLevelSelect()
        {
            PlayChime();
            gameManager?.SetGameplayInputActive(false);
            RebuildWorldCards();
            ShowScreen(UIScreen.LevelSelect);
        }

        public void OpenWorldLevels(int worldIndex)
        {
            PlayChime();
            _selectedWorldIndex = worldIndex;
            RebuildWorldLevelButtons(worldIndex);
            ShowScreen(UIScreen.WorldLevels);
        }

        public void OpenPause()
        {
            if (_currentScreen != UIScreen.Hud) return;
            PlayChime();
            gameManager?.SetPaused(true);
            ShowScreen(UIScreen.Pause);
        }

        public void ResumeGame()
        {
            PlayChime();
            gameManager?.SetPaused(false);
            ShowScreen(UIScreen.Hud);
            gameManager?.SetGameplayInputActive(true);
        }

        public void RestartFromPause()
        {
            PlayChime();
            gameManager?.SetPaused(false);
            gameManager?.RestartLevel();
            ShowScreen(UIScreen.Hud);
            gameManager?.SetGameplayInputActive(true);
        }

        public void OpenSettings(UIScreen returnTo)
        {
            PlayChime();
            _settingsReturnScreen = returnTo;
            _resetArmed = false;
            if (resetButtonLabel != null) resetButtonLabel.text = "Reset Progress";
            SyncSettingsControlsFromSave();
            ShowScreen(UIScreen.Settings);
        }

        public void CloseSettings()
        {
            PlayChime();
            ShowScreen(_settingsReturnScreen);
        }

        private void OnHintClicked()
        {
            if (gameManager == null || gameManager.Model == null || gameManager.Model.HasWon)
                return;

            if (HintAdHandler != null)
                HintAdHandler.Invoke(() => gameManager?.RequestHint());
            else
                gameManager.RequestHint();
        }

        private void OnWinNextClicked()
        {
            PlayChime();
            gameManager?.SetGameplayInputActive(true);
            gameManager?.LoadNextLevel();
            ShowScreen(UIScreen.Hud);
        }

        private void OnWinReplayClicked()
        {
            PlayChime();
            gameManager?.SetGameplayInputActive(true);
            gameManager?.RestartLevel();
            ShowScreen(UIScreen.Hud);
        }

        private void HandlePauseRequested()
        {
            if (_currentScreen == UIScreen.Hud) OpenPause();
            else if (_currentScreen == UIScreen.Pause) ResumeGame();
            else if (_currentScreen == UIScreen.Settings) CloseSettings();
            else if (_currentScreen == UIScreen.WorldLevels) OpenLevelSelect();
            else if (_currentScreen == UIScreen.LevelSelect) OpenMainMenu();
        }

        private void HandleLevelLoaded(LevelData data, WorldPaletteSO palette, int globalIndex)
        {
            if (hudLevelLabel != null)
            {
                hudLevelLabel.text = $"{globalIndex + 1}  ·  {data.displayName}";
            }
            RefreshPlayButtonLabel();
        }

        private void HandleLevelWon(int globalIndex, int actions, int parMoves)
        {
            int stars = SaveSystem.ComputeStars(actions, parMoves);
            if (winMovesLabel != null)
                winMovesLabel.text = $"{actions} moves  ·  Par {parMoves}";

            ShowScreen(UIScreen.Win);

            // Animate 1..3 stars popping gently in sequence.
            if (winStarImages != null)
            {
                for (int i = 0; i < winStarImages.Length; i++)
                {
                    Image star = winStarImages[i];
                    if (star == null) continue;
                    bool earned = i < stars;
                    star.color = earned ? StarGold : StarEmpty;
                    star.rectTransform.localScale = earned ? Vector3.zero : Vector3.one * 0.85f;
                    if (earned)
                    {
                        float delay = 0.22f + i * 0.16f;
                        var t = DOVirtual.Float(0f, 1f, 0.36f, u =>
                        {
                            if (star != null)
                            {
                                float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.28f;
                                star.rectTransform.localScale = Vector3.one * Mathf.Lerp(0f, s, u);
                            }
                        }).SetDelay(delay).SetEase(Ease.OutCubic).OnComplete(() =>
                        {
                            if (star != null) star.rectTransform.localScale = Vector3.one;
                        });
                        _activeTweens.Add(t);
                    }
                }
            }
        }

        private void ShowScreen(UIScreen next, bool immediate = false)
        {
            _currentScreen = next;

            // Keep HUD subtly visible underneath Pause and Win overlays for premium depth.
            bool keepHud = next == UIScreen.Hud || next == UIScreen.Pause || next == UIScreen.Win;
            FadeGroup(mainMenuGroup, next == UIScreen.MainMenu, immediate, scalePop: false);
            FadeGroup(hudGroup, keepHud, immediate, scalePop: false);
            FadeGroup(levelSelectGroup, next == UIScreen.LevelSelect, immediate, scalePop: true);
            FadeGroup(worldLevelsGroup, next == UIScreen.WorldLevels, immediate, scalePop: true);
            FadeGroup(pauseGroup, next == UIScreen.Pause, immediate, scalePop: true);
            FadeGroup(settingsGroup, next == UIScreen.Settings, immediate, scalePop: true);
            FadeGroup(winGroup, next == UIScreen.Win, immediate, scalePop: true);
        }

        private void FadeGroup(CanvasGroup group, bool visible, bool immediate, bool scalePop)
        {
            if (group == null) return;
            if (_groupTweens.TryGetValue(group, out Tween prev))
                prev?.Kill();

            group.blocksRaycasts = visible;
            group.interactable = visible;

            if (immediate)
            {
                group.alpha = visible ? 1f : 0f;
                group.gameObject.SetActive(visible);
                group.transform.localScale = Vector3.one;
                return;
            }

            if (visible)
                group.gameObject.SetActive(true);

            float start = group.alpha;
            float target = visible ? 1f : 0f;
            var t = DOVirtual.Float(0f, 1f, 0.22f, u =>
            {
                if (group == null) return;
                group.alpha = Mathf.Lerp(start, target, u);
                if (scalePop && visible)
                {
                    float s = Mathf.Lerp(0.95f, 1f, u);
                    group.transform.localScale = new Vector3(s, s, 1f);
                }
            }).SetEase(Ease.OutCubic).SetUpdate(true).OnComplete(() =>
            {
                if (group == null) return;
                if (!visible) group.gameObject.SetActive(false);
                group.transform.localScale = Vector3.one;
            });
            _groupTweens[group] = t;
            _activeTweens.Add(t);
        }

        private void SetGroupVisibleImmediate(CanvasGroup group, bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
            group.gameObject.SetActive(visible);
        }

        private void RebuildWorldCards()
        {
            for (int i = 0; i < _dynamicCards.Count; i++)
                if (_dynamicCards[i] != null) Destroy(_dynamicCards[i]);
            _dynamicCards.Clear();

            CampaignManifest manifest = gameManager?.Loader?.Manifest;
            if (manifest?.worlds == null || worldCardsContent == null) return;

            for (int w = 0; w < manifest.worlds.Length; w++)
            {
                WorldManifestEntry world = manifest.worlds[w];
                WorldPaletteSO palette = gameManager.Loader.GetPaletteForWorld(w);
                bool unlocked = saveSystem == null || saveSystem.IsWorldUnlocked(w, manifest);
                int done = saveSystem != null ? saveSystem.GetWorldCompletedCount(world.levelIds) : 0;
                int stars = saveSystem != null ? saveSystem.GetWorldStars(world.levelIds) : 0;
                int total = world.levelIds != null ? world.levelIds.Length : 20;

                GameObject card = new GameObject($"WorldCard_{w + 1}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                card.transform.SetParent(worldCardsContent, false);
                var le = card.GetComponent<LayoutElement>();
                le.preferredHeight = 168f;

                var bg = card.GetComponent<Image>();
                bg.sprite = pillSprite;
                bg.type = Image.Type.Sliced;
                bg.color = unlocked
                    ? new Color(0.18f, 0.19f, 0.32f, 0.78f)
                    : new Color(0.18f, 0.19f, 0.24f, 0.42f);

                // Palette swatch strip on left edge (crisp bookmark bar)
                var swatchGo = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
                swatchGo.transform.SetParent(card.transform, false);
                var swRt = swatchGo.GetComponent<RectTransform>();
                swRt.anchorMin = new Vector2(0f, 0.22f);
                swRt.anchorMax = new Vector2(0f, 0.78f);
                swRt.anchoredPosition = new Vector2(40f, 0f);
                swRt.sizeDelta = new Vector2(18f, 0f);
                var swImg = swatchGo.GetComponent<Image>();
                swImg.sprite = pillSprite;
                swImg.type = Image.Type.Sliced;
                swImg.pixelsPerUnitMultiplier = 2.8f;
                Color palCol = palette != null ? palette.skyHorizon : new Color(0.75f, 0.75f, 0.9f);
                swImg.color = unlocked ? palCol : new Color(0.45f, 0.47f, 0.52f, 0.65f);

                // World title + subtitle
                TextMeshProUGUI title = MakeTmp(card.transform, "Title",
                    $"{w + 1}.  {world.displayName}", 34f, TextAlignmentOptions.Left,
                    unlocked ? Color.white : new Color(0.78f, 0.80f, 0.84f, 0.65f));
                var tRt = title.rectTransform;
                tRt.anchorMin = new Vector2(0f, 0.52f);
                tRt.anchorMax = new Vector2(0.72f, 0.90f);
                tRt.offsetMin = new Vector2(82f, 0f);
                tRt.offsetMax = Vector2.zero;

                string sub = unlocked
                    ? $"Stars {stars}/{total * 3}   ·   {done}/{total}"
                    : $"Complete {SaveSystem.CompletedRequiredToUnlockNextWorld} in World {w}";
                TextMeshProUGUI subTmp = MakeTmp(card.transform, "Sub", sub, 24f, TextAlignmentOptions.Left,
                    unlocked ? new Color(1f, 0.90f, 0.68f, 0.92f) : new Color(0.72f, 0.74f, 0.78f, 0.6f));
                var sRt = subTmp.rectTransform;
                sRt.anchorMin = new Vector2(0f, 0.14f);
                sRt.anchorMax = new Vector2(0.72f, 0.50f);
                sRt.offsetMin = new Vector2(82f, 0f);
                sRt.offsetMax = Vector2.zero;

                // Radial progress ring on right side
                var ringBgGo = new GameObject("RingBg", typeof(RectTransform), typeof(Image));
                ringBgGo.transform.SetParent(card.transform, false);
                var rbRt = ringBgGo.GetComponent<RectTransform>();
                rbRt.anchorMin = new Vector2(1f, 0.5f);
                rbRt.anchorMax = new Vector2(1f, 0.5f);
                rbRt.anchoredPosition = new Vector2(-78f, 0f);
                rbRt.sizeDelta = new Vector2(88f, 88f);
                var rbImg = ringBgGo.GetComponent<Image>();
                rbImg.sprite = ringSprite;
                rbImg.color = new Color(1f, 1f, 1f, 0.16f);

                var ringFillGo = new GameObject("RingFill", typeof(RectTransform), typeof(Image));
                ringFillGo.transform.SetParent(rbRt, false);
                var rfRt = ringFillGo.GetComponent<RectTransform>();
                rfRt.anchorMin = Vector2.zero;
                rfRt.anchorMax = Vector2.one;
                rfRt.offsetMin = Vector2.zero;
                rfRt.offsetMax = Vector2.zero;
                var rfImg = ringFillGo.GetComponent<Image>();
                rfImg.sprite = ringSprite;
                rfImg.type = Image.Type.Filled;
                rfImg.fillMethod = Image.FillMethod.Radial360;
                rfImg.fillOrigin = (int)Image.Origin360.Top;
                rfImg.fillAmount = total > 0 ? done / (float)total : 0f;
                rfImg.color = unlocked ? (palette != null ? palette.waterShallow : StarGold) : Color.gray;

                TextMeshProUGUI pctTmp = MakeTmp(rbRt, "Count", unlocked ? $"{done}" : "—", 28f, TextAlignmentOptions.Center, Color.white);
                pctTmp.rectTransform.anchorMin = Vector2.zero;
                pctTmp.rectTransform.anchorMax = Vector2.one;
                pctTmp.rectTransform.offsetMin = Vector2.zero;
                pctTmp.rectTransform.offsetMax = Vector2.zero;

                var btn = card.GetComponent<Button>();
                btn.interactable = unlocked;
                int capturedWorld = w;
                btn.onClick.AddListener(() => OpenWorldLevels(capturedWorld));

                _dynamicCards.Add(card);
            }
        }

        private void RebuildWorldLevelButtons(int worldIndex)
        {
            for (int i = 0; i < _dynamicLevelButtons.Count; i++)
                if (_dynamicLevelButtons[i] != null) Destroy(_dynamicLevelButtons[i]);
            _dynamicLevelButtons.Clear();

            CampaignManifest manifest = gameManager?.Loader?.Manifest;
            if (manifest?.worlds == null || worldIndex < 0 || worldIndex >= manifest.worlds.Length || levelButtonsContent == null)
                return;

            WorldManifestEntry world = manifest.worlds[worldIndex];
            if (worldLevelsTitle != null)
                worldLevelsTitle.text = $"{worldIndex + 1}  ·  {world.displayName}";

            int baseGlobal = 0;
            for (int w = 0; w < worldIndex; w++)
                baseGlobal += manifest.worlds[w].levelIds.Length;

            for (int i = 0; i < world.levelIds.Length; i++)
            {
                string id = world.levelIds[i];
                int stars = saveSystem != null ? saveSystem.GetStars(id) : 0;
                int globalIdx = baseGlobal + i;

                var go = new GameObject($"LvlBtn_{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(levelButtonsContent, false);
                var img = go.GetComponent<Image>();
                img.sprite = pillSprite;
                img.type = Image.Type.Sliced;
                img.color = stars > 0
                    ? new Color(0.28f, 0.56f, 0.62f, 0.90f)
                    : new Color(0.20f, 0.22f, 0.36f, 0.78f);

                TextMeshProUGUI num = MakeTmp(go.transform, "Num", $"{i + 1}", 32f, TextAlignmentOptions.Center, Color.white);
                num.rectTransform.anchorMin = new Vector2(0f, 0.36f);
                num.rectTransform.anchorMax = new Vector2(1f, 0.92f);
                num.rectTransform.offsetMin = Vector2.zero;
                num.rectTransform.offsetMax = Vector2.zero;

                // Render crisp real UI_Star icons instead of font glyphs.
                for (int sIdx = 0; sIdx < 3; sIdx++)
                {
                    var sGo = new GameObject($"StarIcon_{sIdx}", typeof(RectTransform), typeof(Image));
                    sGo.transform.SetParent(go.transform, false);
                    var stRt = sGo.GetComponent<RectTransform>();
                    stRt.anchorMin = new Vector2(0.5f, 0.24f);
                    stRt.anchorMax = new Vector2(0.5f, 0.24f);
                    stRt.anchoredPosition = new Vector2((sIdx - 1) * 32f, 0f);
                    stRt.sizeDelta = new Vector2(24f, 24f);
                    var stImg = sGo.GetComponent<Image>();
                    stImg.sprite = starSprite;
                    stImg.color = sIdx < stars ? StarGold : StarEmpty;
                    stImg.raycastTarget = false;
                }

                var btn = go.GetComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    PlayChime();
                    gameManager?.SetPaused(false);
                    gameManager?.SetGameplayInputActive(true);
                    gameManager?.LoadLevel(globalIdx, recordAsLastPlayed: true);
                    ShowScreen(UIScreen.Hud);
                });

                _dynamicLevelButtons.Add(go);
            }
        }

        private void ApplySavedSettingsToSystems()
        {
            if (saveSystem == null) return;
            SaveData d = saveSystem.Data;
            audioManager?.SetMusicVolume(d.musicVolume);
            audioManager?.SetSfxVolume(d.sfxVolume);
            audioManager?.SetMuted(d.isMuted);
            if (hapticsManager != null)
                hapticsManager.HapticsEnabled = d.hapticsEnabled;
            SyncSettingsControlsFromSave();
        }

        private void SyncSettingsControlsFromSave()
        {
            if (saveSystem == null) return;
            SaveData d = saveSystem.Data;
            musicSlider?.SetValueWithoutNotify(d.musicVolume);
            sfxSlider?.SetValueWithoutNotify(d.sfxVolume);
            muteToggle?.SetIsOnWithoutNotify(d.isMuted);
            hapticsToggle?.SetIsOnWithoutNotify(d.hapticsEnabled);
        }

        private void OnMusicSliderChanged(float val)
        {
            audioManager?.SetMusicVolume(val);
            saveSystem?.SetAudioSettings(val, audioManager != null ? audioManager.SfxVolume : val, audioManager != null && audioManager.IsMuted);
        }

        private void OnSfxSliderChanged(float val)
        {
            audioManager?.SetSfxVolume(val);
            saveSystem?.SetAudioSettings(audioManager != null ? audioManager.MusicVolume : val, val, audioManager != null && audioManager.IsMuted);
        }

        private void OnMuteToggled(bool muted)
        {
            audioManager?.SetMuted(muted);
            saveSystem?.SetAudioSettings(
                audioManager != null ? audioManager.MusicVolume : 0.65f,
                audioManager != null ? audioManager.SfxVolume : 0.8f,
                muted);
        }

        private void OnHapticsToggled(bool enabled)
        {
            if (hapticsManager != null) hapticsManager.HapticsEnabled = enabled;
            saveSystem?.SetHapticsEnabled(enabled);
        }

        private void OnResetProgressClicked()
        {
            if (!_resetArmed)
            {
                _resetArmed = true;
                _resetArmTimer = 3.0f;
                if (resetButtonLabel != null) resetButtonLabel.text = "Tap again to erase";
                return;
            }

            _resetArmed = false;
            saveSystem?.ResetAllProgress();
            if (resetButtonLabel != null) resetButtonLabel.text = "Progress Cleared";
            RefreshPlayButtonLabel();
            PlayChime();
        }

        private void RefreshPlayButtonLabel()
        {
            if (playButtonLabel == null) return;
            int idx = saveSystem != null ? saveSystem.Data.lastPlayedLevel : 0;
            if (gameManager?.Loader != null && gameManager.Loader.TotalLevelCount > 0)
                idx = Mathf.Clamp(idx, 0, gameManager.Loader.TotalLevelCount - 1);
            playButtonLabel.text = idx > 0 ? $"Continue  ·  {idx + 1}" : "Play";
        }

        private void PlayChime()
        {
            audioManager?.PlayUiChime();
        }

        private TextMeshProUGUI MakeTmp(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (uiFont != null) tmp.font = uiFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = col;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void KillAllTweens()
        {
            for (int i = 0; i < _activeTweens.Count; i++)
                _activeTweens[i]?.Kill();
            _activeTweens.Clear();
        }
    }
}
