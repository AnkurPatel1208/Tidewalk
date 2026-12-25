using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Lightweight cross-platform haptics manager for calm tactile feedback
    /// (water gauge step tick, gentle flood bump, soft goal chime pulse).
    /// Respects player toggle saved in Settings (wired to SaveSystem in Phase 6).
    /// </summary>
    public class HapticsManager : MonoBehaviour
    {
        public static HapticsManager Instance { get; private set; }

        [SerializeField] private bool hapticsEnabled = true;

        public bool HapticsEnabled
        {
            get => hapticsEnabled;
            set => hapticsEnabled = value;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void PlayWaterTick()
        {
            if (!hapticsEnabled) return;
#if UNITY_IOS || UNITY_ANDROID
            // Gentle native tick on mobile (safe cross-platform baseline without external plugins).
            Handheld.Vibrate();
#endif
        }

        public void PlayFloodWarning()
        {
            if (!hapticsEnabled) return;
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }

        public void PlayGoalSuccess()
        {
            if (!hapticsEnabled) return;
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }
    }
}
