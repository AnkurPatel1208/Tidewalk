using GameAnalyticsSDK;
using UnityEngine;

namespace Tidewalk.Integrations
{
    /// <summary>
    /// Ensures AnalyticsService, AdMobService, and GameAnalytics exist at runtime automatically
    /// even if not yet placed in Game.unity. If a pre-configured TidewalkServices GameObject is
    /// already present in the scene, this bootstrapper leaves it untouched so Inspector IDs win.
    /// </summary>
    public static class TidewalkServicesBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureServicesExist()
        {
            if (Object.FindAnyObjectByType<AnalyticsService>() != null &&
                Object.FindAnyObjectByType<AdMobService>() != null)
            {
                return;
            }

            var root = GameObject.Find("TidewalkServices");
            if (root == null)
            {
                root = new GameObject("TidewalkServices");
                Object.DontDestroyOnLoad(root);
            }

            if (Object.FindAnyObjectByType<GameAnalytics>() == null)
                root.AddComponent<GameAnalytics>();

            if (Object.FindAnyObjectByType<AnalyticsService>() == null)
                root.AddComponent<AnalyticsService>();

            if (Object.FindAnyObjectByType<AdMobService>() == null)
                root.AddComponent<AdMobService>();
        }
    }
}
