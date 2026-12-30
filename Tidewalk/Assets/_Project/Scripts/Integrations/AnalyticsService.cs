using System;
using System.Collections.Generic;
using GameAnalyticsSDK;
using Tidewalk.Core;
using Tidewalk.Runtime;
using UnityEngine;

namespace Tidewalk.Integrations
{
    /// <summary>
    /// Bridges Tidewalk's gameplay events (GameManager) and AdMob lifecycle events into GameAnalytics.
    /// Handles iOS 14+ App Tracking Transparency authorization before initializing GameAnalytics.
    /// Lives outside Tidewalk.Runtime.asmdef so core/runtime tests remain free of native SDK coupling.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnalyticsService : MonoBehaviour, IGameAnalyticsATTListener
    {
        public static AnalyticsService Instance { get; private set; }

        [Header("Options")]
        [SerializeField] private bool initializeOnStart = true;
#pragma warning disable 0414 // Used on iOS device builds.
        [SerializeField] private bool requestIosAttBeforeInit = true;
#pragma warning restore 0414
        [SerializeField] private bool trackWaterEvents = true;
        [SerializeField] private bool debugLogInEditor = true;

        private GameManager _gameManager;
        private bool _initialized;
        private string _activeWorldKey = "World_01";
        private string _activeLevelId = "w01_l01";
        private string _lastStartedLevelId;
        private bool _levelInProgress;

        public bool IsInitialized => _initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Ensure a GameAnalytics component (and its required GA_SpecialEvents) exists.
            if (FindAnyObjectByType<GameAnalytics>() == null)
                gameObject.AddComponent<GameAnalytics>();
        }

        private void Start()
        {
            BindGameManager();
            if (initializeOnStart)
                InitializeSdk();
        }

        private void OnEnable()
        {
            BindGameManager();
        }

        private void OnDisable()
        {
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            UnbindGameManager();
            if (Instance == this)
                Instance = null;
        }

        public void InitializeSdk()
        {
            if (_initialized) return;

#if UNITY_IOS && !UNITY_EDITOR
            if (requestIosAttBeforeInit)
            {
                GameAnalytics.RequestTrackingAuthorization(this);
                return;
            }
#endif
            CompleteGameAnalyticsInit();
        }

        private void CompleteGameAnalyticsInit()
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                GameAnalytics.Initialize();
                LogDebug("GameAnalytics initialized.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AnalyticsService] GameAnalytics.Initialize failed: {ex.Message}");
            }
        }

        // --- IGameAnalyticsATTListener (iOS 14+ App Tracking Transparency callbacks) ---
        public void GameAnalyticsATTListenerNotDetermined() => CompleteGameAnalyticsInit();
        public void GameAnalyticsATTListenerRestricted() => CompleteGameAnalyticsInit();
        public void GameAnalyticsATTListenerDenied() => CompleteGameAnalyticsInit();
        public void GameAnalyticsATTListenerAuthorized() => CompleteGameAnalyticsInit();

        public void BindGameManager(GameManager gm = null)
        {
            GameManager target = gm != null ? gm : GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            if (target == null || target == _gameManager) return;

            UnbindGameManager();
            _gameManager = target;
            _gameManager.OnLevelLoaded += HandleLevelLoaded;
            _gameManager.OnWaterChanged += HandleWaterChanged;
            _gameManager.OnWaterChangeDenied += HandleWaterChangeDenied;
            _gameManager.OnLevelWon += HandleLevelWon;
            _gameManager.OnHintRequested += HandleHintRequested;
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null) return;
            _gameManager.OnLevelLoaded -= HandleLevelLoaded;
            _gameManager.OnWaterChanged -= HandleWaterChanged;
            _gameManager.OnWaterChangeDenied -= HandleWaterChangeDenied;
            _gameManager.OnLevelWon -= HandleLevelWon;
            _gameManager.OnHintRequested -= HandleHintRequested;
            _gameManager = null;
        }

        private void HandleLevelLoaded(LevelData data, WorldPaletteSO palette, int globalIndex)
        {
            if (data == null) return;

            _activeWorldKey = $"World_{data.worldIndex + 1:D2}";
            _activeLevelId = string.IsNullOrEmpty(data.levelId) ? $"lvl_{globalIndex + 1:D3}" : data.levelId;

            // Avoid counting the silent background level rendered behind the Main Menu as a Start event.
            if (_gameManager != null && !_gameManager.IsGameplayAllowed)
                return;

            if (!_initialized) return;

            // Re-loading the same in-progress level counts as a restart/fail before starting fresh.
            if (_levelInProgress && string.Equals(_lastStartedLevelId, _activeLevelId, StringComparison.Ordinal))
            {
                GameAnalytics.NewProgressionEvent(GAProgressionStatus.Fail, _activeWorldKey, _activeLevelId);
                GameAnalytics.NewDesignEvent($"Level:Restart:{_activeLevelId}");
            }

            _lastStartedLevelId = _activeLevelId;
            _levelInProgress = true;
            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Start, _activeWorldKey, _activeLevelId);
            LogDebug($"Progression Start: {_activeWorldKey} / {_activeLevelId}");
        }

        private void HandleLevelWon(int globalIndex, int totalActions, int parMoves)
        {
            if (!_initialized) return;

            _levelInProgress = false;
            int stars = SaveSystem.ComputeStars(totalActions, parMoves);
            var fields = new Dictionary<string, object>
            {
                { "stars", stars },
                { "par_moves", parMoves },
                { "global_index", globalIndex }
            };

            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, _activeWorldKey, _activeLevelId, totalActions, fields);
            GameAnalytics.NewDesignEvent($"Level:Stars:{_activeLevelId}", stars);
            LogDebug($"Progression Complete: {_activeWorldKey} / {_activeLevelId} (moves={totalActions}, par={parMoves}, stars={stars})");
        }

        private void HandleWaterChanged(int prevWater, int nextWater)
        {
            if (!_initialized || !trackWaterEvents) return;
            GameAnalytics.NewDesignEvent("Water:Changed", nextWater);
        }

        private void HandleWaterChangeDenied(WaterChangeFailureReason reason)
        {
            if (!_initialized || !trackWaterEvents) return;
            GameAnalytics.NewDesignEvent($"Water:Denied:{reason}");
        }

        private void HandleHintRequested()
        {
            if (!_initialized) return;
            GameAnalytics.NewDesignEvent($"Hint:Requested:{_activeLevelId}");
        }

        // --- AdMob & Error Hooks ---

        public void TrackAdEvent(
            GAAdAction action,
            GAAdType adType,
            string placement,
            GAAdError error = GAAdError.Undefined)
        {
            if (!_initialized) return;

            string safePlacement = string.IsNullOrEmpty(placement) ? "default" : placement;
            if (error != GAAdError.Undefined)
                GameAnalytics.NewAdEvent(action, adType, "admob", safePlacement, error);
            else
                GameAnalytics.NewAdEvent(action, adType, "admob", safePlacement);

            LogDebug($"AdEvent: {action} {adType} ({safePlacement}) err={error}");
        }

        public void TrackRewardEarned(string placement)
        {
            if (!_initialized) return;
            string safePlacement = string.IsNullOrEmpty(placement) ? "reward" : placement;
            GameAnalytics.NewDesignEvent($"Ad:Reward:{safePlacement}");
            LogDebug($"Reward earned: {safePlacement}");
        }

        public void TrackError(GAErrorSeverity severity, string message)
        {
            if (!_initialized || string.IsNullOrEmpty(message)) return;
            GameAnalytics.NewErrorEvent(severity, message);
        }

        private void LogDebug(string msg)
        {
#if UNITY_EDITOR
            if (debugLogInEditor)
                Debug.Log($"[AnalyticsService] {msg}");
#endif
        }
    }
}
