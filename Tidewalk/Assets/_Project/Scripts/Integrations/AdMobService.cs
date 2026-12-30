using System;
using System.Collections.Generic;
using System.Threading;
using GameAnalyticsSDK;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using Tidewalk.Core;
using Tidewalk.Runtime;
using UnityEngine;

namespace Tidewalk.Integrations
{
    /// <summary>
    /// Complete Google Mobile Ads (v11.7.0) manager with:
    /// - UMP consent check before requesting ads
    /// - Main-thread MobileAds.Initialize() & MobileAdsEventExecutor marshaling (Next-Gen Android SDK safe)
    /// - Official Google test ad unit IDs automatically used in Editor or when Use Test Ads is checked
    /// - Adaptive Banner (opt-in, off by default to preserve calm HUD), Interstitial (gentle pacing after tutorials), and Rewarded ads
    /// - Audio & gameplay input pause/resume around fullscreen ads
    /// - Exponential backoff retry on failed loads
    /// - Full GameAnalytics ad event + ILRD revenue hook (#if gameanalytics_admob_enabled)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AdMobService : MonoBehaviour
    {
        public static AdMobService Instance { get; private set; }

        // Official Google Mobile Ads sample test ad unit IDs.
        private const string TestAndroidBannerId = "ca-app-pub-3940256099942544/9214589741";
        private const string TestAndroidInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        private const string TestAndroidRewardedId = "ca-app-pub-3940256099942544/5224354917";

        private const string TestIosBannerId = "ca-app-pub-3940256099942544/2435281174";
        private const string TestIosInterstitialId = "ca-app-pub-3940256099942544/4411468910";
        private const string TestIosRewardedId = "ca-app-pub-3940256099942544/1712485313";

        [Header("Mode & Consent")]
#pragma warning disable 0414 // Used on Android/iOS device builds (Editor always uses test ads).
        [SerializeField] private bool useTestAds = true;
#pragma warning restore 0414
        [SerializeField] private bool requestUmpConsent = true;
        [SerializeField] private bool initializeOnStart = true;

        [Header("Formats Enabled")]
        [Tooltip("Keep false by default to preserve Tidewalk's calm minimal HUD.")]
        [SerializeField] private bool enableBanner = false;
        [SerializeField] private bool enableInterstitial = true;
        [SerializeField] private bool enableRewarded = true;
        [SerializeField] private bool gateHintsWithRewardedAd = true;

        [Header("Production Ad Unit IDs — Android")]
        [SerializeField] private string androidBannerAdUnitId = "";
        [SerializeField] private string androidInterstitialAdUnitId = "";
        [SerializeField] private string androidRewardedAdUnitId = "";

        [Header("Production Ad Unit IDs — iOS")]
#pragma warning disable 0414 // Used on iOS device builds.
        [SerializeField] private string iosBannerAdUnitId = "";
        [SerializeField] private string iosInterstitialAdUnitId = "";
        [SerializeField] private string iosRewardedAdUnitId = "";
#pragma warning restore 0414

        [Header("Interstitial Pacing (Calm UX)")]
        [Tooltip("No interstitials are shown before this 0-based level index (10 = after Tutorials 1-10).")]
        [SerializeField] private int minGlobalLevelForInterstitial = 10;
        [SerializeField] private int levelsBetweenInterstitials = 3;
        [SerializeField] private float minSecondsBetweenInterstitials = 90f;

        private BannerView _bannerView;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;

        private bool _isInitializing;
        private bool _isInitialized;
        private bool _isFullscreenAdShowing;
        private bool _previousAudioPause;
        private bool _previousGamePause;

        private int _interstitialRetryAttempt;
        private int _rewardedRetryAttempt;
        private bool _interstitialRetryPending;
        private bool _rewardedRetryPending;
        private float _interstitialRetryAt;
        private float _rewardedRetryAt;

        private int _winsSinceInterstitial;
        private int _lastWonGlobalIndex = -1;
        private float _lastInterstitialShowTime = -999f;
        private string _activeInterstitialPlacement = "between_levels";
        private string _activeRewardedPlacement = "reward_hint";

        private GameManager _gameManager;
        private int _mainThreadId;
        private readonly object _queueLock = new object();
        private readonly Queue<Action> _mainThreadQueue = new Queue<Action>();

        public bool IsInitialized => _isInitialized;
        public bool IsInterstitialReady => _interstitialAd != null && _interstitialAd.CanShowAd();
        public bool IsRewardedReady => _rewardedAd != null && _rewardedAd.CanShowAd();
        public bool IsFullscreenAdShowing => _isFullscreenAdShowing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            BindGameManager();
            if (initializeOnStart)
                StartConsentAndInitialize();
        }

        private void OnEnable()
        {
            BindGameManager();
            if (gateHintsWithRewardedAd)
                UIManager.HintAdHandler = HandleHintAdRequest;
        }

        private void OnDisable()
        {
            UnbindGameManager();
            if (UIManager.HintAdHandler == HandleHintAdRequest)
                UIManager.HintAdHandler = null;
        }

        private void Update()
        {
            DrainMainThreadQueue();

            if (!_isInitialized) return;

            float now = Time.realtimeSinceStartup;
            if (_interstitialRetryPending && now >= _interstitialRetryAt)
            {
                _interstitialRetryPending = false;
                LoadInterstitial();
            }

            if (_rewardedRetryPending && now >= _rewardedRetryAt)
            {
                _rewardedRetryPending = false;
                LoadRewarded();
            }
        }

        private void OnDestroy()
        {
            UnbindGameManager();
            DestroyBanner();
            DestroyInterstitial();
            DestroyRewarded();
            if (Instance == this)
                Instance = null;
        }

        public void BindGameManager(GameManager gm = null)
        {
            GameManager target = gm != null ? gm : GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            if (target == null || target == _gameManager) return;

            UnbindGameManager();
            _gameManager = target;
            _gameManager.OnLevelWon += HandleLevelWon;
            _gameManager.OnLevelLoaded += HandleLevelLoaded;
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null) return;
            _gameManager.OnLevelWon -= HandleLevelWon;
            _gameManager.OnLevelLoaded -= HandleLevelLoaded;
            _gameManager = null;
        }

        public void StartConsentAndInitialize()
        {
            if (_isInitialized || _isInitializing) return;
            _isInitializing = true;

            if (!requestUmpConsent)
            {
                InitializeMobileAdsOnMainThread();
                return;
            }

            try
            {
                var request = new ConsentRequestParameters();
                ConsentInformation.Update(request, updateError =>
                {
                    RunOnMainThread(() =>
                    {
                        if (updateError != null)
                        {
                            Debug.LogWarning($"[AdMobService] UMP consent update failed: {updateError.Message}");
                            InitializeMobileAdsOnMainThread();
                            return;
                        }

                        ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                        {
                            RunOnMainThread(() =>
                            {
                                if (formError != null)
                                    Debug.LogWarning($"[AdMobService] UMP consent form error: {formError.Message}");

                                InitializeMobileAdsOnMainThread();
                            });
                        });
                    });
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobService] UMP exception, proceeding to MobileAds init: {ex.Message}");
                InitializeMobileAdsOnMainThread();
            }
        }

        private void InitializeMobileAdsOnMainThread()
        {
            if (_isInitialized) return;

            // GMA Next-Gen Android SDK requires MobileAds.Initialize() on Unity's main thread.
            RunOnMainThread(() =>
            {
                if (_isInitialized) return;

                try
                {
                    MobileAds.Initialize(_ =>
                    {
                        RunOnMainThread(() =>
                        {
                            _isInitializing = false;
                            _isInitialized = true;

                            bool canRequest = !requestUmpConsent || ConsentInformation.CanRequestAds();
                            if (!canRequest)
                            {
                                Debug.Log("[AdMobService] MobileAds initialized; waiting for user consent before loading ads.");
                                return;
                            }

                            if (enableBanner)
                                LoadAndShowBanner();
                            if (enableInterstitial)
                                LoadInterstitial();
                            if (enableRewarded)
                                LoadRewarded();
                        });
                    });
                }
                catch (Exception ex)
                {
                    _isInitializing = false;
                    Debug.LogWarning($"[AdMobService] MobileAds.Initialize failed: {ex.Message}");
                    AnalyticsService.Instance?.TrackError(GAErrorSeverity.Warning, $"AdMob init failed: {ex.Message}");
                }
            });
        }

        // --- Banner ---

        public void LoadAndShowBanner()
        {
            if (!_isInitialized) return;

            DestroyBanner();
            string unitId = GetBannerAdUnitId();
            if (string.IsNullOrEmpty(unitId)) return;

            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _bannerView = new BannerView(unitId, adaptiveSize, AdPosition.Bottom);

            _bannerView.OnBannerAdLoaded += () =>
            {
                RunOnMainThread(() =>
                {
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Loaded, GAAdType.Banner, "bottom_banner");
                });
            };
            _bannerView.OnBannerAdLoadFailed += err =>
            {
                RunOnMainThread(() =>
                {
                    Debug.LogWarning($"[AdMobService] Banner load failed: {err?.GetMessage()}");
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.FailedShow, GAAdType.Banner, "bottom_banner", MapAdError(err));
                });
            };
            _bannerView.OnAdClicked += () =>
            {
                RunOnMainThread(() =>
                {
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Clicked, GAAdType.Banner, "bottom_banner");
                });
            };

#if gameanalytics_admob_enabled
            GameAnalyticsILRD.SubscribeAdMobImpressions(unitId, _bannerView);
#endif

            AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Request, GAAdType.Banner, "bottom_banner");
            _bannerView.LoadAd(new AdRequest());
        }

        public void ShowBanner()
        {
            if (_bannerView != null) _bannerView.Show();
            else if (_isInitialized) LoadAndShowBanner();
        }

        public void HideBanner()
        {
            _bannerView?.Hide();
        }

        private void DestroyBanner()
        {
            if (_bannerView != null)
            {
                _bannerView.Destroy();
                _bannerView = null;
            }
        }

        // --- Interstitial ---

        public void LoadInterstitial()
        {
            if (!_isInitialized || !enableInterstitial) return;

            DestroyInterstitial();
            string unitId = GetInterstitialAdUnitId();
            if (string.IsNullOrEmpty(unitId)) return;

            AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Request, GAAdType.Interstitial, _activeInterstitialPlacement);

            InterstitialAd.Load(unitId, new AdRequest(), (ad, loadError) =>
            {
                RunOnMainThread(() =>
                {
                    if (loadError != null || ad == null)
                    {
                        Debug.LogWarning($"[AdMobService] Interstitial load failed: {loadError?.GetMessage()}");
                        AnalyticsService.Instance?.TrackAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, _activeInterstitialPlacement, MapAdError(loadError));
                        ScheduleInterstitialRetry();
                        return;
                    }

                    _interstitialRetryAttempt = 0;
                    _interstitialAd = ad;
                    RegisterInterstitialCallbacks(ad, unitId);
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Loaded, GAAdType.Interstitial, _activeInterstitialPlacement);
                });
            });
        }

        private void RegisterInterstitialCallbacks(InterstitialAd ad, string unitId)
        {
            ad.OnAdFullScreenContentOpened += () =>
            {
                RunOnMainThread(() =>
                {
                    EnterFullscreenAdPause();
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Show, GAAdType.Interstitial, _activeInterstitialPlacement);
                });
            };
            ad.OnAdClicked += () =>
            {
                RunOnMainThread(() =>
                {
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Clicked, GAAdType.Interstitial, _activeInterstitialPlacement);
                });
            };
            ad.OnAdFullScreenContentClosed += () =>
            {
                RunOnMainThread(() =>
                {
                    ExitFullscreenAdPause();
                    LoadInterstitial();
                });
            };
            ad.OnAdFullScreenContentFailed += err =>
            {
                RunOnMainThread(() =>
                {
                    ExitFullscreenAdPause();
                    Debug.LogWarning($"[AdMobService] Interstitial failed to show: {err?.GetMessage()}");
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, _activeInterstitialPlacement, MapAdError(err));
                    LoadInterstitial();
                });
            };

#if gameanalytics_admob_enabled
            GameAnalyticsILRD.SubscribeAdMobImpressions(unitId, ad);
#endif
        }

        public bool TryShowInterstitial(string placement = "between_levels")
        {
            if (!_isInitialized || !enableInterstitial || _isFullscreenAdShowing)
                return false;

            if (!IsInterstitialReady)
            {
                LoadInterstitial();
                return false;
            }

            float elapsed = Time.realtimeSinceStartup - _lastInterstitialShowTime;
            if (elapsed < minSecondsBetweenInterstitials)
                return false;

            _activeInterstitialPlacement = string.IsNullOrEmpty(placement) ? "between_levels" : placement;
            _lastInterstitialShowTime = Time.realtimeSinceStartup;
            _winsSinceInterstitial = 0;

            InterstitialAd ad = _interstitialAd;
            _interstitialAd = null;
            ad.OnAdFullScreenContentClosed += () => RunOnMainThread(() => ad.Destroy());
            ad.OnAdFullScreenContentFailed += _ => RunOnMainThread(() => ad.Destroy());
            ad.Show();
            return true;
        }

        private void ScheduleInterstitialRetry()
        {
            _interstitialRetryAttempt = Mathf.Min(_interstitialRetryAttempt + 1, 5);
            float delay = Mathf.Min(5f * Mathf.Pow(2f, _interstitialRetryAttempt - 1), 60f);
            _interstitialRetryAt = Time.realtimeSinceStartup + delay;
            _interstitialRetryPending = true;
        }

        private void DestroyInterstitial()
        {
            if (_interstitialAd != null)
            {
                _interstitialAd.Destroy();
                _interstitialAd = null;
            }
        }

        // --- Rewarded ---

        public void LoadRewarded()
        {
            if (!_isInitialized || !enableRewarded) return;

            DestroyRewarded();
            string unitId = GetRewardedAdUnitId();
            if (string.IsNullOrEmpty(unitId)) return;

            AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Request, GAAdType.RewardedVideo, _activeRewardedPlacement);

            RewardedAd.Load(unitId, new AdRequest(), (ad, loadError) =>
            {
                RunOnMainThread(() =>
                {
                    if (loadError != null || ad == null)
                    {
                        Debug.LogWarning($"[AdMobService] Rewarded load failed: {loadError?.GetMessage()}");
                        AnalyticsService.Instance?.TrackAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, _activeRewardedPlacement, MapAdError(loadError));
                        ScheduleRewardedRetry();
                        return;
                    }

                    _rewardedRetryAttempt = 0;
                    _rewardedAd = ad;
                    RegisterRewardedCallbacks(ad, unitId);
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Loaded, GAAdType.RewardedVideo, _activeRewardedPlacement);
                });
            });
        }

        private void RegisterRewardedCallbacks(RewardedAd ad, string unitId)
        {
            ad.OnAdFullScreenContentOpened += () =>
            {
                RunOnMainThread(() =>
                {
                    EnterFullscreenAdPause();
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Show, GAAdType.RewardedVideo, _activeRewardedPlacement);
                });
            };
            ad.OnAdClicked += () =>
            {
                RunOnMainThread(() =>
                {
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.Clicked, GAAdType.RewardedVideo, _activeRewardedPlacement);
                });
            };

#if gameanalytics_admob_enabled
            GameAnalyticsILRD.SubscribeAdMobImpressions(unitId, ad);
#endif
        }

        /// <summary>
        /// Shows a rewarded video ad if loaded and invokes onRewardEarned strictly on Unity's main thread.
        /// onClosed receives true if the user earned the reward, false otherwise.
        /// </summary>
        public bool ShowRewardedAd(string placement, Action onRewardEarned, Action<bool> onClosed = null)
        {
            if (!_isInitialized || !enableRewarded || _isFullscreenAdShowing || !IsRewardedReady)
            {
                if (!IsRewardedReady) LoadRewarded();
                onClosed?.Invoke(false);
                return false;
            }

            _activeRewardedPlacement = string.IsNullOrEmpty(placement) ? "reward_hint" : placement;
            bool earned = false;
            RewardedAd ad = _rewardedAd;
            _rewardedAd = null;

            ad.OnAdFullScreenContentClosed += () =>
            {
                RunOnMainThread(() =>
                {
                    ad.Destroy();
                    ExitFullscreenAdPause();
                    onClosed?.Invoke(earned);
                    LoadRewarded();
                });
            };
            ad.OnAdFullScreenContentFailed += err =>
            {
                RunOnMainThread(() =>
                {
                    ad.Destroy();
                    ExitFullscreenAdPause();
                    Debug.LogWarning($"[AdMobService] Rewarded failed to show: {err?.GetMessage()}");
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, _activeRewardedPlacement, MapAdError(err));
                    onClosed?.Invoke(false);
                    LoadRewarded();
                });
            };

            ad.Show(_ =>
            {
                RunOnMainThread(() =>
                {
                    earned = true;
                    AnalyticsService.Instance?.TrackAdEvent(GAAdAction.RewardReceived, GAAdType.RewardedVideo, _activeRewardedPlacement);
                    AnalyticsService.Instance?.TrackRewardEarned(_activeRewardedPlacement);
                    onRewardEarned?.Invoke();
                });
            });

            return true;
        }

        private void ScheduleRewardedRetry()
        {
            _rewardedRetryAttempt = Mathf.Min(_rewardedRetryAttempt + 1, 5);
            float delay = Mathf.Min(5f * Mathf.Pow(2f, _rewardedRetryAttempt - 1), 60f);
            _rewardedRetryAt = Time.realtimeSinceStartup + delay;
            _rewardedRetryPending = true;
        }

        private void DestroyRewarded()
        {
            if (_rewardedAd != null)
            {
                _rewardedAd.Destroy();
                _rewardedAd = null;
            }
        }

        // --- Hint Rewarded Ad Gate ---

        private void HandleHintAdRequest(Action grantHint)
        {
            if (grantHint == null || _isFullscreenAdShowing)
                return;

            if (!enableRewarded)
            {
                grantHint();
                return;
            }

            if (!IsRewardedReady)
            {
                LoadRewarded();
                _gameManager?.ShowToast("Ad loading, please try again", 1.8f);
                return;
            }

            // Grant the hint strictly after the fullscreen ad closes (immune to OnUserEarnedReward
            // arriving just before or just after OnAdFullScreenContentClosed on iOS/Android).
            bool rewardEarned = false;
            bool adClosed = false;
            bool hintGranted = false;

            ShowRewardedAd(
                placement: "reward_hint",
                onRewardEarned: () =>
                {
                    rewardEarned = true;
                    if (adClosed && !hintGranted)
                    {
                        hintGranted = true;
                        grantHint();
                    }
                },
                onClosed: earned =>
                {
                    adClosed = true;
                    if (earned || rewardEarned)
                    {
                        if (!hintGranted)
                        {
                            hintGranted = true;
                            grantHint();
                        }
                    }
                    else
                    {
                        _gameManager?.ShowToast("Watch the full ad to unlock a hint", 1.8f);
                    }
                });
        }

        // --- Gameplay Lifecycle Hooks (Calm Pacing) ---

        private void HandleLevelWon(int globalIndex, int actions, int parMoves)
        {
            _lastWonGlobalIndex = globalIndex;
            if (globalIndex >= minGlobalLevelForInterstitial)
                _winsSinceInterstitial++;
        }

        private void HandleLevelLoaded(LevelData data, WorldPaletteSO palette, int globalIndex)
        {
            // Trigger interstitial only on clean forward/transition loads after Win — never behind Main Menu.
            if (_gameManager == null || !_gameManager.IsGameplayAllowed)
                return;

            if (_lastWonGlobalIndex >= minGlobalLevelForInterstitial
                && globalIndex != _lastWonGlobalIndex
                && _winsSinceInterstitial >= levelsBetweenInterstitials)
            {
                _lastWonGlobalIndex = -1;
                TryShowInterstitial("between_levels");
            }
        }

        private void EnterFullscreenAdPause()
        {
            if (_isFullscreenAdShowing) return;
            _isFullscreenAdShowing = true;
            _previousAudioPause = AudioListener.pause;
            AudioListener.pause = true;

            if (_gameManager != null)
            {
                _previousGamePause = _gameManager.IsPaused;
                _gameManager.SetPaused(true);
            }
        }

        private void ExitFullscreenAdPause()
        {
            if (!_isFullscreenAdShowing) return;
            _isFullscreenAdShowing = false;
            AudioListener.pause = _previousAudioPause;

            if (_gameManager != null)
                _gameManager.SetPaused(_previousGamePause);
        }

        // --- Ad Unit Resolution ---

        private bool ShouldUseTestIds()
        {
#if UNITY_EDITOR
            return true;
#else
            return useTestAds;
#endif
        }

        private string GetBannerAdUnitId()
        {
#if UNITY_IOS
            return ShouldUseTestIds() || string.IsNullOrEmpty(iosBannerAdUnitId) ? TestIosBannerId : iosBannerAdUnitId;
#else
            return ShouldUseTestIds() || string.IsNullOrEmpty(androidBannerAdUnitId) ? TestAndroidBannerId : androidBannerAdUnitId;
#endif
        }

        private string GetInterstitialAdUnitId()
        {
#if UNITY_IOS
            return ShouldUseTestIds() || string.IsNullOrEmpty(iosInterstitialAdUnitId) ? TestIosInterstitialId : iosInterstitialAdUnitId;
#else
            return ShouldUseTestIds() || string.IsNullOrEmpty(androidInterstitialAdUnitId) ? TestAndroidInterstitialId : androidInterstitialAdUnitId;
#endif
        }

        private string GetRewardedAdUnitId()
        {
#if UNITY_IOS
            return ShouldUseTestIds() || string.IsNullOrEmpty(iosRewardedAdUnitId) ? TestIosRewardedId : iosRewardedAdUnitId;
#else
            return ShouldUseTestIds() || string.IsNullOrEmpty(androidRewardedAdUnitId) ? TestAndroidRewardedId : androidRewardedAdUnitId;
#endif
        }

        private void RunOnMainThread(Action action)
        {
            if (action == null) return;
            if (Thread.CurrentThread.ManagedThreadId == _mainThreadId)
            {
                action();
                return;
            }
            lock (_queueLock)
            {
                _mainThreadQueue.Enqueue(action);
            }
        }

        private void DrainMainThreadQueue()
        {
            while (true)
            {
                Action next = null;
                lock (_queueLock)
                {
                    if (_mainThreadQueue.Count == 0)
                        break;
                    next = _mainThreadQueue.Dequeue();
                }
                next?.Invoke();
            }
        }

        private static GAAdError MapAdError(AdError err)
        {
            if (err == null) return GAAdError.Unknown;
            // GMA standard error codes: 0=Internal, 1=InvalidRequest, 2=Network/Offline, 3=NoFill.
            switch (err.GetCode())
            {
                case 0: return GAAdError.InternalError;
                case 1: return GAAdError.InvalidRequest;
                case 2: return GAAdError.Offline;
                case 3: return GAAdError.NoFill;
                default: return GAAdError.Unknown;
            }
        }
    }
}
