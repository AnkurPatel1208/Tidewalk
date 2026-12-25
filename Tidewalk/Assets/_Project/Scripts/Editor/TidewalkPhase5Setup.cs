using System.IO;
using Tidewalk.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Generates soft mobile-friendly particle textures & URP materials and attaches
    /// VfxManager (ripples, splashes, dust motes, dusk fireflies, bloom burst, petals, light rays)
    /// and AudioManager (procedural ambient music + water-reactive low-pass + pooled SFX) to Game.unity.
    /// </summary>
    public static class TidewalkPhase5Setup
    {
        private const string TexturesDir = "Assets/_Project/Art/Textures";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Tidewalk/Attach Phase 5 VFX & Audio to Game Scene")]
        public static void AttachToGameScene()
        {
            EnsureDir(TexturesDir);
            EnsureDir(MaterialsDir);

            Texture2D glowTex = CreateSoftGlowTexture($"{TexturesDir}/FX_SoftGlow.png", 64);
            Texture2D rippleTex = CreateRippleTexture($"{TexturesDir}/FX_RippleRing.png", 128);
            Texture2D petalTex = CreatePetalTexture($"{TexturesDir}/FX_Petal.png", 64);
            Texture2D rayTex = CreateLightRayTexture($"{TexturesDir}/FX_LightRay.png", 128, 256);

            Material dustMat = CreateParticleMat($"{MaterialsDir}/Mat_DustMote.mat", glowTex, new Color(1f, 0.96f, 0.88f, 0.45f), additive: true);
            Material fireflyMat = CreateParticleMat($"{MaterialsDir}/Mat_Firefly.mat", glowTex, new Color(1f, 0.88f, 0.50f, 0.95f), additive: true);
            Material rippleMat = CreateParticleMat($"{MaterialsDir}/Mat_WaterRipple.mat", rippleTex, new Color(0.92f, 0.98f, 1.0f, 0.65f), additive: false);
            Material splashMat = CreateParticleMat($"{MaterialsDir}/Mat_SplashDrop.mat", glowTex, new Color(0.86f, 0.97f, 0.99f, 0.82f), additive: false);
            Material petalMat = CreateParticleMat($"{MaterialsDir}/Mat_Petal.mat", petalTex, new Color(1f, 0.82f, 0.84f, 0.88f), additive: false);
            Material rayMat = CreateUnlitTransparentMat($"{MaterialsDir}/Mat_LightRay.mat", rayTex, new Color(1f, 0.94f, 0.82f, 0.09f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Open Game.unity cleanly and reload mats inside the active scene context.
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            dustMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_DustMote.mat");
            fireflyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Firefly.mat");
            rippleMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_WaterRipple.mat");
            splashMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_SplashDrop.mat");
            petalMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Petal.mat");
            rayMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_LightRay.mat");

            var gm = Object.FindAnyObjectByType<GameManager>();
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var vb = Object.FindAnyObjectByType<LevelVisualBuilder>();
            var cam = Camera.main;

            if (gm == null || pc == null || vb == null)
            {
                Debug.LogError("[Tidewalk] Game.unity is missing GameManager/PlayerController/LevelVisualBuilder. Run Build Phase 4 Game Scene first.");
                return;
            }

            if (cam != null && cam.GetComponent<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();

            // Clean up previous Phase 5 objects so re-running is idempotent.
            var oldVfx = GameObject.Find("VFX_Root");
            if (oldVfx != null) Object.DestroyImmediate(oldVfx);

            var oldAudio = GameObject.Find("AudioManager");
            if (oldAudio != null) Object.DestroyImmediate(oldAudio);

            // --- AudioManager ---
            var audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.AddComponent<AudioManager>();
            audioMgr.ConfigureReferences(gm, pc);
            EditorUtility.SetDirty(audioMgr);

            // --- VFX Root ---
            var vfxRoot = new GameObject("VFX_Root");
            var vfxMgr = vfxRoot.AddComponent<VfxManager>();

            ParticleSystem dust = CreateDustMotes(vfxRoot.transform, dustMat);
            ParticleSystem fireflies = CreateFireflies(vfxRoot.transform, fireflyMat);
            ParticleSystem ripples = CreateWaterRipples(vfxRoot.transform, rippleMat);
            ParticleSystem splashes = CreateSubmergeSplashes(vfxRoot.transform, splashMat);
            ParticleSystem burst = CreateWinBloomBurst(vfxRoot.transform, fireflyMat);
            ParticleSystem petals = CreateWinPetals(vfxRoot.transform, petalMat);
            Renderer[] rays = CreateSkyLightRays(vfxRoot.transform, rayMat);

            vfxMgr.ConfigureReferences(gm, pc, vb, dust, fireflies, ripples, splashes, burst, petals, rays);
            EditorUtility.SetDirty(vfxMgr);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Attached Phase 5 VFX & Audio systems cleanly to Game.unity.");
        }

        private static ParticleSystem CreateDustMotes(Transform parent, Material mat)
        {
            var go = new GameObject("AmbientDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 2.2f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 3.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8.5f, 5.5f, 8.5f);
            ApplyFadeOverLifetime(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateFireflies(Transform parent, Material mat)
        {
            var go = new GameObject("DuskFireflies");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 2.0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
            main.maxParticles = 18;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(1f, 0.90f, 0.56f, 0.92f);
            var emission = ps.emission;
            emission.rateOverTime = 2.6f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.5f, 4.0f, 7.5f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.55f;
            ApplyFadeOverLifetime(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateWaterRipples(Transform parent, Material mat)
        {
            var go = new GameObject("WaterRipples");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 1.05f;
            main.startSpeed = 0f;
            main.startSize = 1.2f;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.28f, 1f, 1.35f));
            ApplyFadeOverLifetime(ps);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return ps;
        }

        private static ParticleSystem CreateSubmergeSplashes(Transform parent, Material mat)
        {
            var go = new GameObject("SubmergeSplashes");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.gravityModifier = 0.85f;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.35f;
            ApplyFadeOverLifetime(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateWinBloomBurst(Transform parent, Material mat)
        {
            var go = new GameObject("WinBloomBurst");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(1f, 0.90f, 0.62f, 0.95f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            ApplyFadeOverLifetime(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateWinPetals(Transform parent, Material mat)
        {
            var go = new GameObject("WinPetals");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.19f);
            main.gravityModifier = 0.08f;
            main.maxParticles = 36;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.45f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.65f;
            ApplyFadeOverLifetime(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static Renderer[] CreateSkyLightRays(Transform parent, Material mat)
        {
            var rays = new Renderer[2];
            Vector3[] positions = { new Vector3(-2.6f, 4.8f, 3.8f), new Vector3(1.6f, 5.2f, 4.2f) };
            Vector3[] scales = { new Vector3(2.8f, 9.5f, 1f), new Vector3(2.1f, 8.8f, 1f) };

            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"SkyLightRay_{i}";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(parent, false);
                q.transform.position = positions[i];
                q.transform.rotation = Quaternion.Euler(14f, 45f, -24f);
                q.transform.localScale = scales[i];
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                rays[i] = r;
            }
            return rays;
        }

        private static void ApplyFadeOverLifetime(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.22f),
                    new GradientAlphaKey(0.85f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;
        }

        private static Material CreateParticleMat(string path, Texture2D tex, Color tint, bool additive)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f); // 2 = Additive, 0 = Alpha
            mat.SetFloat("_ZWrite", 0f);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + 8;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateUnlitTransparentMat(string path, Texture2D tex, Color tint)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Soft additive glow ray
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent + 2;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D CreateSoftGlowTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            return SaveTexture(tex, pixels, path);
        }

        private static Texture2D CreateRippleTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float ring = 1f - Mathf.Clamp01(Mathf.Abs(d - 0.78f) / 0.14f);
                    float a = ring * ring * Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            return SaveTexture(tex, pixels, path);
        }

        private static Texture2D CreatePetalTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx * 2.2f + ny * ny);
                    float a = Mathf.Clamp01((0.88f - d) * 3.5f);
                    pixels[y * size + x] = new Color32(255, 240, 245, (byte)(a * 255f));
                }
            }
            return SaveTexture(tex, pixels, path);
        }

        private static Texture2D CreateLightRayTexture(string path, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                float vFade = Mathf.SmoothStep(0f, 1f, vy) * Mathf.SmoothStep(0f, 1f, 1f - vy * 0.75f);
                for (int x = 0; x < w; x++)
                {
                    float vx = Mathf.Abs(x / (float)(w - 1) * 2f - 1f);
                    float hFade = Mathf.Clamp01(1f - vx);
                    hFade *= hFade;
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)(vFade * hFade * 255f));
                }
            }
            return SaveTexture(tex, pixels, path);
        }

        private static Texture2D SaveTexture(Texture2D tex, Color32[] pixels, string path)
        {
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
