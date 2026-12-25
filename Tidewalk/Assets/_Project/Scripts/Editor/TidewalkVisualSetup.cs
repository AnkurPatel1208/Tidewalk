using System.IO;
using Tidewalk.Core;
using Tidewalk.Runtime;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Creates all Phase 3 visual assets deterministically:
    /// - 10 pastel dusk WorldPaletteSO assets
    /// - Procedural low-poly stylized Mesh assets
    /// - URP Materials (Water, Stone, Pillar, Raft, Rope, PlayerRobe, GoalGlow, GradientSkybox)
    /// - Post-processing VolumeProfile (soft Bloom, ColorAdjustments, light Vignette, DoF off)
    /// - Reusable Environment prefabs
    /// - TidewalkShowcase.unity demonstrating a complete floating temple render
    /// </summary>
    public static class TidewalkVisualSetup
    {
        public const string MeshesDir = "Assets/_Project/Art/Models";
        public const string MaterialsDir = "Assets/_Project/Art/Materials";
        public const string PalettesDir = "Assets/_Project/Data/Palettes";
        public const string PrefabsDir = "Assets/_Project/Prefabs/Environment";
        public const string VolumeProfilePath = "Assets/_Project/Data/TidewalkVolumeProfile.asset";
        public const string ShowcaseScenePath = "Assets/_Project/Scenes/TidewalkShowcase.unity";

        [MenuItem("Tidewalk/Build Phase 3 Showcase & Assets")]
        public static void BuildAll()
        {
            EnsureDir(MeshesDir);
            EnsureDir(MaterialsDir);
            EnsureDir(PalettesDir);
            EnsureDir(PrefabsDir);

            // 1. Saved stylized mesh assets
            Mesh stoneMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildStoneTileMesh(), $"{MeshesDir}/Mesh_StoneTile.asset");
            Mesh pillarMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildPillarMesh(), $"{MeshesDir}/Mesh_Pillar.asset");
            Mesh raftDeckMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildRaftDeckMesh(), $"{MeshesDir}/Mesh_RaftDeck.asset");
            Mesh raftRopeMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildRaftRopeMesh(), $"{MeshesDir}/Mesh_RaftRope.asset");
            Mesh goalArchMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildGoalArchMesh(), $"{MeshesDir}/Mesh_GoalArch.asset");
            Mesh robeMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildTravelerRobeMesh(), $"{MeshesDir}/Mesh_TravelerRobe.asset");
            Mesh waterMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildWaterPlaneMesh(52f, 26), $"{MeshesDir}/Mesh_WaterPlane.asset");

            // 2. Materials
            Shader waterShader = Shader.Find("Tidewalk/Water");
            Shader stoneShader = Shader.Find("Tidewalk/Stone");
            Shader skyShader = Shader.Find("Tidewalk/GradientSkybox");
            Shader goalShader = Shader.Find("Tidewalk/GoalGlow");

            Material skyboxMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Skybox.mat", skyShader);
            Material waterMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Water.mat", waterShader);
            Material stoneMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Stone.mat", stoneShader);
            Material pillarMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Pillar.mat", stoneShader);
            Material raftMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Raft.mat", stoneShader);
            Material ropeMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Rope.mat", stoneShader);
            Material robeMat = CreateOrLoadMat($"{MaterialsDir}/Mat_PlayerRobe.mat", stoneShader);
            Material scarfMat = CreateOrLoadMat($"{MaterialsDir}/Mat_PlayerScarf.mat", stoneShader);
            Material goalGlowMat = CreateOrLoadMat($"{MaterialsDir}/Mat_GoalGlow.mat", goalShader);

            // Disable caustics on moving/character materials for crisp clarity.
            raftMat.SetFloat("_ReceiveCaustics", 0.0f);
            ropeMat.SetFloat("_ReceiveCaustics", 0f);
            robeMat.SetFloat("_ReceiveCaustics", 0f);
            robeMat.SetColor("_TopColor", new Color(1.0f, 0.98f, 0.94f));
            robeMat.SetColor("_SideColor", new Color(0.95f, 0.92f, 0.87f));
            robeMat.SetColor("_BottomColor", new Color(0.76f, 0.71f, 0.70f));
            robeMat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.92f));
            robeMat.SetFloat("_RimStrength", 0.42f);
            scarfMat.SetFloat("_ReceiveCaustics", 0f);
            scarfMat.SetColor("_TopColor", new Color(0.95f, 0.48f, 0.43f));
            scarfMat.SetColor("_SideColor", new Color(0.86f, 0.39f, 0.38f));
            scarfMat.SetColor("_BottomColor", new Color(0.62f, 0.28f, 0.34f));

            // 3. Volume Profile (mobile-friendly post-processing)
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();

            // 4. All 10 pastel dusk WorldPaletteSO assets
            WorldPaletteSO[] palettes = CreateAllTenPalettes();

            // 5. Prefabs
            CreateStonePrefab(stoneMesh, stoneMat);
            CreatePillarPrefab(pillarMesh, pillarMat);
            CreateRaftPrefab(raftDeckMesh, raftRopeMesh, raftMat, ropeMat);
            CreateGoalPrefab(goalArchMesh, pillarMat, goalGlowMat);
            CreatePlayerPrefab(robeMesh, robeMat, scarfMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 6. Build Showcase Scene (loads prefabs after NewScene so Unity 6.4 component refs stay alive)
            BuildShowcaseScene(
                palettes[0],
                waterMesh,
                skyboxMat, waterMat, stoneMat, pillarMat, raftMat, ropeMat, goalGlowMat,
                volumeProfile);

            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Built Phase 3 visual assets, 10 palettes, prefabs, and TidewalkShowcase.unity.");
        }

        private static T LoadPrefabComponent<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                throw new System.InvalidOperationException($"Failed to load prefab at {path}");
            var comp = go.GetComponent<T>();
            if (comp == null)
                throw new System.InvalidOperationException($"Prefab at {path} is missing component {typeof(T).Name}");
            return comp;
        }

        private static TileView CreateStonePrefab(Mesh mesh, Material mat)
        {
            var go = new GameObject("StoneTile");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.96f, 1.0f, 0.96f);
            col.center = new Vector3(0f, -0.5f, 0f);

            var tv = go.AddComponent<TileView>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsDir}/StoneTile.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<TileView>();
        }

        private static TileView CreatePillarPrefab(Mesh mesh, Material mat)
        {
            var go = new GameObject("PillarTile");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            var tv = go.AddComponent<TileView>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsDir}/PillarTile.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<TileView>();
        }

        private static RaftView CreateRaftPrefab(Mesh deckMesh, Mesh ropeMesh, Material raftMat, Material ropeMat)
        {
            var root = new GameObject("RaftTile");
            var bobRoot = new GameObject("BobRoot");
            bobRoot.transform.SetParent(root.transform, false);

            var deck = new GameObject("Deck");
            deck.transform.SetParent(bobRoot.transform, false);
            deck.AddComponent<MeshFilter>().sharedMesh = deckMesh;
            var deckMr = deck.AddComponent<MeshRenderer>();
            deckMr.sharedMaterial = raftMat;
            deckMr.shadowCastingMode = ShadowCastingMode.On;
            deckMr.receiveShadows = true;

            var rope = new GameObject("Ropes");
            rope.transform.SetParent(bobRoot.transform, false);
            rope.AddComponent<MeshFilter>().sharedMesh = ropeMesh;
            rope.AddComponent<MeshRenderer>().sharedMaterial = ropeMat;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.94f, 0.25f, 0.94f);
            col.center = new Vector3(0f, -0.10f, 0f);

            root.AddComponent<TileView>();
            var raftView = root.AddComponent<RaftView>();
            var so = new SerializedObject(raftView);
            so.FindProperty("bobRoot").objectReferenceValue = bobRoot.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/RaftTile.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<RaftView>();
        }

        private static GoalView CreateGoalPrefab(Mesh archMesh, Material stoneMat, Material glowMat)
        {
            var root = new GameObject("GoalArch");

            var arch = new GameObject("ArchFrame");
            arch.transform.SetParent(root.transform, false);
            arch.AddComponent<MeshFilter>().sharedMesh = archMesh;
            var archMr = arch.AddComponent<MeshRenderer>();
            archMr.sharedMaterial = stoneMat;
            archMr.shadowCastingMode = ShadowCastingMode.On;
            archMr.receiveShadows = true;

            var portal = GameObject.CreatePrimitive(PrimitiveType.Quad);
            portal.name = "PortalGlow";
            Object.DestroyImmediate(portal.GetComponent<Collider>());
            portal.transform.SetParent(root.transform, false);
            portal.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            portal.transform.localScale = new Vector3(0.46f, 1.06f, 1f);
            portal.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

            var lightGo = new GameObject("GlowLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.72f, 0.12f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.2f;
            light.intensity = 2.0f;
            light.color = new Color(1.0f, 0.85f, 0.56f);

            // Soft rising ambient particles inside the arch
            var psGo = new GameObject("AmbientSparkles");
            psGo.transform.SetParent(root.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.6f;
            main.startSpeed = 0.26f;
            main.startSize = 0.055f;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new Color(1.0f, 0.94f, 0.76f, 0.85f);
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.42f, 0.3f, 0.25f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = 0.22f;
            var psRenderer = psGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.material = CreateDefaultParticleMaterial();

            var goalView = root.AddComponent<GoalView>();
            var so = new SerializedObject(goalView);
            so.FindProperty("glowLight").objectReferenceValue = light;
            so.FindProperty("ambientParticles").objectReferenceValue = ps;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/GoalArch.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<GoalView>();
        }

        private static PlayerView CreatePlayerPrefab(Mesh robeMesh, Material robeMat, Material scarfMat)
        {
            var root = new GameObject("PlayerCharacter");
            var bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(root.transform, false);

            var robe = new GameObject("Robe");
            robe.transform.SetParent(bodyRoot.transform, false);
            robe.AddComponent<MeshFilter>().sharedMesh = robeMesh;
            var robeMr = robe.AddComponent<MeshRenderer>();
            robeMr.sharedMaterial = robeMat;
            robeMr.shadowCastingMode = ShadowCastingMode.On;
            robeMr.receiveShadows = true;

            // Stylized scarf collar accent
            var scarf = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scarf.name = "Scarf";
            Object.DestroyImmediate(scarf.GetComponent<Collider>());
            scarf.transform.SetParent(bodyRoot.transform, false);
            scarf.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            scarf.transform.localScale = new Vector3(0.20f, 0.032f, 0.20f);
            scarf.GetComponent<MeshRenderer>().sharedMaterial = scarfMat;

            // Rounded head
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(bodyRoot.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.635f, 0f);
            head.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            head.GetComponent<MeshRenderer>().sharedMaterial = robeMat;

            // Small peaked hat / hood accent (classic Monument Valley silhouette!)
            var hood = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hood.name = "HoodTip";
            Object.DestroyImmediate(hood.GetComponent<Collider>());
            hood.transform.SetParent(bodyRoot.transform, false);
            hood.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            hood.transform.localScale = new Vector3(0.10f, 0.06f, 0.10f);
            hood.GetComponent<MeshRenderer>().sharedMaterial = scarfMat;

            var playerView = root.AddComponent<PlayerView>();
            var so = new SerializedObject(playerView);
            so.FindProperty("bodyRoot").objectReferenceValue = bodyRoot.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/PlayerCharacter.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PlayerView>();
        }

        private static void BuildShowcaseScene(
            WorldPaletteSO palette,
            Mesh waterMesh,
            Material skyboxMat,
            Material waterMat,
            Material stoneMat,
            Material pillarMat,
            Material raftMat,
            Material ropeMat,
            Material goalGlowMat,
            VolumeProfile volumeProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            TileView stonePrefab = LoadPrefabComponent<TileView>($"{PrefabsDir}/StoneTile.prefab");
            TileView pillarPrefab = LoadPrefabComponent<TileView>($"{PrefabsDir}/PillarTile.prefab");
            RaftView raftPrefab = LoadPrefabComponent<RaftView>($"{PrefabsDir}/RaftTile.prefab");
            GoalView goalPrefab = LoadPrefabComponent<GoalView>($"{PrefabsDir}/GoalArch.prefab");
            PlayerView playerPrefab = LoadPrefabComponent<PlayerView>($"{PrefabsDir}/PlayerCharacter.prefab");

            // Directional Sun Light (crisp 3-value Monument Valley angle illuminating left-top faces)
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.4f;
            sunGo.transform.rotation = Quaternion.Euler(44f, -15f, 0f);

            // Global Post-Processing Volume
            var volGo = new GameObject("GlobalVolume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // Main Camera + CinemachineBrain
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.6f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderShadows = true;
            camGo.AddComponent<CinemachineBrain>();

            // Camera Pivot + CinemachineCamera
            var pivotGo = new GameObject("IsometricCameraRig");
            var vcamGo = new GameObject("CM_Isometric");
            vcamGo.transform.SetParent(pivotGo.transform, false);
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = 4.6f;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 120f;
            vcam.Lens = lens;

            var isoCam = pivotGo.AddComponent<IsometricCameraController>();
            var isoSo = new SerializedObject(isoCam);
            isoSo.FindProperty("virtualCamera").objectReferenceValue = vcam;
            isoSo.FindProperty("swayPivot").objectReferenceValue = pivotGo.transform;
            isoSo.ApplyModifiedPropertiesWithoutUndo();

            // Water plane
            var waterGo = new GameObject("WaterSurface");
            waterGo.AddComponent<MeshFilter>().sharedMesh = waterMesh;
            var waterMr = waterGo.AddComponent<MeshRenderer>();
            waterMr.sharedMaterial = waterMat;
            waterMr.shadowCastingMode = ShadowCastingMode.Off;
            waterMr.receiveShadows = false;
            var waterCtrl = waterGo.AddComponent<WaterController>();
            var waterSo = new SerializedObject(waterCtrl);
            waterSo.FindProperty("waterPlane").objectReferenceValue = waterGo.transform;
            waterSo.ApplyModifiedPropertiesWithoutUndo();

            // Level Visual Builder
            var builderGo = new GameObject("LevelVisuals");
            var builder = builderGo.AddComponent<LevelVisualBuilder>();
            builder.ConfigureReferences(
                stonePrefab, pillarPrefab, raftPrefab, goalPrefab, playerPrefab,
                builderGo.transform, waterCtrl, isoCam, sun, volume,
                skyboxMat, stoneMat, pillarMat, waterMat, raftMat, ropeMat, goalGlowMat);
            EditorUtility.SetDirty(builder);

            // Build iconic Tutorial 08 ("Two-Step Climb") at w=2 so stone caustics, foam, rafts, arch, and traveler shine!
            LevelData showcaseLevel = TutorialLevelFactory.CreateAllTutorials()[7];
            showcaseLevel.startWater = 2; // Shows submerged Stone(2) glow + buoyant rafts + dry Start/Goal(4)!
            var model = new GridModel(showcaseLevel);
            builder.BuildLevel(model, palette, animateCamera: false);

            // Persist palette-applied material colors to disk so AssetDatabase.Refresh() does not revert them.
            EditorUtility.SetDirty(skyboxMat);
            EditorUtility.SetDirty(stoneMat);
            EditorUtility.SetDirty(pillarMat);
            EditorUtility.SetDirty(waterMat);
            EditorUtility.SetDirty(raftMat);
            EditorUtility.SetDirty(ropeMat);
            EditorUtility.SetDirty(goalGlowMat);
            EditorUtility.SetDirty(volumeProfile);
            AssetDatabase.SaveAssets();

            // Sync camera position directly in EditMode too so screenshot renders immediately without PlayMode.
            pivotGo.transform.rotation = Quaternion.Euler(35.264f, 45f, 0f);
            camGo.transform.position = vcamGo.transform.position;
            camGo.transform.rotation = vcamGo.transform.rotation;
            cam.orthographicSize = isoCam.TargetOrthoSize;

            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
        }

        private static WorldPaletteSO[] CreateAllTenPalettes()
        {
            var specs = new (string id, string name, bool dusk, Color skyT, Color skyH, Color skyB, Color sun, Color sTop, Color sSide, Color sBot, Color wShal, Color wDeep, Color goal)[]
            {
                ("dusk_lilac",      "Dusk Lilac",      true,  Hex("5A4F8F"), Hex("ECBAD0"), Hex("3E4E7B"), Hex("FFE5C6"), Hex("F5EBF0"), Hex("C2B2D1"), Hex("6A638D"), Hex("5CCACA"), Hex("295E89"), Hex("FFD080")),
                ("sunrise_coral",   "Sunrise Coral",   false, Hex("7A68A6"), Hex("F7B4A0"), Hex("4E6385"), Hex("FFF0D2"), Hex("FBF1EA"), Hex("DEB4B0"), Hex("7E657A"), Hex("63C7BE"), Hex("2A5C7D"), Hex("FFE099")),
                ("mint_lagoon",     "Mint Lagoon",     false, Hex("5F9CB0"), Hex("C7EFE5"), Hex("3D6D7D"), Hex("FFF7DC"), Hex("F0F7F4"), Hex("B2D4CC"), Hex("598280"), Hex("6EE0CF"), Hex("236B78"), Hex("FFE49B")),
                ("golden_hour",     "Golden Hour",     false, Hex("6B7DA8"), Hex("F5CFA0"), Hex("4E5B75"), Hex("FFE4A3"), Hex("FAF3E6"), Hex("D9BF9E"), Hex("7D6A5B"), Hex("5EC2BE"), Hex("2E5C73"), Hex("FFD26E")),
                ("amber_lantern",   "Amber Lantern",   true,  Hex("3F3863"), Hex("D98F73"), Hex("282B47"), Hex("FFC982"), Hex("F2E3D5"), Hex("BA9682"), Hex("5C484D"), Hex("4FACA8"), Hex("21425B"), Hex("FFB85C")),
                ("rose_quartz",     "Rose Quartz",     false, Hex("8F74A6"), Hex("F5CCD8"), Hex("5A6185"), Hex("FFF0E8"), Hex("FAF2F5"), Hex("DBB8C6"), Hex("7E6478"), Hex("74D0CE"), Hex("346685"), Hex("FFD69E")),
                ("seafoam_mist",    "Seafoam Mist",    false, Hex("6B8FA3"), Hex("D6E8E8"), Hex("4B6B7A"), Hex("F5F8E8"), Hex("F2F7F7"), Hex("B7CED1"), Hex("607A85"), Hex("78D6C8"), Hex("2E667A"), Hex("FFE8A8")),
                ("midnight_indigo", "Midnight Indigo", true,  Hex("1E2447"), Hex("4E5A8A"), Hex("141933"), Hex("DCE4FF"), Hex("D7DCF0"), Hex("8A91BA"), Hex("383E63"), Hex("3D96A8"), Hex("173152"), Hex("FFE09C")),
                ("terracotta_dusk", "Terracotta Dusk", true,  Hex("5E4A6E"), Hex("E6A48A"), Hex("3B3752"), Hex("FFDDB0"), Hex("F7EBE2"), Hex("CC9682"), Hex("694B49"), Hex("54B0AD"), Hex("264C64"), Hex("FFD182")),
                ("aurora_pearl",    "Aurora Pearl",    true,  Hex("3D4B7A"), Hex("BBE3DC"), Hex("2C3559"), Hex("F2FFF9"), Hex("F5FAF8"), Hex("BAC9DB"), Hex("5B678A"), Hex("72E2D8"), Hex("2B5482"), Hex("FFEBB0"))
            };

            var assets = new WorldPaletteSO[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                string path = $"{PalettesDir}/Palette_{i + 1:D2}_{s.id}.asset";
                var p = AssetDatabase.LoadAssetAtPath<WorldPaletteSO>(path);
                if (p == null)
                {
                    p = ScriptableObject.CreateInstance<WorldPaletteSO>();
                    AssetDatabase.CreateAsset(p, path);
                }

                p.paletteId = s.id;
                p.displayName = s.name;
                p.isDuskFireflyWorld = s.dusk;
                p.skyTop = s.skyT;
                p.skyHorizon = s.skyH;
                p.skyBottom = s.skyB;
                p.sunGlowColor = s.sun;
                p.fogColor = Color.Lerp(s.skyH, s.skyT, 0.25f);
                p.fogDensity = s.dusk ? 0.017f : 0.014f;

                p.sunLightColor = Color.Lerp(Color.white, s.sun, 0.45f);
                p.sunIntensity = s.dusk ? 1.15f : 1.28f;
                p.shadowTint = Color.Lerp(s.sBot, s.skyT, 0.35f);
                p.ambientSky = Color.Lerp(s.skyH, Color.white, 0.2f);
                p.ambientEquator = s.skyH;
                p.ambientGround = s.skyB;

                p.stoneTop = s.sTop;
                p.stoneSide = s.sSide;
                p.stoneBottom = s.sBot;
                p.pillarTop = Color.Lerp(s.sTop, Color.white, 0.15f);
                p.pillarSide = Color.Lerp(s.sSide, s.sBot, 0.22f);
                p.rimColor = s.sun;

                p.waterShallow = new Color(s.wShal.r, s.wShal.g, s.wShal.b, 0.74f);
                p.waterDeep = new Color(s.wDeep.r, s.wDeep.g, s.wDeep.b, 0.92f);
                p.foamColor = new Color(0.96f, 0.99f, 1.0f, 0.95f);
                p.causticsColor = new Color(0.84f, 0.98f, 0.96f, 0.52f);

                // Warm honey-cedar rafts contrast cleanly against pastel stone and teal water.
                p.raftWood = Hex("D69C6A");
                p.raftTrim = Hex("9E6742");
                p.ropeColor = Hex("F2E0BF");

                p.goalGlowColor = s.goal * 1.65f;
                p.goalGlowColor.a = 0.95f;
                p.accentColor = s.goal;
                p.bloomIntensity = s.dusk ? 0.48f : 0.38f;
                p.bloomThreshold = 0.95f;
                p.vignetteIntensity = s.dusk ? 0.22f : 0.15f;
                p.saturation = 8f;
                p.contrast = 6f;

                EditorUtility.SetDirty(p);
                assets[i] = p;
            }

            return assets;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.intensity.Override(0.42f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.65f);

            if (!profile.TryGet(out ColorAdjustments adj))
                adj = profile.Add<ColorAdjustments>(true);
            adj.active = true;
            adj.saturation.Override(8f);
            adj.contrast.Override(6f);

            if (!profile.TryGet(out Vignette vig))
                vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.18f);
            vig.smoothness.Override(0.45f);

            if (!profile.TryGet(out DepthOfField dof))
                dof = profile.Add<DepthOfField>(true);
            dof.active = false;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material CreateDefaultParticleMaterial()
        {
            string path = $"{MaterialsDir}/Mat_SparkleParticle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.85f, 0.9f));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateOrLoadMat(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh SaveOrReplaceMesh(Mesh mesh, string path)
        {
            string assetName = Path.GetFileNameWithoutExtension(path);
            mesh.name = assetName;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            // Directly replace live mesh buffers so GPU caches refresh immediately while keeping GUID.
            existing.Clear();
            existing.vertices = mesh.vertices;
            existing.normals = mesh.normals;
            existing.uv = mesh.uv;
            if (mesh.colors != null && mesh.colors.Length == mesh.vertexCount)
                existing.colors = mesh.colors;
            existing.triangles = mesh.triangles;
            existing.RecalculateBounds();
            existing.UploadMeshData(false);
            existing.name = assetName;
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
    }
}
