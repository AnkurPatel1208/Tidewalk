using System.IO;
using Tidewalk.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Rebuilds the stylized GoalArch and PlayerCharacter prefabs IN-PLACE so existing prefab GUIDs
    /// referenced by Game.unity and TidewalkShowcase.unity remain intact.
    /// Generates curved Moorish GoalArch meshes, sacred rotating halo, twin brazier flames,
    /// and a graceful cloaked traveler with wide-brimmed pilgrim hat, flowing scarf, and lantern orb.
    /// </summary>
    public static class TidewalkArtRefresh
    {
        private const string MeshesDir = TidewalkVisualSetup.MeshesDir;
        private const string MaterialsDir = TidewalkVisualSetup.MaterialsDir;
        private const string PrefabsDir = TidewalkVisualSetup.PrefabsDir;

        [MenuItem("Tidewalk/Rebuild Character & Goal Arch Art")]
        public static void RebuildCharacterAndGoal()
        {
            EnsureDir(MeshesDir);
            EnsureDir(MaterialsDir);
            EnsureDir(PrefabsDir);

            // 1. Generate & save updated procedural meshes (in-place keeping asset GUIDs stable)
            Mesh goalArchMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildGoalArchMesh(), $"{MeshesDir}/Mesh_GoalArch.asset");
            Mesh goalPortalMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildGoalPortalMesh(), $"{MeshesDir}/Mesh_GoalPortal.asset");
            Mesh goalHaloMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildGoalHaloMesh(), $"{MeshesDir}/Mesh_GoalHalo.asset");
            Mesh goalSpireMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildGoalSpireMesh(), $"{MeshesDir}/Mesh_GoalSpire.asset");

            Mesh robeMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildTravelerRobeMesh(), $"{MeshesDir}/Mesh_TravelerRobe.asset");
            Mesh capeMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildTravelerCapeMesh(), $"{MeshesDir}/Mesh_TravelerCape.asset");
            Mesh hatMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildTravelerHatMesh(), $"{MeshesDir}/Mesh_TravelerHat.asset");
            Mesh scarfTailMesh = SaveOrReplaceMesh(TempleMeshBuilder.BuildTravelerScarfTailMesh(), $"{MeshesDir}/Mesh_TravelerScarfTail.asset");

            // 2. Materials
            Shader stoneShader = Shader.Find("Tidewalk/Stone");
            Shader goalShader = Shader.Find("Tidewalk/GoalGlow");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            Shader softGlowShader = Shader.Find("Tidewalk/SoftGlowQuad") ?? unlitShader;

            Material pillarMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Pillar.mat");
            if (pillarMat == null) pillarMat = CreateOrLoadMat($"{MaterialsDir}/Mat_Pillar.mat", stoneShader);

            Material goalGlowMat = CreateOrLoadMat($"{MaterialsDir}/Mat_GoalGlow.mat", goalShader);

            Material goalGoldMat = CreateOrLoadMat($"{MaterialsDir}/Mat_GoalGold.mat", stoneShader);
            SetStoneColors(goalGoldMat,
                top: new Color(1.00f, 0.88f, 0.56f),
                side: new Color(0.86f, 0.67f, 0.36f),
                bottom: new Color(0.58f, 0.42f, 0.24f),
                shadow: new Color(0.46f, 0.36f, 0.42f),
                rim: new Color(1.00f, 0.96f, 0.80f),
                rimStrength: 0.42f);

            Material brazierFlameMat = CreateOrLoadMat($"{MaterialsDir}/Mat_GoalBrazierFlame.mat", unlitShader);
            brazierFlameMat.SetColor("_BaseColor", new Color(2.10f, 1.38f, 0.58f, 1.0f));
            EditorUtility.SetDirty(brazierFlameMat);

            Material robeMat = CreateOrLoadMat($"{MaterialsDir}/Mat_PlayerRobe.mat", stoneShader);
            SetStoneColors(robeMat,
                top: new Color(1.00f, 0.99f, 0.96f),
                side: new Color(0.95f, 0.93f, 0.90f),
                bottom: new Color(0.78f, 0.75f, 0.80f),
                shadow: new Color(0.58f, 0.56f, 0.70f),
                rim: new Color(1.00f, 0.99f, 0.95f),
                rimStrength: 0.48f);

            Material scarfMat = CreateOrLoadMat($"{MaterialsDir}/Mat_PlayerScarf.mat", stoneShader);
            SetStoneColors(scarfMat,
                top: new Color(0.92f, 0.44f, 0.41f),
                side: new Color(0.80f, 0.34f, 0.36f),
                bottom: new Color(0.54f, 0.24f, 0.32f),
                shadow: new Color(0.42f, 0.24f, 0.34f),
                rim: new Color(1.00f, 0.78f, 0.70f),
                rimStrength: 0.32f);

            Material hatMat = CreateOrLoadMat($"{MaterialsDir}/Mat_TravelerHat.mat", stoneShader);
            SetStoneColors(hatMat,
                top: new Color(0.98f, 0.93f, 0.86f),
                side: new Color(0.88f, 0.79f, 0.73f),
                bottom: new Color(0.62f, 0.55f, 0.60f),
                shadow: new Color(0.48f, 0.44f, 0.58f),
                rim: new Color(1.00f, 0.96f, 0.90f),
                rimStrength: 0.38f);

            Material trimMat = CreateOrLoadMat($"{MaterialsDir}/Mat_TravelerTrim.mat", stoneShader);
            SetStoneColors(trimMat,
                top: new Color(0.32f, 0.28f, 0.38f),
                side: new Color(0.24f, 0.21f, 0.31f),
                bottom: new Color(0.16f, 0.14f, 0.22f),
                shadow: new Color(0.14f, 0.13f, 0.20f),
                rim: new Color(0.68f, 0.62f, 0.76f),
                rimStrength: 0.22f);

            Material lanternMat = CreateOrLoadMat($"{MaterialsDir}/Mat_TravelerLantern.mat", unlitShader);
            lanternMat.SetColor("_BaseColor", new Color(1.95f, 1.48f, 0.78f, 1.0f));
            EditorUtility.SetDirty(lanternMat);

            Material contactShadowMat = CreateOrLoadMat($"{MaterialsDir}/Mat_ContactShadow.mat", softGlowShader);
            contactShadowMat.SetColor("_BaseColor", new Color(0.18f, 0.16f, 0.28f, 0.38f));
            contactShadowMat.SetFloat("_Softness", 2.3f);
            EditorUtility.SetDirty(contactShadowMat);

            Material lanternHaloMat = CreateOrLoadMat($"{MaterialsDir}/Mat_LanternGlowHalo.mat", softGlowShader);
            lanternHaloMat.SetColor("_BaseColor", new Color(1.0f, 0.84f, 0.52f, 0.32f));
            lanternHaloMat.SetFloat("_Softness", 2.8f);
            EditorUtility.SetDirty(lanternHaloMat);

            Material particleMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_SparkleParticle.mat");
            if (particleMat == null)
            {
                Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                particleMat = new Material(pShader);
                particleMat.SetFloat("_Surface", 1f);
                particleMat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.85f, 0.9f));
                AssetDatabase.CreateAsset(particleMat, $"{MaterialsDir}/Mat_SparkleParticle.mat");
            }

            // 3. Rebuild GoalArch.prefab IN-PLACE
            RebuildGoalArchPrefab(
                $"{PrefabsDir}/GoalArch.prefab",
                goalArchMesh, goalPortalMesh, goalHaloMesh, goalSpireMesh,
                pillarMat, goalGlowMat, goalGoldMat, brazierFlameMat, lanternHaloMat, particleMat);

            // 4. Rebuild PlayerCharacter.prefab IN-PLACE
            RebuildPlayerPrefab(
                $"{PrefabsDir}/PlayerCharacter.prefab",
                robeMesh, capeMesh, hatMesh, scarfTailMesh,
                robeMat, scarfMat, hatMat, trimMat, goalGoldMat, lanternMat, contactShadowMat, lanternHaloMat);

            // 5. Ensure Palette_01_dusk_lilac stays cleanly persisted on shared materials
            var duskPalette = AssetDatabase.LoadAssetAtPath<WorldPaletteSO>($"{TidewalkVisualSetup.PalettesDir}/Palette_01_dusk_lilac.asset");
            if (duskPalette != null)
            {
                duskPalette.ApplyToScene(
                    AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Skybox.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Stone.mat"),
                    pillarMat,
                    AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Water.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Raft.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Rope.mat"),
                    goalGlowMat,
                    null,
                    null);
                EditorUtility.SetDirty(pillarMat);
                EditorUtility.SetDirty(goalGlowMat);
                var waterMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Water.mat");
                if (waterMat != null)
                {
                    waterMat.SetFloat("_CausticsScale", 1.25f);
                    EditorUtility.SetDirty(waterMat);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Rebuilt GoalArch.prefab & PlayerCharacter.prefab in-place with updated meshes and materials.");
        }

        private static void RebuildGoalArchPrefab(
            string path,
            Mesh archMesh,
            Mesh portalMesh,
            Mesh haloMesh,
            Mesh spireMesh,
            Material stoneMat,
            Material portalMat,
            Material goldMat,
            Material flameMat,
            Material haloGlowMat,
            Material particleMat)
        {
            var root = new GameObject("GoalArch");

            var arch = CreateMeshChild("ArchFrame", root.transform, archMesh, stoneMat, true, true);
            arch.transform.localPosition = Vector3.zero;

            var portal = CreateMeshChild("PortalGlow", root.transform, portalMesh, portalMat, false, false);
            portal.transform.localPosition = new Vector3(0f, 0f, 0.008f);

            var spire = CreateMeshChild("ArchSpire", root.transform, spireMesh, goldMat, true, false);
            spire.transform.localPosition = new Vector3(0f, 1.455f, 0f);

            // Delicate rotating sacred golden aureole ring floating behind the arch crown
            var halo = CreateMeshChild("SacredHalo", root.transform, haloMesh, goldMat, false, false);
            halo.transform.localPosition = new Vector3(0f, 0.99f, 0.14f);

            // Soft radial ambient glow veil pooled gently around the arch opening (no extra dynamic light cost!)
            var archAura = GameObject.CreatePrimitive(PrimitiveType.Quad);
            archAura.name = "ArchAura";
            Object.DestroyImmediate(archAura.GetComponent<Collider>());
            archAura.transform.SetParent(root.transform, false);
            archAura.transform.localPosition = new Vector3(0f, 0.68f, -0.11f);
            archAura.transform.localScale = new Vector3(1.18f, 1.42f, 1f);
            var auraMr = archAura.GetComponent<MeshRenderer>();
            auraMr.sharedMaterial = haloGlowMat;
            auraMr.shadowCastingMode = ShadowCastingMode.Off;
            auraMr.receiveShadows = false;

            // Twin flanking courtyard brazier flames
            var flames = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = (i == 0) ? -1f : 1f;
                var fl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fl.name = i == 0 ? "BrazierFlame_L" : "BrazierFlame_R";
                Object.DestroyImmediate(fl.GetComponent<Collider>());
                fl.transform.SetParent(root.transform, false);
                fl.transform.localPosition = new Vector3(side * 0.37f, 0.278f, -0.22f);
                fl.transform.localScale = new Vector3(0.055f, 0.078f, 0.055f);
                var flMr = fl.GetComponent<MeshRenderer>();
                flMr.sharedMaterial = flameMat;
                flMr.shadowCastingMode = ShadowCastingMode.Off;
                flMr.receiveShadows = false;
                flames[i] = fl.transform;
            }

            // Warm pulsing doorway point light placed slightly toward camera side (-Z)
            var lightGo = new GameObject("GlowLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.68f, -0.18f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.4f;
            light.intensity = 1.9f;
            light.color = new Color(1.0f, 0.85f, 0.56f);

            // Soft rising golden ambient motes inside the sacred arch
            var psGo = new GameObject("AmbientSparkles");
            psGo.transform.SetParent(root.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.20f, -0.05f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.6f;
            main.startSpeed = 0.22f;
            main.startSize = 0.048f;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new Color(1.0f, 0.94f, 0.76f, 0.88f);
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.36f, 0.25f, 0.20f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = 0.24f;
            var psRenderer = psGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.material = particleMat;

            var goalView = root.AddComponent<GoalView>();
            var so = new SerializedObject(goalView);
            so.FindProperty("glowLight").objectReferenceValue = light;
            so.FindProperty("sacredHalo").objectReferenceValue = halo.transform;
            var flamesProp = so.FindProperty("brazierFlames");
            flamesProp.arraySize = flames.Length;
            for (int i = 0; i < flames.Length; i++)
                flamesProp.GetArrayElementAtIndex(i).objectReferenceValue = flames[i];
            so.FindProperty("ambientParticles").objectReferenceValue = ps;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void RebuildPlayerPrefab(
            string path,
            Mesh robeMesh,
            Mesh capeMesh,
            Mesh hatMesh,
            Mesh scarfTailMesh,
            Material robeMat,
            Material scarfMat,
            Material hatMat,
            Material trimMat,
            Material goldMat,
            Material lanternMat,
            Material contactShadowMat,
            Material lanternHaloMat)
        {
            var root = new GameObject("PlayerCharacter");

            // Subtle grounded contact shadow quad lying cleanly on the stone/raft surface
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "ContactShadow";
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(0.46f, 0.46f, 1f);
            var shadowMr = shadow.GetComponent<MeshRenderer>();
            shadowMr.sharedMaterial = contactShadowMat;
            shadowMr.shadowCastingMode = ShadowCastingMode.Off;
            shadowMr.receiveShadows = false;

            var bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(root.transform, false);
            bodyRoot.transform.localScale = Vector3.one * 0.90f;

            // Flared pleated ivory pilgrim robe
            CreateMeshChild("Robe", bodyRoot.transform, robeMesh, robeMat, true, true);

            // Sculpted asymmetric coral shoulder shawl / cape
            CreateMeshChild("Cape", bodyRoot.transform, capeMesh, scarfMat, true, true);

            // Warm coral neck scarf collar
            var scarfCollar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scarfCollar.name = "ScarfCollar";
            Object.DestroyImmediate(scarfCollar.GetComponent<Collider>());
            scarfCollar.transform.SetParent(bodyRoot.transform, false);
            scarfCollar.transform.localPosition = new Vector3(0f, 0.53f, 0f);
            scarfCollar.transform.localScale = new Vector3(0.155f, 0.025f, 0.155f);
            scarfCollar.GetComponent<MeshRenderer>().sharedMaterial = scarfMat;

            // Flowing scarf ribbon tail pivoting from back of neck
            var scarfTail = CreateMeshChild("ScarfTail", bodyRoot.transform, scarfTailMesh, scarfMat, true, false);
            scarfTail.transform.localPosition = new Vector3(0f, 0.525f, -0.055f);

            // Dark slate-plum pilgrim head silhouette (high contrast against ivory robe & cream hat)
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(bodyRoot.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            head.transform.localScale = new Vector3(0.15f, 0.158f, 0.15f);
            head.GetComponent<MeshRenderer>().sharedMaterial = trimMat;

            // Iconic wide-brimmed gently curved conical pilgrim hat + delicate gold band
            var hat = CreateMeshChild("PilgrimHat", bodyRoot.transform, hatMesh, hatMat, true, true);
            hat.transform.localPosition = new Vector3(0f, 0.672f, 0f);
            hat.transform.localRotation = Quaternion.Euler(-5f, 0f, 0f);

            var hatBand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hatBand.name = "HatBand";
            Object.DestroyImmediate(hatBand.GetComponent<Collider>());
            hatBand.transform.SetParent(hat.transform, false);
            hatBand.transform.localPosition = new Vector3(0f, 0.036f, 0f);
            hatBand.transform.localScale = new Vector3(0.285f, 0.013f, 0.285f);
            hatBand.GetComponent<MeshRenderer>().sharedMaterial = goldMat;

            // Warm floating spirit lantern orb carried clearly beside the traveler
            var lantern = new GameObject("LanternOrb");
            lantern.transform.SetParent(bodyRoot.transform, false);
            lantern.transform.localPosition = new Vector3(0.24f, 0.44f, 0.14f);

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "OrbCore";
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.SetParent(lantern.transform, false);
            orb.transform.localScale = new Vector3(0.088f, 0.105f, 0.088f);
            var orbMr = orb.GetComponent<MeshRenderer>();
            orbMr.sharedMaterial = lanternMat;
            orbMr.shadowCastingMode = ShadowCastingMode.Off;
            orbMr.receiveShadows = false;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "OrbCap";
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.SetParent(lantern.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.056f, 0f);
            cap.transform.localScale = new Vector3(0.055f, 0.012f, 0.055f);
            cap.GetComponent<MeshRenderer>().sharedMaterial = goldMat;

            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "OrbHalo";
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.transform.SetParent(lantern.transform, false);
            halo.transform.localPosition = Vector3.zero;
            halo.transform.localRotation = Quaternion.Euler(35f, 45f, 0f);
            halo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            var hMr = halo.GetComponent<MeshRenderer>();
            hMr.sharedMaterial = lanternHaloMat;
            hMr.shadowCastingMode = ShadowCastingMode.Off;
            hMr.receiveShadows = false;

            var playerView = root.AddComponent<PlayerView>();
            var so = new SerializedObject(playerView);
            so.FindProperty("bodyRoot").objectReferenceValue = bodyRoot.transform;
            so.FindProperty("scarfTail").objectReferenceValue = scarfTail.transform;
            so.FindProperty("lanternOrb").objectReferenceValue = lantern.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static GameObject CreateMeshChild(string name, Transform parent, Mesh mesh, Material mat, bool castShadows, bool receiveShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        private static void SetStoneColors(Material mat, Color top, Color side, Color bottom, Color shadow, Color rim, float rimStrength)
        {
            mat.SetColor("_TopColor", top);
            mat.SetColor("_SideColor", side);
            mat.SetColor("_BottomColor", bottom);
            mat.SetColor("_ShadowTint", shadow);
            mat.SetColor("_RimColor", rim);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetFloat("_ReceiveCaustics", 0f);
            EditorUtility.SetDirty(mat);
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

            // Directly replace live mesh buffers so GPU caches & scene instances refresh immediately while keeping GUID.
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

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
    }
}
