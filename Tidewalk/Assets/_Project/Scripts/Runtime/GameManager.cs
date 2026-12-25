using System;
using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Orchestrates the complete Tidewalk gameplay loop:
    /// loading levels, binding GridModel + visuals + input + water gauge,
    /// handling water changes / flood warnings / win feedback, and advancing through all 200 levels.
    /// Emits clean events for Phase 5 Audio/VFX and Phase 6 UIManager/SaveSystem.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core Systems")]
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private LevelVisualBuilder visualBuilder;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private InputHandler inputHandler;
        [SerializeField] private WaterGaugeUI waterGaugeUI;
        [SerializeField] private TapRippleIndicator tapRipple;
        [SerializeField] private HapticsManager hapticsManager;

        [Header("Minimal Phase 4 HUD")]
        [SerializeField] private Text levelLabel;
        [SerializeField] private CanvasGroup hintToastGroup;
        [SerializeField] private Text hintToastLabel;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private Text winDetailLabel;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button replayButton;

        [Header("Launch Settings")]
        [SerializeField] private int startGlobalLevelIndex = 0;
        [SerializeField] private bool autoLoadOnStart = true;

        private GridModel _model;
        private WorldPaletteSO _currentPalette;
        private int _currentGlobalIndex;
        private bool _isPaused;
        private bool _gameplayAllowed = true;
        private Tween _toastTween;

        public GridModel Model => _model;
        public LevelLoader Loader => levelLoader;
        public WorldPaletteSO CurrentPalette => _currentPalette;
        public int CurrentGlobalIndex => _currentGlobalIndex;
        public bool IsLevelLoaded => _model != null;
        public bool IsPaused => _isPaused;
        public bool IsGameplayAllowed => _gameplayAllowed;

        public event Action<LevelData, WorldPaletteSO, int> OnLevelLoaded;
        public event Action<int, int> OnWaterChanged; // previous, next
        public event Action<WaterChangeFailureReason> OnWaterChangeDenied;
        public event Action<int, int, int> OnLevelWon; // globalIndex, totalActions, parMoves
        public event Action OnHintRequested;
        public event Action OnPauseRequested;

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            inputHandler?.SetGameplayEnabled(_gameplayAllowed && !paused && _model != null && !_model.HasWon);
        }

        public void SetGameplayInputActive(bool active)
        {
            _gameplayAllowed = active;
            inputHandler?.SetGameplayEnabled(active && !_isPaused && _model != null && !_model.HasWon);
        }

        public void ConfigureReferences(
            LevelLoader loader,
            LevelVisualBuilder visuals,
            PlayerController player,
            InputHandler input,
            WaterGaugeUI gauge,
            TapRippleIndicator ripple,
            HapticsManager haptics,
            Text levelText,
            CanvasGroup toastGroup,
            Text toastText,
            GameObject winOverlay,
            Text winDetail,
            Button nextBtn,
            Button replayBtn)
        {
            levelLoader = loader;
            visualBuilder = visuals;
            playerController = player;
            inputHandler = input;
            waterGaugeUI = gauge;
            tapRipple = ripple;
            hapticsManager = haptics;
            levelLabel = levelText;
            hintToastGroup = toastGroup;
            hintToastLabel = toastText;
            winPanel = winOverlay;
            winDetailLabel = winDetail;
            nextButton = nextBtn;
            replayButton = replayBtn;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void OnEnable()
        {
            if (inputHandler != null)
            {
                inputHandler.OnTileTapped += HandleTileTapped;
                inputHandler.OnWaterStepKey += HandleWaterStepKey;
                inputHandler.OnRestartPressed += RestartLevel;
                inputHandler.OnHintPressed += RequestHint;
                inputHandler.OnPausePressed += HandlePausePressed;
            }

            if (waterGaugeUI != null)
                waterGaugeUI.OnWaterTargetSelected += HandleWaterTargetSelected;

            if (playerController != null)
            {
                playerController.OnReachedGoal += HandlePlayerReachedGoal;
                playerController.OnAutoWaterChanged += HandleAutoWaterChanged;
                playerController.OnMechanicStateChanged += HandleMechanicStateChanged;
                playerController.OnStepCompleted += HandleStepForTideCue;
            }

            if (nextButton != null)
                nextButton.onClick.AddListener(LoadNextLevel);

            if (replayButton != null)
                replayButton.onClick.AddListener(RestartLevel);
        }

        private void OnDisable()
        {
            if (inputHandler != null)
            {
                inputHandler.OnTileTapped -= HandleTileTapped;
                inputHandler.OnWaterStepKey -= HandleWaterStepKey;
                inputHandler.OnRestartPressed -= RestartLevel;
                inputHandler.OnHintPressed -= RequestHint;
                inputHandler.OnPausePressed -= HandlePausePressed;
            }

            if (waterGaugeUI != null)
                waterGaugeUI.OnWaterTargetSelected -= HandleWaterTargetSelected;

            if (playerController != null)
            {
                playerController.OnReachedGoal -= HandlePlayerReachedGoal;
                playerController.OnAutoWaterChanged -= HandleAutoWaterChanged;
                playerController.OnMechanicStateChanged -= HandleMechanicStateChanged;
                playerController.OnStepCompleted -= HandleStepForTideCue;
            }

            if (nextButton != null)
                nextButton.onClick.RemoveListener(LoadNextLevel);

            if (replayButton != null)
                replayButton.onClick.RemoveListener(RestartLevel);
        }

        private void OnDestroy()
        {
            _toastTween?.Kill();
        }

        private void Start()
        {
            if (hintToastGroup != null)
                hintToastGroup.alpha = 0f;

            if (winPanel != null)
                winPanel.SetActive(false);

            if (autoLoadOnStart)
            {
                // Restore saved level on cold launch without overwriting progress!
                int launchIdx = startGlobalLevelIndex;
                if (SaveSystem.Instance != null && levelLoader != null)
                {
                    int maxIdx = Mathf.Max(0, levelLoader.TotalLevelCount - 1);
                    launchIdx = Mathf.Clamp(SaveSystem.Instance.Data.lastPlayedLevel, 0, maxIdx);
                }
                LoadLevel(launchIdx, recordAsLastPlayed: false);
            }
        }

        public bool LoadLevel(int globalIndex)
        {
            return LoadLevel(globalIndex, recordAsLastPlayed: true);
        }

        public bool LoadLevel(int globalIndex, bool recordAsLastPlayed)
        {
            if (levelLoader == null || visualBuilder == null)
                return false;

            if (!levelLoader.TryLoadLevelByGlobalIndex(globalIndex, out LevelData data, out WorldPaletteSO palette))
                return false;

            _currentGlobalIndex = globalIndex;
            _currentPalette = palette;
            _model = new GridModel(data);

            if (winPanel != null)
                winPanel.SetActive(false);

            _toastTween?.Kill();
            if (hintToastGroup != null)
                hintToastGroup.alpha = 0f;

            visualBuilder.BuildLevel(_model, palette, animateCamera: true);

            if (playerController != null)
                playerController.Bind(_model, visualBuilder, visualBuilder.PlayerInstance);

            if (waterGaugeUI != null)
                waterGaugeUI.SetRangeAndLevel(_model.MinWater, _model.MaxWater, _model.WaterLevel, immediate: true);

            // Only enable world taps & keyboard gameplay controls when gameplay is actually active
            // (never behind Main Menu, Level Select, Pause, or Settings!).
            if (inputHandler != null)
                inputHandler.SetGameplayEnabled(_gameplayAllowed && !_isPaused);

            if (levelLabel != null)
            {
                string title = string.IsNullOrEmpty(data.displayName) ? data.levelId : data.displayName;
                levelLabel.text = $"{globalIndex + 1}  ·  {title}";
            }

            if (_gameplayAllowed)
            {
                if (data.isTutorial && !string.IsNullOrEmpty(data.tutorialHintKey))
                    ShowTutorialHint(data.tutorialHintKey);
                else if (data.levelInWorld == 0 && data.worldIndex > 0)
                    ShowWorldMechanicIntro(data);
            }

            if (recordAsLastPlayed)
                SaveSystem.Instance?.SetLastPlayedLevel(globalIndex);

            OnLevelLoaded?.Invoke(data, palette, globalIndex);
            return true;
        }

        private void ShowWorldMechanicIntro(LevelData data)
        {
            string msg;
            switch (data.worldIndex)
            {
                case 1: msg = $"Tide sealed to levels {data.minWater}–{data.maxWater}"; break;
                case 2: msg = "Follow the golden one-way arrows"; break;
                case 3: msg = "Tap a rail raft to glide across the canal"; break;
                case 4: msg = "Step on switches to lower matching gates"; break;
                case 5: msg = "Plum rafts move opposite to the tide"; break;
                case 6: msg = "Cracked stones collapse after you leave"; break;
                case 7: msg = $"Tide shifts on its own every {data.tideStepInterval} moves"; break;
                case 8: msg = "Tap rotating bridges to turn them 90°"; break;
                case 9: msg = "Every tide lesson comes together here"; break;
                default: msg = null; break;
            }
            if (!string.IsNullOrEmpty(msg))
                ShowToast(msg, 3.4f);
        }

        private void HandlePausePressed()
        {
            OnPauseRequested?.Invoke();
        }

        public void RestartLevel()
        {
            LoadLevel(_currentGlobalIndex);
        }

        public void LoadNextLevel()
        {
            if (levelLoader == null) return;
            int next = (_currentGlobalIndex + 1) % Mathf.Max(1, levelLoader.TotalLevelCount);
            LoadLevel(next);
        }

        public void RequestHint()
        {
            if (_model == null || _model.HasWon) return;

            SolveResult solve = LevelSolver.SolveFromCurrentState(_model, maxStates: 40000);
            if (solve.Solvable && solve.Solution.Count > 0)
            {
                SolverAction next = solve.Solution[0];
                string msg;
                switch (next.Type)
                {
                    case SolverActionType.SetWater:
                        msg = $"Try water level {next.TargetValue}";
                        waterGaugeUI?.PulseHintMark(next.TargetValue);
                        break;
                    case SolverActionType.Move:
                        msg = "Step to the glowing tile";
                        break;
                    case SolverActionType.RotateStair:
                        msg = "Tap the rotating stair";
                        break;
                    case SolverActionType.AdvanceRail:
                        msg = "Tap the moving rail raft";
                        break;
                    default:
                        msg = "Look closely at the path";
                        break;
                }
                ShowToast(msg, 2.2f);
                if (tapRipple != null && next.TargetCoord.IsValid)
                {
                    int h = _model.GetTopHeight(next.TargetCoord);
                    Vector3 hintPos = LevelMetrics.GetCellTopWorldPos(next.TargetCoord, h, _model.Width, _model.Height);
                    if (visualBuilder != null && visualBuilder.TryGetRaftView(next.TargetCoord, out RaftView hintRaft))
                        hintPos.y = hintRaft.CurrentTopY;
                    tapRipple.Show(hintPos, true);
                }
            }
            else
            {
                ShowToast("Try restarting this temple", 2.2f);
            }

            OnHintRequested?.Invoke();
        }

        private void HandleTileTapped(GridCoord coord)
        {
            if (!_gameplayAllowed || _isPaused || _model == null || _model.HasWon || playerController == null)
                return;

            // 1) If player taps a moving rail raft while standing on it, advance the rail raft!
            if (visualBuilder != null && visualBuilder.TryFindRailAtCoord(coord, out int railIdx))
            {
                if (coord == _model.PlayerPos && !playerController.IsWalking)
                {
                    AdvanceRail(railIdx, coord);
                    return;
                }
            }

            // 2) Try standard BFS walk first.
            bool moved = playerController.TryCommandMove(coord);
            if (!moved && !playerController.IsWalking)
            {
                // 3) Interactive rotating stairs: tap to rotate 90°!
                CellData tapped = _model.GetCell(coord);
                if (tapped.isRotatingStair && _model.HasMechanic(MechanicFlags.RotatingStairs))
                {
                    if (_model.TryRotateStair(coord))
                    {
                        visualBuilder?.SyncMechanicStates(_model);
                        hapticsManager?.PlayWaterTick();
                        ShowToast("Stair rotated", 1.0f);
                        ShowRippleAt(coord, true);
                        return;
                    }
                }

                // 4) Interactive rail raft: if unreachable from here, summon/advance it along its track!
                if (visualBuilder != null && visualBuilder.TryFindRailAtCoord(coord, out int remoteRailIdx))
                {
                    AdvanceRail(remoteRailIdx, coord);
                    return;
                }
            }

            ShowRippleAt(coord, moved);
        }

        private void AdvanceRail(int railIndex, GridCoord oldCoord)
        {
            if (!_model.TryAdvanceRail(railIndex)) return;
            int stopIdx = (int)((_model.RailPositionsPacked >> (railIndex * 4)) & 0xFu);
            GridCoord newCoord = _model.Level.rails[railIndex].stops[stopIdx];
            visualBuilder?.SyncRailRaft(railIndex, oldCoord, newCoord, 0.34f);

            if (_model.PlayerPos == newCoord && visualBuilder != null && visualBuilder.PlayerInstance != null)
            {
                Vector3 dst = LevelMetrics.GetCellTopWorldPos(newCoord, _model.GetTopHeight(newCoord), _model.Width, _model.Height);
                visualBuilder.PlayerInstance.transform.DOMoveX(dst.x, 0.34f).SetEase(Ease.InOutCubic);
                visualBuilder.PlayerInstance.transform.DOMoveZ(dst.z, 0.34f).SetEase(Ease.InOutCubic);
            }

            playerController?.RefreshStandingRaft();
            hapticsManager?.PlayWaterTick();
            ShowRippleAt(newCoord, true);
        }

        private void ShowRippleAt(GridCoord coord, bool reachable)
        {
            if (tapRipple == null || _model == null) return;
            int h = _model.GetTopHeight(coord);
            Vector3 pos = LevelMetrics.GetCellTopWorldPos(coord, h, _model.Width, _model.Height);
            if (visualBuilder != null && visualBuilder.TryGetRaftView(coord, out RaftView raft))
                pos.y = raft.CurrentTopY;
            tapRipple.Show(pos, reachable);
        }

        private void HandleAutoWaterChanged(int newWater)
        {
            float duration = visualBuilder?.WaterController != null
                ? visualBuilder.WaterController.TweenDuration
                : 0.45f;
            visualBuilder?.SyncWaterAndRafts(newWater, duration);
            waterGaugeUI?.SetDisplayedLevel(newWater, immediate: false);
            playerController?.RefreshStandingRaft();
            ShowToast($"Tide shifted to {newWater}", 1.3f);
        }

        private void HandleMechanicStateChanged()
        {
            visualBuilder?.SyncMechanicStates(_model);
        }

        private void HandleStepForTideCue(GridCoord coord)
        {
            if (_model == null || !_model.HasMechanic(MechanicFlags.TideSteps) || _model.Level.tideStepInterval <= 0 || _model.HasWon)
                return;

            if (_model.MovesUntilTide == 1)
                ShowToast("Tide shifts next move", 1.1f);
        }

        private void HandleWaterStepKey(int delta)
        {
            if (_model == null) return;
            int target = Mathf.Clamp(_model.WaterLevel + delta, GridConstants.MinWaterLevel, GridConstants.MaxWaterLevel);
            TryApplyWaterLevel(target);
        }

        private void HandleWaterTargetSelected(int targetWater)
        {
            TryApplyWaterLevel(targetWater);
        }

        public bool TryApplyWaterLevel(int targetWater)
        {
            if (!_gameplayAllowed || _isPaused || _model == null) return false;

            WaterChangeResult res = _model.TrySetWaterLevel(targetWater);
            if (!res.Success)
            {
                if (res.FailureReason == WaterChangeFailureReason.NoChange)
                    return false;

                waterGaugeUI?.PlayDenyShake();
                if (res.FailureReason == WaterChangeFailureReason.WouldFloodPlayer)
                {
                    playerController?.PlayFloodWarningShake();
                    ShowToast("Move to higher stone or a raft first", 1.8f);
                }
                else if (res.FailureReason == WaterChangeFailureReason.PlayerWalking)
                {
                    ShowToast("Wait until you stop walking", 1.4f);
                }
                else if (res.FailureReason == WaterChangeFailureReason.LockedByLevelRange)
                {
                    ShowToast("Water level is sealed here", 1.5f);
                }

                hapticsManager?.PlayFloodWarning();
                OnWaterChangeDenied?.Invoke(res.FailureReason);
                return false;
            }

            float duration = visualBuilder?.WaterController != null
                ? visualBuilder.WaterController.TweenDuration
                : 0.5f;

            visualBuilder?.SyncWaterAndRafts(res.NewWater, duration);
            visualBuilder?.CameraController?.PlayWaterNudge(res.NewWater > res.PreviousWater ? 1 : -1);
            playerController?.RefreshStandingRaft();
            waterGaugeUI?.SetDisplayedLevel(res.NewWater, immediate: false);
            hapticsManager?.PlayWaterTick();

            OnWaterChanged?.Invoke(res.PreviousWater, res.NewWater);
            return true;
        }

        private void HandlePlayerReachedGoal()
        {
            if (_model == null) return;

            inputHandler?.SetGameplayEnabled(false);
            visualBuilder?.GoalInstance?.TriggerWinBurst();
            visualBuilder?.CameraController?.PlayWinZoomOut();
            hapticsManager?.PlayGoalSuccess();

            if (winPanel != null)
            {
                winPanel.SetActive(true);
                if (winDetailLabel != null)
                {
                    int actions = _model.TotalActionCount;
                    int par = _model.Level.parMoves;
                    int stars = SaveSystem.ComputeStars(actions, par);
                    winDetailLabel.text = $"{new string('★', stars)}{new string('☆', 3 - stars)}   {actions} / {par} moves";
                }
            }

            SaveSystem.Instance?.RecordLevelWin(_model.Level.levelId, _model.TotalActionCount, _model.Level.parMoves, _currentGlobalIndex);
            OnLevelWon?.Invoke(_currentGlobalIndex, _model.TotalActionCount, _model.Level.parMoves);
        }

        private void ShowTutorialHint(string hintKey)
        {
            string msg;
            switch (hintKey)
            {
                case "tutorial_walk": msg = "Tap a tile to walk"; break;
                case "tutorial_pathfind": msg = "Tap across the pool to find a path"; break;
                case "tutorial_raft_lift": msg = "Step on the raft, then raise the water"; break;
                case "tutorial_sinking_stone": msg = "Lower stones sink as the tide rises"; break;
                case "tutorial_flood_warning": msg = "Water cannot flood the stone under you"; break;
                case "tutorial_drain": msg = "Lower the gauge to reveal sunken stone"; break;
                case "tutorial_multi_step": msg = "Lower first, then rise again"; break;
                case "tutorial_no_return": msg = "Sunken stones vanish behind you"; break;
                default: msg = null; break;
            }

            if (!string.IsNullOrEmpty(msg))
                ShowToast(msg, 3.6f);
        }

        public void ShowToast(string message, float holdSeconds = 2.0f)
        {
            if (hintToastGroup == null || hintToastLabel == null) return;

            _toastTween?.Kill();
            hintToastLabel.text = message;
            float startAlpha = hintToastGroup.alpha;
            _toastTween = DOTween.Sequence()
                .Append(DOVirtual.Float(startAlpha, 1f, 0.22f, a => hintToastGroup.alpha = a))
                .AppendInterval(holdSeconds)
                .Append(DOVirtual.Float(1f, 0f, 0.45f, a => hintToastGroup.alpha = a));
        }
    }
}
