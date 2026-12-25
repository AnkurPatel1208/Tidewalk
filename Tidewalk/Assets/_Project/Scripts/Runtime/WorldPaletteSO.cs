using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Complete pastel dusk palette driving skybox, fog, directional lighting, stone/pillar/raft
    /// materials, water shader colors, goal glow, and URP post-processing per world.
    /// </summary>
    [CreateAssetMenu(fileName = "Palette_DuskLilac", menuName = "Tidewalk/World Palette", order = 20)]
    public class WorldPaletteSO : ScriptableObject
    {
        public string paletteId = "dusk_lilac";
        public string displayName = "Dusk Lilac";
        public bool isDuskFireflyWorld = true;

        [Header("Skybox & Fog")]
        public Color skyTop = new Color(0.35f, 0.31f, 0.56f);
        public Color skyHorizon = new Color(0.92f, 0.72f, 0.79f);
        public Color skyBottom = new Color(0.25f, 0.31f, 0.48f);
        public Color sunGlowColor = new Color(1.0f, 0.90f, 0.78f);
        public Color fogColor = new Color(0.76f, 0.67f, 0.80f);
        [Range(0.005f, 0.04f)] public float fogDensity = 0.016f;

        [Header("Lighting")]
        public Color sunLightColor = new Color(1.0f, 0.93f, 0.88f);
        [Range(0.5f, 2.0f)] public float sunIntensity = 1.22f;
        public Color shadowTint = new Color(0.53f, 0.49f, 0.69f);
        public Color ambientSky = new Color(0.76f, 0.72f, 0.90f);
        public Color ambientEquator = new Color(0.86f, 0.75f, 0.82f);
        public Color ambientGround = new Color(0.38f, 0.42f, 0.56f);

        [Header("Architecture")]
        public Color stoneTop = new Color(0.95f, 0.91f, 0.94f);
        public Color stoneSide = new Color(0.76f, 0.70f, 0.82f);
        public Color stoneBottom = new Color(0.42f, 0.39f, 0.55f);
        public Color pillarTop = new Color(0.92f, 0.87f, 0.91f);
        public Color pillarSide = new Color(0.69f, 0.62f, 0.76f);
        public Color rimColor = new Color(1.0f, 0.93f, 0.90f);

        [Header("Water")]
        public Color waterShallow = new Color(0.36f, 0.80f, 0.80f, 0.72f);
        public Color waterDeep = new Color(0.16f, 0.37f, 0.54f, 0.94f);
        public Color foamColor = new Color(0.96f, 0.98f, 0.99f, 0.92f);
        public Color causticsColor = new Color(0.76f, 0.97f, 0.95f, 0.45f);

        [Header("Raft & Goal")]
        public Color raftWood = new Color(0.72f, 0.53f, 0.39f);
        public Color raftTrim = new Color(0.52f, 0.36f, 0.27f);
        public Color ropeColor = new Color(0.88f, 0.80f, 0.66f);
        public Color goalGlowColor = new Color(1.65f, 1.28f, 0.72f, 0.92f);
        public Color accentColor = new Color(0.96f, 0.76f, 0.58f);

        [Header("Post-Processing")]
        public Color colorFilter = Color.white;
        [Range(-25f, 25f)] public float saturation = 8f;
        [Range(-20f, 20f)] public float contrast = 6f;
        [Range(0f, 1.2f)] public float bloomIntensity = 0.42f;
        [Range(0.7f, 1.5f)] public float bloomThreshold = 0.95f;
        [Range(0f, 0.45f)] public float vignetteIntensity = 0.18f;

        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int SideColorId = Shader.PropertyToID("_SideColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");
        private static readonly int ShadowTintId = Shader.PropertyToID("_ShadowTint");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int WetTintId = Shader.PropertyToID("_WetTint");
        private static readonly int CausticsColorId = Shader.PropertyToID("_CausticsColor");

        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int SunDirId = Shader.PropertyToID("_SunDirection");

        private static readonly int ShallowColorId = Shader.PropertyToID("_ShallowColor");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");
        private static readonly int SkyReflectColorId = Shader.PropertyToID("_SkyReflectColor");
        private static readonly int SkyTopColorId = Shader.PropertyToID("_SkyTopColor");
        private static readonly int ScatterColorId = Shader.PropertyToID("_ScatterColor");

        private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
        private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");

        public void ApplyToScene(
            Material skyboxMat,
            Material stoneMat,
            Material pillarMat,
            Material waterMat,
            Material raftMat,
            Material ropeMat,
            Material goalGlowMat,
            Light sunLight,
            VolumeProfile volumeProfile)
        {
            if (skyboxMat != null)
            {
                skyboxMat.SetColor(TopColorId, skyTop);
                skyboxMat.SetColor(HorizonColorId, skyHorizon);
                skyboxMat.SetColor(BottomColorId, skyBottom);
                skyboxMat.SetColor(SunColorId, sunGlowColor);
                if (sunLight != null)
                    skyboxMat.SetVector(SunDirId, -sunLight.transform.forward);
                RenderSettings.skybox = skyboxMat;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;

            if (sunLight != null)
            {
                sunLight.color = sunLightColor;
                sunLight.intensity = sunIntensity;
            }

            if (stoneMat != null)
            {
                stoneMat.SetColor(TopColorId, stoneTop);
                stoneMat.SetColor(SideColorId, stoneSide);
                stoneMat.SetColor(BottomColorId, stoneBottom);
                stoneMat.SetColor(ShadowTintId, shadowTint);
                stoneMat.SetColor(RimColorId, rimColor);
                stoneMat.SetColor(WetTintId, Color.Lerp(waterShallow, Color.white, 0.25f));
                stoneMat.SetColor(CausticsColorId, causticsColor);
            }

            if (pillarMat != null)
            {
                pillarMat.SetColor(TopColorId, pillarTop);
                pillarMat.SetColor(SideColorId, pillarSide);
                pillarMat.SetColor(BottomColorId, stoneBottom);
                pillarMat.SetColor(ShadowTintId, shadowTint);
                pillarMat.SetColor(RimColorId, rimColor);
                pillarMat.SetColor(WetTintId, Color.Lerp(waterShallow, Color.white, 0.25f));
                pillarMat.SetColor(CausticsColorId, causticsColor);
            }

            if (waterMat != null)
            {
                waterMat.SetColor(ShallowColorId, waterShallow);
                waterMat.SetColor(DeepColorId, waterDeep);
                waterMat.SetColor(FoamColorId, foamColor);
                waterMat.SetColor(CausticsColorId, causticsColor);
                waterMat.SetColor(SkyReflectColorId, skyHorizon);
                waterMat.SetColor(SkyTopColorId, skyTop);
                waterMat.SetColor(ScatterColorId, Color.Lerp(waterShallow, Color.cyan, 0.28f));
            }

            if (raftMat != null)
            {
                raftMat.SetColor(TopColorId, raftWood);
                raftMat.SetColor(SideColorId, raftTrim);
                raftMat.SetColor(BottomColorId, raftTrim * 0.72f);
                raftMat.SetColor(ShadowTintId, shadowTint);
                raftMat.SetColor(RimColorId, rimColor);
            }

            if (ropeMat != null)
            {
                ropeMat.SetColor(TopColorId, ropeColor);
                ropeMat.SetColor(SideColorId, ropeColor * 0.85f);
                ropeMat.SetColor(BottomColorId, ropeColor * 0.65f);
                ropeMat.SetColor(ShadowTintId, shadowTint);
                ropeMat.SetColor(RimColorId, rimColor);
            }

            if (goalGlowMat != null)
            {
                Color richGlow = new Color(goalGlowColor.r * 0.96f, goalGlowColor.g * 0.84f, goalGlowColor.b * 0.56f, 0.94f);
                goalGlowMat.SetColor(GlowColorId, richGlow);
                Color core = new Color(richGlow.r * 1.18f, richGlow.g * 1.14f, richGlow.b * 0.92f, 1f);
                goalGlowMat.SetColor(CoreColorId, core);
            }

            if (volumeProfile != null)
            {
                if (volumeProfile.TryGet(out Bloom bloom))
                {
                    bloom.active = true;
                    bloom.intensity.Override(bloomIntensity);
                    bloom.threshold.Override(bloomThreshold);
                    bloom.scatter.Override(0.65f);
                }

                if (volumeProfile.TryGet(out ColorAdjustments adjustments))
                {
                    adjustments.active = true;
                    adjustments.colorFilter.Override(colorFilter);
                    adjustments.saturation.Override(saturation);
                    adjustments.contrast.Override(contrast);
                }

                if (volumeProfile.TryGet(out Vignette vignette))
                {
                    vignette.active = true;
                    vignette.intensity.Override(vignetteIntensity);
                    vignette.smoothness.Override(0.45f);
                }

                if (volumeProfile.TryGet(out DepthOfField dof))
                {
                    dof.active = false;
                }
            }
        }
    }
}
