using System.IO;
using System.Text;
using Tidewalk.Runtime;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Final Phase 7 polish tooling:
    /// - Applies iOS/Android portrait mobile build settings (IL2CPP, ARM64, 60fps URP balance)
    /// - Generates a crisp 1024x1024 minimalist Monument-Valley-style App Icon & assigns it
    /// - Runs a live scene performance & allocation readiness audit
    /// </summary>
    public static class TidewalkMobilePolish
    {
        public const string AppIconPath = "Assets/_Project/Art/Textures/Tidewalk_AppIcon_1024.png";
        private const string MobileRpAssetPath = "Assets/Settings/Mobile_RPAsset.asset";

        [MenuItem("Tidewalk/Apply Mobile Build Settings & Generate App Icon")]
        public static void ApplyAllMobileSettings()
        {
            // 1. Generate and assign 1024x1024 minimalist App Icon
            Texture2D icon = GenerateAppIcon(AppIconPath, 1024);

            // 2. Identity & Portrait-first orientation
            PlayerSettings.companyName = "Tidewalk Studio";
            PlayerSettings.productName = "Tidewalk";
            PlayerSettings.bundleVersion = "1.0.0";

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // 3. Linear color space (URP) + application identifiers
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tidewalk.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.tidewalk.game");

            // 4. Android: IL2CPP + ARM64 + Multithreaded Rendering
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.MTRendering = true;

            // 5. iOS: IL2CPP + ARM64 + iOS 15.0+
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.iOS.requiresFullScreen = true;

            // 6. Assign App Icon to Default, iOS, and Android icon groups
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                int[] iosSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.iOS, IconKind.Application);
                if (iosSizes != null && iosSizes.Length > 0)
                {
                    var iosIcons = new Texture2D[iosSizes.Length];
                    for (int i = 0; i < iosIcons.Length; i++) iosIcons[i] = icon;
                    PlayerSettings.SetIcons(NamedBuildTarget.iOS, iosIcons, IconKind.Application);
                }

                int[] androidSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
                if (androidSizes != null && androidSizes.Length > 0)
                {
                    var androidIcons = new Texture2D[androidSizes.Length];
                    for (int i = 0; i < androidIcons.Length; i++) androidIcons[i] = icon;
                    PlayerSettings.SetIcons(NamedBuildTarget.Android, androidIcons, IconKind.Application);
                }
            }

            // 7. Mobile URP balanced quality for locked 60fps on mid-range phones
            var mobileRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpAssetPath);
            if (mobileRp != null)
            {
                mobileRp.renderScale = 0.85f;
                mobileRp.shadowCascadeCount = 1;
                mobileRp.mainLightShadowmapResolution = 1024;
                mobileRp.useSRPBatcher = true;
                mobileRp.supportsCameraDepthTexture = true;
                mobileRp.supportsHDR = true;
                EditorUtility.SetDirty(mobileRp);
            }

            // Set Game.unity as sole active build scene 0
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/Game.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Applied iOS/Android portrait mobile build settings, URP 60fps balance, and generated 1024x1024 App Icon.");
        }

        [MenuItem("Tidewalk/Run Performance Profile Audit")]
        public static string RunPerformanceAudit()
        {
            var sb = new StringBuilder();
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var particles = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var audioSources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            int maxParticleBudget = 0;
            foreach (var ps in particles)
                maxParticleBudget += ps.main.maxParticles;

            var mobileRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpAssetPath);

            sb.AppendLine("=== Tidewalk Performance Audit ===");
            sb.AppendLine($"Total GameObjects: {allObjects.Length}");
            sb.AppendLine($"Active Renderers: {renderers.Length}");
            sb.AppendLine($"Active ParticleSystems: {particles.Length} (Total MaxParticles Budget: {maxParticleBudget})");
            sb.AppendLine($"Active Lights: {lights.Length}");
            sb.AppendLine($"Active Cameras: {cameras.Length}");
            sb.AppendLine($"AudioSources: {audioSources.Length}");
            sb.AppendLine($"Target Frame Rate: {Application.targetFrameRate}");
            sb.AppendLine($"SRP Batcher (Mobile): {(mobileRp != null && mobileRp.useSRPBatcher)}");
            sb.AppendLine($"Render Scale (Mobile): {(mobileRp != null ? mobileRp.renderScale : -1f)}");
            sb.AppendLine($"Depth Texture (Mobile): {(mobileRp != null && mobileRp.supportsCameraDepthTexture)}");
            sb.AppendLine($"Shadow Cascades (Mobile): {(mobileRp != null ? mobileRp.shadowCascadeCount : -1)}");
            sb.AppendLine($"HDR Bloom (Mobile): {(mobileRp != null && mobileRp.supportsHDR)}");
            sb.AppendLine($"Color Space: {PlayerSettings.colorSpace}");
            sb.AppendLine($"Orientation: {PlayerSettings.defaultInterfaceOrientation}");

            string report = sb.ToString();
            Debug.Log(report);
            return report;
        }

        private static Texture2D GenerateAppIcon(string path, int size)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];

            Color skyTop = new Color(0.32f, 0.28f, 0.54f);
            Color skyMid = new Color(0.88f, 0.68f, 0.78f);
            Color waterTop = new Color(0.30f, 0.74f, 0.75f);
            Color waterBot = new Color(0.11f, 0.28f, 0.44f);
            Color stoneLit = new Color(0.95f, 0.91f, 0.94f);
            Color stoneShadow = new Color(0.68f, 0.61f, 0.78f);
            Color portalGlow = new Color(1.00f, 0.90f, 0.60f);
            Color portalCore = new Color(1.00f, 0.97f, 0.85f);
            Color raftWood = new Color(0.83f, 0.60f, 0.40f);

            const float horizon = 0.36f;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float cx = u - 0.5f;

                    Color col;
                    if (v >= horizon)
                    {
                        float t = Mathf.Clamp01((v - horizon) / (1f - horizon));
                        col = Color.Lerp(skyMid, skyTop, Mathf.Pow(t, 0.82f));
                        // Soft sun halo behind the temple arch
                        float sunDist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.60f));
                        float halo = Mathf.Exp(-sunDist * sunDist * 14f) * 0.45f;
                        col = Color.Lerp(col, portalCore, halo);
                    }
                    else
                    {
                        float t = Mathf.Clamp01(v / horizon);
                        col = Color.Lerp(waterBot, waterTop, Mathf.Pow(t, 0.75f));

                        // Soft reflected golden arch shimmer on water
                        float refWidth = 0.14f + (horizon - v) * 0.18f;
                        float shimmer = Mathf.Exp(-(cx * cx) / (refWidth * refWidth * 0.25f));
                        float wave = 0.65f + 0.35f * Mathf.Sin(v * 95f + Mathf.Sin(u * 25f) * 0.6f);
                        col = Color.Lerp(col, portalGlow, shimmer * wave * 0.55f * Mathf.Clamp01(t * 1.15f));

                        // Crisp horizontal ripple bands
                        float r1 = 1f - Mathf.Clamp01(Mathf.Abs(v - 0.29f) / 0.008f);
                        float r2 = 1f - Mathf.Clamp01(Mathf.Abs(v - 0.20f) / 0.006f);
                        float rMask1 = Mathf.Clamp01(1f - Mathf.Abs(cx) / 0.34f);
                        float rMask2 = Mathf.Clamp01(1f - Mathf.Abs(cx) / 0.24f);
                        col = Color.Lerp(col, Color.white, (r1 * rMask1 * 0.55f) + (r2 * rMask2 * 0.35f));
                    }

                    // --- Monumental Stone Plinth & Temple Arch ---
                    // Base plinth
                    if (v >= 0.33f && v <= 0.41f && Mathf.Abs(cx) <= 0.25f)
                        col = cx < 0f ? stoneLit : stoneShadow;

                    // Floating honey-cedar raft strip gently beside the plinth
                    if (v >= 0.332f && v <= 0.368f && u >= 0.115f && u <= 0.245f)
                        col = raftWood;

                    // Arch pillars (left & right)
                    if (v >= 0.41f && v <= 0.70f && Mathf.Abs(cx) >= 0.085f && Mathf.Abs(cx) <= 0.175f)
                        col = cx < 0f ? stoneLit : stoneShadow;

                    // Glowing golden inner portal + arched crown
                    float portalDist = Mathf.Sqrt((cx / 0.085f) * (cx / 0.085f) + (Mathf.Max(0f, v - 0.60f) / 0.085f) * (Mathf.Max(0f, v - 0.60f) / 0.085f));
                    if (v >= 0.41f && v <= 0.685f && Mathf.Abs(cx) < 0.085f && portalDist <= 1.0f)
                    {
                        float glowT = Mathf.Clamp01((v - 0.41f) / 0.27f);
                        col = Color.Lerp(portalGlow, portalCore, glowT * 0.65f + (1f - Mathf.Abs(cx) / 0.085f) * 0.35f);
                    }

                    // Stepped arch lintel crown (clean centered split matching pillars & spire)
                    if (v >= 0.685f && v <= 0.745f && Mathf.Abs(cx) <= 0.21f)
                        col = cx < 0f ? stoneLit : stoneShadow;
                    if (v >= 0.745f && v <= 0.79f && Mathf.Abs(cx) <= 0.14f)
                        col = cx < 0f ? stoneLit : stoneShadow;

                    // Crown diamond finial spire
                    float spireHalf = Mathf.Lerp(0.055f, 0f, (v - 0.79f) / 0.095f);
                    if (v >= 0.79f && v <= 0.885f && Mathf.Abs(cx) <= spireHalf)
                        col = cx < 0f ? stoneLit : stoneShadow;

                    // Crisp white foam line strictly along the bottom waterline of plinth & raft
                    if (Mathf.Abs(v - 0.328f) < 0.006f && u >= 0.10f && u <= 0.77f)
                    {
                        float edge = Mathf.Clamp01(1f - Mathf.Abs(u - 0.435f) / 0.34f);
                        col = Color.Lerp(col, Color.white, 0.82f * edge);
                    }

                    px[y * size + x] = col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.alphaSource = TextureImporterAlphaSource.None; // iOS App Store forbids alpha on app icon!
                imp.mipmapEnabled = false;
                imp.maxTextureSize = 1024;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
