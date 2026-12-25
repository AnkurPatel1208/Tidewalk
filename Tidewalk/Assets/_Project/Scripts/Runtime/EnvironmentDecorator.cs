using System.Collections.Generic;
using Tidewalk.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Procedural living sanctuary environment surrounding the puzzle island:
    /// - Distant monumental temple silhouettes, stepped arches & obelisks fading in pastel mist
    /// - Gently bobbing floating diamond monoliths in the upper sky
    /// - Drifting soft translucent horizon cloud/mist ribbons
    /// - Floating water lily pads with pastel lotus blossoms synced to WaterController
    /// - Warm glowing floating paper lanterns (HDR emissive — zero extra point lights!)
    /// - Sculpted low-poly tiered cypress pines perched on outer rocky outcrops
    /// Zero colliders, zero gameplay interference, SRP-Batcher friendly, re-themed per world palette!
    /// </summary>
    public class EnvironmentDecorator : MonoBehaviour
    {
        [Header("Scene Binding")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private WaterController waterController;
        [SerializeField] private Material stoneMat;
        [SerializeField] private Material pillarMat;
        [SerializeField] private Texture2D softGlowTexture;

        private Transform _decorRoot;
        private readonly List<Transform> _floatingMonoliths = new List<Transform>(8);
        private readonly List<Vector3> _monolithBasePos = new List<Vector3>(8);
        private readonly List<Transform> _waterProps = new List<Transform>(24);
        private readonly List<float> _waterPropOffsets = new List<float>(24);
        private readonly List<Transform> _cloudRibbons = new List<Transform>(8);
        private readonly List<float> _cloudSpeeds = new List<float>(8);
        private readonly List<float> _cloudBaseX = new List<float>(8);

        private Material _distantStoneMat;
        private Material _foliageMat;
        private Material _lilyPadMat;
        private Material _lotusMat;
        private Material _lanternGlowMat;
        private Material _mistRibbonMat;
        private Material _lanternHaloMat;
        private Material _accentGoldMat;

        private int _builtWorldIndex = -1;
        private float _currentWaterY = 0.14f;
        private MaterialPropertyBlock _lanternMpb;

        public void Configure(GameManager gm, WaterController wc, Material stone, Material pillar, Texture2D glowTex = null)
        {
            gameManager = gm;
            waterController = wc;
            stoneMat = stone;
            pillarMat = pillar;
            softGlowTexture = glowTex;
        }

        private void Awake()
        {
            _decorRoot = new GameObject("SanctuaryDecorRoot").transform;
            _decorRoot.SetParent(transform, false);
            _lanternMpb = new MaterialPropertyBlock();
            EnsureMaterials();
        }

        private void OnEnable()
        {
            if (gameManager != null)
                gameManager.OnLevelLoaded += HandleLevelLoaded;
            if (waterController != null)
                waterController.OnWaterVisualYUpdated += HandleWaterYUpdated;
        }

        private void OnDisable()
        {
            if (gameManager != null)
                gameManager.OnLevelLoaded -= HandleLevelLoaded;
            if (waterController != null)
                waterController.OnWaterVisualYUpdated -= HandleWaterYUpdated;
        }

        private void OnDestroy()
        {
            if (_distantStoneMat != null) Destroy(_distantStoneMat);
            if (_foliageMat != null) Destroy(_foliageMat);
            if (_lilyPadMat != null) Destroy(_lilyPadMat);
            if (_lotusMat != null) Destroy(_lotusMat);
            if (_lanternGlowMat != null) Destroy(_lanternGlowMat);
            if (_mistRibbonMat != null) Destroy(_mistRibbonMat);
            if (_lanternHaloMat != null) Destroy(_lanternHaloMat);
            if (_accentGoldMat != null) Destroy(_accentGoldMat);
        }

        private void HandleLevelLoaded(LevelData data, WorldPaletteSO palette, int globalIndex)
        {
            if (waterController != null)
                _currentWaterY = waterController.CurrentSurfaceY;

            ApplyPaletteToMaterials(palette);

            // Rebuild outer sanctuary skyline once per world (zero churn between levels in same world!).
            if (_builtWorldIndex != data.worldIndex)
            {
                _builtWorldIndex = data.worldIndex;
                RebuildSanctuary(data.worldIndex, data.width, data.height, palette);
            }
        }

        private void HandleWaterYUpdated(float y)
        {
            _currentWaterY = y;
        }

        private void EnsureMaterials()
        {
            Shader stoneSh = Shader.Find("Tidewalk/Stone");
            Shader unlitSh = Shader.Find("Universal Render Pipeline/Unlit");

            _distantStoneMat = new Material(stoneSh);
            _foliageMat = new Material(stoneSh);
            _foliageMat.SetFloat("_ReceiveCaustics", 0f);
            _lilyPadMat = new Material(stoneSh);
            _lilyPadMat.SetFloat("_ReceiveCaustics", 0f);
            _lotusMat = new Material(stoneSh);
            _lotusMat.SetFloat("_ReceiveCaustics", 0f);
            _accentGoldMat = new Material(stoneSh);
            _accentGoldMat.SetFloat("_ReceiveCaustics", 0f);

            // Soft HDR emissive glowing paper lantern core (catches URP Bloom, zero extra dynamic lights!)
            _lanternGlowMat = new Material(unlitSh);
            _lanternGlowMat.SetColor("_BaseColor", new Color(1.8f, 1.32f, 0.72f, 1f));

            // Dedicated guaranteed-transparent radial glow shader (zero URP blend keyword risk!).
            Shader glowQuadSh = Shader.Find("Tidewalk/SoftGlowQuad") ?? unlitSh;
            _mistRibbonMat = new Material(glowQuadSh);
            _mistRibbonMat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.98f, 0.14f));
            _mistRibbonMat.SetFloat("_Softness", 2.2f);

            _lanternHaloMat = new Material(glowQuadSh);
            _lanternHaloMat.SetColor("_BaseColor", new Color(1.0f, 0.86f, 0.56f, 0.34f));
            _lanternHaloMat.SetFloat("_Softness", 2.6f);
        }

        private void ApplyPaletteToMaterials(WorldPaletteSO p)
        {
            if (p == null) return;

            // Blend distant stone softly into horizon haze for lush aerial perspective.
            Color dTop = Color.Lerp(p.stoneTop, p.skyHorizon, 0.34f);
            Color dSide = Color.Lerp(p.stoneSide, p.fogColor, 0.42f);
            Color dBot = Color.Lerp(p.stoneBottom, p.waterDeep, 0.38f);
            _distantStoneMat.SetColor("_TopColor", dTop);
            _distantStoneMat.SetColor("_SideColor", dSide);
            _distantStoneMat.SetColor("_BottomColor", dBot);
            _distantStoneMat.SetColor("_ShadowTint", Color.Lerp(p.shadowTint, p.fogColor, 0.35f));
            _distantStoneMat.SetColor("_RimColor", p.sunGlowColor);
            _distantStoneMat.SetColor("_WetTint", Color.Lerp(p.waterShallow, Color.white, 0.25f));
            _distantStoneMat.SetColor("_CausticsColor", p.causticsColor);

            // Harmonized sage-teal cypress foliage tinted softly per world.
            Color folTop = Color.Lerp(new Color(0.38f, 0.64f, 0.56f), p.skyHorizon, 0.28f);
            Color folSide = Color.Lerp(new Color(0.24f, 0.47f, 0.46f), p.waterDeep, 0.22f);
            _foliageMat.SetColor("_TopColor", folTop);
            _foliageMat.SetColor("_SideColor", folSide);
            _foliageMat.SetColor("_BottomColor", p.waterDeep);
            _foliageMat.SetColor("_ShadowTint", p.shadowTint);
            _foliageMat.SetColor("_RimColor", p.sunGlowColor);

            // Water lily pads
            _lilyPadMat.SetColor("_TopColor", Color.Lerp(new Color(0.42f, 0.72f, 0.60f), p.waterShallow, 0.22f));
            _lilyPadMat.SetColor("_SideColor", new Color(0.28f, 0.52f, 0.46f));
            _lilyPadMat.SetColor("_BottomColor", p.waterDeep);
            _lilyPadMat.SetColor("_ShadowTint", p.shadowTint);
            _lilyPadMat.SetColor("_RimColor", p.sunGlowColor);

            // Soft pastel lotus petals
            _lotusMat.SetColor("_TopColor", Color.Lerp(new Color(1.0f, 0.84f, 0.88f), p.skyHorizon, 0.25f));
            _lotusMat.SetColor("_SideColor", Color.Lerp(new Color(0.96f, 0.70f, 0.78f), p.accentColor, 0.22f));
            _lotusMat.SetColor("_BottomColor", new Color(0.84f, 0.58f, 0.68f));
            _lotusMat.SetColor("_ShadowTint", p.shadowTint);
            _lotusMat.SetColor("_RimColor", Color.white);

            // Warm gold spire & trim accents
            _accentGoldMat.SetColor("_TopColor", Color.Lerp(new Color(0.98f, 0.84f, 0.56f), p.sunGlowColor, 0.25f));
            _accentGoldMat.SetColor("_SideColor", new Color(0.85f, 0.68f, 0.45f));
            _accentGoldMat.SetColor("_BottomColor", new Color(0.62f, 0.48f, 0.34f));
            _accentGoldMat.SetColor("_ShadowTint", p.shadowTint);
            _accentGoldMat.SetColor("_RimColor", Color.white);

            // Lantern HDR glow + mist ribbon tint
            Color lantern = Color.Lerp(p.accentColor, new Color(1f, 0.84f, 0.50f), 0.5f) * (p.isDuskFireflyWorld ? 1.85f : 1.45f);
            lantern.a = 1f;
            _lanternGlowMat.SetColor("_BaseColor", lantern);

            Color mist = Color.Lerp(p.skyHorizon, Color.white, 0.35f);
            mist.a = p.isDuskFireflyWorld ? 0.14f : 0.18f;
            _mistRibbonMat.SetColor("_BaseColor", mist);

            if (_lanternHaloMat != null)
            {
                Color halo = Color.Lerp(p.accentColor, new Color(1f, 0.86f, 0.56f), 0.55f);
                halo.a = p.isDuskFireflyWorld ? 0.38f : 0.28f;
                _lanternHaloMat.SetColor("_BaseColor", halo);
            }
        }

        private void ClearDecor()
        {
            _floatingMonoliths.Clear();
            _monolithBasePos.Clear();
            _waterProps.Clear();
            _waterPropOffsets.Clear();
            _cloudRibbons.Clear();
            _cloudSpeeds.Clear();
            _cloudBaseX.Clear();

            for (int i = _decorRoot.childCount - 1; i >= 0; i--)
                Destroy(_decorRoot.GetChild(i).gameObject);
        }

        private void RebuildSanctuary(int worldIndex, int gridW, int gridH, WorldPaletteSO palette)
        {
            ClearDecor();
            var rng = new System.Random(9001 + worldIndex * 317);

            // Safe ring outside the puzzle island (camera looks from -X,-Z toward +X,+Z).
            // Screen-left = (-X, +Z), Screen-right = (+X, -Z), Screen-top = (+X, +Z) kept open for TIDEWALK title!
            float clearRadius = Mathf.Max(gridW, gridH) * 0.55f + 2.8f;

            // 1. Graceful miniature distant sanctuary islets framing left and right flanks (zero title obstruction!)
            Vector3[] sanctuarySpots =
            {
                new Vector3(-clearRadius * 1.18f, 0f,  clearRadius * 0.55f), // Mid-left quiet cypress islet
                new Vector3( clearRadius * 0.92f, 0f, -clearRadius * 0.98f), // Lower-right sanctuary spire
                new Vector3(-clearRadius * 0.95f, 0f, -clearRadius * 0.65f), // Lower-left ruined stone outcrop
                new Vector3( clearRadius * 1.25f, 0f,  clearRadius * 0.05f)  // Mid-right miniature arch shrine
            };

            for (int i = 0; i < sanctuarySpots.Length; i++)
            {
                Vector3 pos = sanctuarySpots[i] + new Vector3(
                    (float)(rng.NextDouble() * 0.5 - 0.25),
                    0f,
                    (float)(rng.NextDouble() * 0.5 - 0.25));
                float scale = (i == 3 || i == 1) ? 0.44f : 0.48f;

                if (i == 3)
                    BuildDistantArchSanctuary(pos, scale, rng);
                else if (i == 1)
                    BuildDistantSteppedTower(pos, scale, rng);
                else
                    BuildCypressOutcrop(pos, scale, rng);
            }

            // 2. Delicate floating sky monoliths flanking upper-left & upper-right sky
            Vector3[] monoSpots =
            {
                new Vector3(-clearRadius * 1.12f, 3.8f, clearRadius * 0.72f),
                new Vector3( clearRadius * 1.15f, 4.1f, clearRadius * 0.45f)
            };

            for (int i = 0; i < monoSpots.Length; i++)
            {
                var mono = BuildFloatingMonolith($"FloatingMonolith_{i}", monoSpots[i], 0.34f + i * 0.05f);
                _floatingMonoliths.Add(mono);
                _monolithBasePos.Add(monoSpots[i]);
            }

            // 3. Floating Water Lily Pads & Pastel Lotus Blossoms (bob & rise directly with water!)
            int lilyCount = 11;
            for (int i = 0; i < lilyCount; i++)
            {
                float angle = (i / (float)lilyCount) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.35 - 0.175);
                float dist = Mathf.Lerp(clearRadius * 0.72f, clearRadius * 1.24f, (float)rng.NextDouble());
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, _currentWaterY, Mathf.Sin(angle) * dist);
                bool withLotus = rng.Next(100) < 68;
                float s = Mathf.Lerp(0.68f, 1.08f, (float)rng.NextDouble());
                var pad = BuildLilyPadCluster($"LilyPad_{i}", pos, s, withLotus, rng);
                _waterProps.Add(pad);
                _waterPropOffsets.Add((float)rng.NextDouble() * Mathf.PI * 2f);
            }

            // 4. Warm Glowing Floating Paper Lanterns drifting around the sanctuary lagoon
            int lanternCount = 6;
            for (int i = 0; i < lanternCount; i++)
            {
                float angle = (i / (float)lanternCount) * Mathf.PI * 2f + 0.42f;
                float dist = Mathf.Lerp(clearRadius * 0.62f, clearRadius * 1.08f, (float)rng.NextDouble());
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, _currentWaterY, Mathf.Sin(angle) * dist);
                var lantern = BuildFloatingLantern($"FloatingLantern_{i}", pos);
                _waterProps.Add(lantern);
                _waterPropOffsets.Add((float)rng.NextDouble() * Mathf.PI * 2f);
            }

            // 5. Soft Painterly Mist Glow Quads floating calmly behind the island (zero boxy edges!)
            for (int i = 0; i < 4; i++)
            {
                float zOff = clearRadius * 0.85f + i * 1.6f;
                float xOff = -3.8f + i * 2.5f;
                float yOff = 1.6f + i * 0.85f;
                var cloud = MakePrimitive($"MistRibbon_{i}", PrimitiveType.Quad, _decorRoot,
                    new Vector3(xOff, yOff, zOff),
                    new Vector3(7.5f + i * 1.8f, 2.2f + (i % 2) * 0.7f, 1f),
                    _mistRibbonMat);
                cloud.transform.rotation = Quaternion.Euler(20f, 45f, 0f);
                _cloudRibbons.Add(cloud.transform);
                _cloudSpeeds.Add(0.14f + i * 0.04f);
                _cloudBaseX.Add(xOff);
            }
        }

        private void BuildDistantSteppedTower(Vector3 pos, float scale, System.Random rng)
        {
            var root = new GameObject("DistantTower").transform;
            root.SetParent(_decorRoot, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;
            root.rotation = Quaternion.Euler(0f, 45f, 0f);

            // Solid base rising deep from water
            MakePrimitive("Base", PrimitiveType.Cube, root, new Vector3(0f, 0.6f, 0f), new Vector3(2.2f, 4.4f, 2.2f), _distantStoneMat);
            MakePrimitive("Tier1", PrimitiveType.Cube, root, new Vector3(0f, 3.3f, 0f), new Vector3(1.55f, 1.8f, 1.55f), _distantStoneMat);
            MakePrimitive("Cornice", PrimitiveType.Cube, root, new Vector3(0f, 4.25f, 0f), new Vector3(1.85f, 0.28f, 1.85f), _distantStoneMat);
            MakePrimitive("Tier2", PrimitiveType.Cube, root, new Vector3(0f, 5.15f, 0f), new Vector3(0.95f, 1.5f, 0.95f), _distantStoneMat);
            // Warm tiny lantern beacon window
            MakePrimitive("WindowGlow", PrimitiveType.Cube, root, new Vector3(0f, 5.2f, -0.49f), new Vector3(0.24f, 0.42f, 0.08f), _lanternGlowMat);
            MakePrimitive("Spire", PrimitiveType.Cylinder, root, new Vector3(0f, 6.25f, 0f), new Vector3(0.28f, 0.72f, 0.28f), _accentGoldMat);

            // Companion cypress tree on base ledge
            if (rng.Next(100) < 80)
                AddCypressTree(root, new Vector3(-0.78f, 2.8f, -0.62f), 0.78f);
        }

        private void BuildDistantArchSanctuary(Vector3 pos, float scale, System.Random rng)
        {
            var root = new GameObject("DistantArchSanctuary").transform;
            root.SetParent(_decorRoot, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;
            root.rotation = Quaternion.Euler(0f, 45f, 0f);

            MakePrimitive("Plinth", PrimitiveType.Cube, root, new Vector3(0f, 0.4f, 0f), new Vector3(3.4f, 3.6f, 2.0f), _distantStoneMat);
            MakePrimitive("ColL", PrimitiveType.Cube, root, new Vector3(-0.92f, 3.4f, 0f), new Vector3(0.62f, 3.1f, 0.85f), _distantStoneMat);
            MakePrimitive("ColR", PrimitiveType.Cube, root, new Vector3( 0.92f, 3.4f, 0f), new Vector3(0.62f, 3.1f, 0.85f), _distantStoneMat);
            MakePrimitive("Lintel1", PrimitiveType.Cube, root, new Vector3(0f, 5.15f, 0f), new Vector3(2.9f, 0.52f, 1.1f), _distantStoneMat);
            MakePrimitive("Lintel2", PrimitiveType.Cube, root, new Vector3(0f, 5.65f, 0f), new Vector3(1.8f, 0.45f, 0.86f), _distantStoneMat);
            MakePrimitive("Orb", PrimitiveType.Sphere, root, new Vector3(0f, 3.6f, 0f), new Vector3(0.55f, 0.55f, 0.55f), _lanternGlowMat);

            AddCypressTree(root, new Vector3(-1.3f, 2.2f, 0.5f), 0.72f);
            if (rng.Next(100) < 75)
                AddCypressTree(root, new Vector3(1.25f, 2.2f, -0.45f), 0.62f);
        }

        private void BuildCypressOutcrop(Vector3 pos, float scale, System.Random rng)
        {
            var root = new GameObject("CypressOutcrop").transform;
            root.SetParent(_decorRoot, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;
            root.rotation = Quaternion.Euler(0f, 45f, 0f);

            float h = Mathf.Lerp(2.4f, 3.8f, (float)rng.NextDouble());
            MakePrimitive("Rock", PrimitiveType.Cube, root, new Vector3(0f, h * 0.5f - 1.5f, 0f), new Vector3(1.75f, h, 1.75f), _distantStoneMat);
            MakePrimitive("Cap", PrimitiveType.Cube, root, new Vector3(0f, h - 1.45f, 0f), new Vector3(1.92f, 0.22f, 1.92f), _distantStoneMat);
            AddCypressTree(root, new Vector3(-0.2f, h - 1.35f, 0.1f), 0.95f);
            if (rng.Next(100) < 60)
                AddCypressTree(root, new Vector3(0.45f, h - 1.35f, -0.3f), 0.64f);
        }

        private void AddCypressTree(Transform parent, Vector3 localBase, float scale)
        {
            var tree = new GameObject("Cypress").transform;
            tree.SetParent(parent, false);
            tree.localPosition = localBase;
            tree.localScale = Vector3.one * scale;

            // Stacked minimalist low-poly foliage tiers
            MakePrimitive("Trunk", PrimitiveType.Cylinder, tree, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.18f, 0.14f), _accentGoldMat);
            MakePrimitive("TierA", PrimitiveType.Cylinder, tree, new Vector3(0f, 0.55f, 0f), new Vector3(0.62f, 0.30f, 0.62f), _foliageMat);
            MakePrimitive("TierB", PrimitiveType.Cylinder, tree, new Vector3(0f, 0.96f, 0f), new Vector3(0.44f, 0.26f, 0.44f), _foliageMat);
            MakePrimitive("TierC", PrimitiveType.Cylinder, tree, new Vector3(0f, 1.32f, 0f), new Vector3(0.24f, 0.22f, 0.24f), _foliageMat);
        }

        private Transform BuildFloatingMonolith(string name, Vector3 pos, float scale)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_decorRoot, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;
            root.rotation = Quaternion.Euler(45f, 45f, 0f);
            MakePrimitive("Diamond", PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.85f, 1.6f, 0.85f), _distantStoneMat);
            MakePrimitive("CoreBand", PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.92f, 0.18f, 0.92f), _lanternGlowMat);
            return root;
        }

        private Transform BuildLilyPadCluster(string name, Vector3 pos, float scale, bool withLotus, System.Random rng)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_decorRoot, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;
            root.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);

            MakePrimitive("PadMain", PrimitiveType.Cylinder, root, new Vector3(0f, 0.01f, 0f), new Vector3(0.56f, 0.018f, 0.56f), _lilyPadMat);
            MakePrimitive("PadSmall", PrimitiveType.Cylinder, root, new Vector3(0.32f, 0.012f, 0.18f), new Vector3(0.30f, 0.015f, 0.30f), _lilyPadMat);

            if (withLotus)
            {
                // Sculpted 5-petal blooming lotus angling gently upward + warm golden heart
                for (int p = 0; p < 5; p++)
                {
                    float ang = p * 72f * Mathf.Deg2Rad;
                    var petal = MakePrimitive($"Petal_{p}", PrimitiveType.Cube, root,
                        new Vector3(Mathf.Sin(ang) * 0.08f, 0.075f, Mathf.Cos(ang) * 0.08f),
                        new Vector3(0.085f, 0.09f, 0.17f), _lotusMat);
                    petal.transform.localRotation = Quaternion.Euler(-28f, p * 72f, 0f);
                }
                MakePrimitive("Heart", PrimitiveType.Sphere, root, new Vector3(0f, 0.095f, 0f), new Vector3(0.095f, 0.065f, 0.095f), _lanternGlowMat);
            }

            return root;
        }

        private Transform BuildFloatingLantern(string name, Vector3 pos)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_decorRoot, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, 45f, 0f);

            // Soft golden halo reflection pooling on the water surface beneath the lantern
            var halo = MakePrimitive("WaterHalo", PrimitiveType.Quad, root,
                new Vector3(0f, 0.03f, 0f), new Vector3(1.25f, 1.25f, 1f), _lanternHaloMat);
            halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Wooden floating saucer + glowing paper lantern cube + tiny roof cap
            MakePrimitive("Saucer", PrimitiveType.Cylinder, root, new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.025f, 0.34f), _accentGoldMat);
            MakePrimitive("GlowBody", PrimitiveType.Cube, root, new Vector3(0f, 0.16f, 0f), new Vector3(0.17f, 0.24f, 0.17f), _lanternGlowMat);
            MakePrimitive("Cap", PrimitiveType.Cube, root, new Vector3(0f, 0.30f, 0f), new Vector3(0.24f, 0.04f, 0.24f), _accentGoldMat);
            return root;
        }

        private static GameObject MakePrimitive(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off; // Keeps distant decor ultra-fast on mobile!
            mr.receiveShadows = false;
            return go;
        }

        private void Update()
        {
            float t = Time.time;

            // Gentle floating bob for distant sky monoliths
            for (int i = 0; i < _floatingMonoliths.Count; i++)
            {
                Transform m = _floatingMonoliths[i];
                if (m == null) continue;
                Vector3 baseP = _monolithBasePos[i];
                m.position = new Vector3(baseP.x, baseP.y + Mathf.Sin(t * 0.55f + i * 2.1f) * 0.32f, baseP.z);
                m.Rotate(Vector3.up, 8f * Time.deltaTime, Space.World);
            }

            // Keep lotus pads & floating paper lanterns riding & gently bobbing on the live water surface!
            for (int i = 0; i < _waterProps.Count; i++)
            {
                Transform wp = _waterProps[i];
                if (wp == null) continue;
                float phase = _waterPropOffsets[i];
                Vector3 p = wp.position;
                p.y = _currentWaterY + Mathf.Sin(t * 1.25f + phase) * 0.024f;
                wp.position = p;
            }

            // Calm drifting horizon mist ribbons
            for (int i = 0; i < _cloudRibbons.Count; i++)
            {
                Transform c = _cloudRibbons[i];
                if (c == null) continue;
                float drift = Mathf.Sin(t * _cloudSpeeds[i] + i * 1.7f) * 2.4f;
                Vector3 p = c.position;
                p.x = _cloudBaseX[i] + drift;
                c.position = p;
            }
        }
    }
}
