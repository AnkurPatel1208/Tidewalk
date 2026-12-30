using GameAnalyticsSDK;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tidewalk.Integrations.Editor
{
    /// <summary>
    /// Editor convenience utilities for adding a configurable TidewalkServices object to Game.unity
    /// and enabling GameAnalytics' AdMob ILRD scripting define symbol on Android & iOS.
    /// </summary>
    public static class TidewalkServicesSetup
    {
        private const string IlrdDefine = "gameanalytics_admob_enabled";

        [MenuItem("Tidewalk/Services/Add TidewalkServices to Active Scene")]
        public static void AddServicesToActiveScene()
        {
            GameObject existing = GameObject.Find("TidewalkServices");
            if (existing == null)
            {
                existing = new GameObject("TidewalkServices");
                Undo.RegisterCreatedObjectUndo(existing, "Create TidewalkServices");
            }

            if (existing.GetComponent<GameAnalytics>() == null && Object.FindAnyObjectByType<GameAnalytics>() == null)
                existing.AddComponent<GameAnalytics>();

            if (existing.GetComponent<AnalyticsService>() == null)
                existing.AddComponent<AnalyticsService>();

            if (existing.GetComponent<AdMobService>() == null)
                existing.AddComponent<AdMobService>();

            EditorSceneManager.MarkSceneDirty(existing.scene);
            Selection.activeGameObject = existing;
            Debug.Log("[Tidewalk] TidewalkServices ready in active scene. Assign production AdMob Unit IDs on AdMobService and uncheck 'Use Test Ads' before release.");
        }

        [MenuItem("Tidewalk/Services/Enable GameAnalytics AdMob ILRD Define")]
        public static void EnableIlrdDefine()
        {
            AddDefineForTarget(NamedBuildTarget.Android, IlrdDefine);
            AddDefineForTarget(NamedBuildTarget.iOS, IlrdDefine);
            Debug.Log($"[Tidewalk] Enabled '{IlrdDefine}' scripting define for Android & iOS (ILRD AdMob revenue reporting active on device builds).");
        }

        private static void AddDefineForTarget(NamedBuildTarget target, string define)
        {
            string current = PlayerSettings.GetScriptingDefineSymbols(target);
            if (string.IsNullOrEmpty(current))
            {
                PlayerSettings.SetScriptingDefineSymbols(target, define);
                return;
            }

            string[] parts = current.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Trim() == define)
                    return;
            }

            PlayerSettings.SetScriptingDefineSymbols(target, current + ";" + define);
        }
    }
}
