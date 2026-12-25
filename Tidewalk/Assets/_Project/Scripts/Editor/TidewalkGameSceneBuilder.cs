using System.IO;
using Tidewalk.Core;
using Tidewalk.Runtime;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Builds the complete playable Game.unity scene (Phase 4) with all 10 palettes,
    /// all 10 tutorial SO overrides, New Input System EventSystem, minimal frosted-glass
    /// vertical Water Gauge HUD, tap ripple feedback ring, and GameManager loop wired end-to-end.
    /// </summary>
    public static class TidewalkGameSceneBuilder
    {
        public const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string TexturesDir = "Assets/_Project/Art/Textures";
        private const string InputActionsPath = "Assets/_Project/Input/TidewalkInputActions.inputactions";

        [MenuItem("Tidewalk/Build Phase 4 Game Scene")]
        public static void BuildGameScene()
        {
            if (!Directory.Exists(TexturesDir))
                Directory.CreateDirectory(TexturesDir);

            // Generate crisp procedural UI sprites & tap ring texture before scene build.
            Sprite pillSprite = CreateOrLoadRoundedRectSprite($"{TexturesDir}/UI_RoundedPill.png", 128, 128, 36, sliced: true);
            Sprite circleSprite = CreateOrLoadRoundedRectSprite($"{TexturesDir}/UI_Circle.png", 96, 96, 47, sliced: false);
            Texture2D ringTex = CreateOrLoadRingTexture($"{TexturesDir}/FX_TapRing.png", 128);

            Material ringMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_TapRing.mat");
            if (ringMat == null)
            {
                ringMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                ringMat.SetFloat("_Surface", 1f); // Transparent
                ringMat.SetFloat("_Blend", 0f);   // Alpha
                ringMat.SetFloat("_ZWrite", 0f);
                ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ringMat.renderQueue = (int)RenderQueue.Transparent + 5;
                AssetDatabase.CreateAsset(ringMat, "Assets/_Project/Art/Materials/Mat_TapRing.mat");
            }
            ringMat.SetTexture("_BaseMap", ringTex);
            ringMat.SetColor("_BaseColor", new Color(1f, 0.94f, 0.78f, 0.85f));
            EditorUtility.SetDirty(ringMat);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Create fresh scene FIRST so Unity 6.4 asset/component references loaded below stay valid.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Reload all saved assets inside the new scene context.
            var skyboxMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Skybox.mat");
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Water.mat");
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Stone.mat");
            var pillarMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Pillar.mat");
            var raftMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Raft.mat");
            var ropeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Rope.mat");
            var goalGlowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_GoalGlow.mat");
            var loadedRingMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_TapRing.mat");
            var waterMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Models/Mesh_WaterPlane.asset");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Data/TidewalkVolumeProfile.asset");
            var inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

            var stonePrefab = LoadPrefabComponent<TileView>("Assets/_Project/Prefabs/Environment/StoneTile.prefab");
            var pillarPrefab = LoadPrefabComponent<TileView>("Assets/_Project/Prefabs/Environment/PillarTile.prefab");
            var raftPrefab = LoadPrefabComponent<RaftView>("Assets/_Project/Prefabs/Environment/RaftTile.prefab");
            var goalPrefab = LoadPrefabComponent<GoalView>("Assets/_Project/Prefabs/Environment/GoalArch.prefab");
            var playerPrefab = LoadPrefabComponent<PlayerView>("Assets/_Project/Prefabs/Environment/PlayerCharacter.prefab");

            var palettes = LoadAllAssetsOfType<WorldPaletteSO>("Assets/_Project/Data/Palettes");
            var overrides = LoadAllAssetsOfType<LevelOverrideSO>("Assets/_Project/Data/Tutorials");

            // Directional Sun Light
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.4f;
            sunGo.transform.rotation = Quaternion.Euler(44f, -15f, 0f);

            // Global Volume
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

            // Cinemachine Isometric Camera Rig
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

            // Water Surface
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

            // Tap Ripple Indicator (reusable single ground ring)
            var rippleGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rippleGo.name = "TapRipple";
            Object.DestroyImmediate(rippleGo.GetComponent<Collider>());
            rippleGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var rippleMr = rippleGo.GetComponent<MeshRenderer>();
            rippleMr.sharedMaterial = loadedRingMat;
            rippleMr.shadowCastingMode = ShadowCastingMode.Off;
            rippleMr.receiveShadows = false;
            var tapRipple = rippleGo.AddComponent<TapRippleIndicator>();
            var rSo = new SerializedObject(tapRipple);
            rSo.FindProperty("ringRenderer").objectReferenceValue = rippleMr;
            rSo.ApplyModifiedPropertiesWithoutUndo();
            rippleGo.SetActive(false);

            // Core Systems Root
            var sysGo = new GameObject("Systems");
            var levelLoader = sysGo.AddComponent<LevelLoader>();
            levelLoader.ConfigureAssets(palettes, overrides);
            var haptics = sysGo.AddComponent<HapticsManager>();
            var playerCtrl = sysGo.AddComponent<PlayerController>();
            var inputHandler = sysGo.AddComponent<InputHandler>();
            inputHandler.Configure(inputActions, cam);
            var gameManager = sysGo.AddComponent<GameManager>();

            // Level Visual Builder
            var builderGo = new GameObject("LevelVisuals");
            var visualBuilder = builderGo.AddComponent<LevelVisualBuilder>();
            visualBuilder.ConfigureReferences(
                stonePrefab, pillarPrefab, raftPrefab, goalPrefab, playerPrefab,
                builderGo.transform, waterCtrl, isoCam, sun, volume,
                skyboxMat, stoneMat, pillarMat, waterMat, raftMat, ropeMat, goalGlowMat);

            // EventSystem (New Input System)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            var uiModule = esGo.AddComponent<InputSystemUIInputModule>();
            if (inputActions != null)
                uiModule.actionsAsset = inputActions;

            // Minimal Portrait HUD Canvas
            var loadedPill = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexturesDir}/UI_RoundedPill.png");
            var loadedCircle = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexturesDir}/UI_Circle.png");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            // Top-left level label
            Text levelText = CreateText(safeRt, "LevelLabel", "1  ·  First Step", uiFont, 34, TextAnchor.MiddleLeft,
                new Color(1f, 0.98f, 0.96f, 0.94f));
            var lvlRt = levelText.rectTransform;
            lvlRt.anchorMin = new Vector2(0f, 1f);
            lvlRt.anchorMax = new Vector2(0.7f, 1f);
            lvlRt.pivot = new Vector2(0f, 1f);
            lvlRt.anchoredPosition = new Vector2(44f, -44f);
            lvlRt.sizeDelta = new Vector2(0f, 70f);
            levelText.gameObject.AddComponent<Shadow>().effectColor = new Color(0.15f, 0.14f, 0.28f, 0.35f);

            // Top-right minimal Hint & Restart circular buttons
            Button hintBtn = CreateCircleButton(safeRt, "HintButton", "?", loadedCircle, uiFont, new Vector2(-148f, -44f));
            Button restartBtn = CreateCircleButton(safeRt, "RestartButton", "↻", loadedCircle, uiFont, new Vector2(-44f, -44f));

            // Vertical frosted glass Water Gauge on right side
            WaterGaugeUI gaugeUI = CreateWaterGauge(safeRt, loadedPill, loadedCircle);

            // Calm bottom hint toast
            var toastGo = new GameObject("HintToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            toastGo.transform.SetParent(safeRt, false);
            var toastRt = toastGo.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 0f);
            toastRt.anchorMax = new Vector2(0.5f, 0f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.anchoredPosition = new Vector2(0f, 84f);
            toastRt.sizeDelta = new Vector2(760f, 86f);
            var toastBg = toastGo.GetComponent<Image>();
            toastBg.sprite = loadedPill;
            toastBg.type = Image.Type.Sliced;
            toastBg.color = new Color(0.16f, 0.18f, 0.30f, 0.62f);
            var toastGroup = toastGo.GetComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            Text toastText = CreateText(toastRt, "ToastText", "", uiFont, 30, TextAnchor.MiddleCenter,
                new Color(1f, 0.98f, 0.94f, 0.96f));
            StretchFull(toastText.rectTransform, 24f, 8f);

            // Minimal Win Overlay Card
            var winGo = new GameObject("WinPanel", typeof(RectTransform), typeof(Image));
            winGo.transform.SetParent(safeRt, false);
            var winRt = winGo.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.14f);
            winRt.anchorMax = new Vector2(0.5f, 0.14f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(700f, 300f);
            var winBg = winGo.GetComponent<Image>();
            winBg.sprite = loadedPill;
            winBg.type = Image.Type.Sliced;
            winBg.color = new Color(0.17f, 0.18f, 0.31f, 0.86f);

            Text winTitle = CreateText(winRt, "WinTitle", "Temple Complete", uiFont, 44, TextAnchor.MiddleCenter,
                new Color(1f, 0.96f, 0.88f, 1f));
            winTitle.rectTransform.anchorMin = new Vector2(0f, 0.65f);
            winTitle.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            StretchMarginsZero(winTitle.rectTransform);

            Text winDetail = CreateText(winRt, "WinDetail", "★★★   4 / 4 moves", uiFont, 30, TextAnchor.MiddleCenter,
                new Color(1f, 0.88f, 0.62f, 1f));
            winDetail.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            winDetail.rectTransform.anchorMax = new Vector2(1f, 0.66f);
            StretchMarginsZero(winDetail.rectTransform);

            Button replayBtn = CreatePillButton(winRt, "ReplayButton", "Replay", loadedPill, uiFont,
                new Color(1f, 1f, 1f, 0.18f), new Vector2(-150f, -72f), new Vector2(250f, 82f));
            Button nextBtn = CreatePillButton(winRt, "NextButton", "Next", loadedPill, uiFont,
                new Color(0.45f, 0.82f, 0.80f, 0.92f), new Vector2(150f, -72f), new Vector2(250f, 82f));
            winGo.SetActive(false);

            // Wire Hint and Restart buttons cleanly via UnityEditor persistent listeners.
            UnityEditor.Events.UnityEventTools.AddPersistentListener(hintBtn.onClick, gameManager.RequestHint);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(restartBtn.onClick, gameManager.RestartLevel);

            gameManager.ConfigureReferences(
                levelLoader, visualBuilder, playerCtrl, inputHandler, gaugeUI, tapRipple, haptics,
                levelText, toastGroup, toastText, winGo, winDetail, nextBtn, replayBtn);

            // Set camera & Dusk Lilac palette cleanly WITHOUT baking orphan tiles/characters into the saved scene!
            // GameManager.Start() spawns the active level cleanly at PlayMode entry (zero duplicates).
            if (palettes.Length > 0)
            {
                WorldPaletteSO launchPalette = palettes[0];
                for (int i = 0; i < palettes.Length; i++)
                {
                    if (palettes[i] != null && palettes[i].paletteId == "dusk_lilac")
                    {
                        launchPalette = palettes[i];
                        break;
                    }
                }
                visualBuilder.ApplyPalette(launchPalette);
                waterCtrl.SetWaterLevelImmediate(0);
                isoCam.FrameGrid(4, 3, animateZoomIn: false);
                pivotGo.transform.rotation = Quaternion.Euler(35.264f, 45f, 0f);
                camGo.transform.position = vcamGo.transform.position;
                camGo.transform.rotation = vcamGo.transform.rotation;
                cam.orthographicSize = isoCam.TargetOrthoSize;
                gaugeUI.SetRangeAndLevel(0, 3, 0, immediate: true);
                levelText.text = "1  ·  First Step";
                EditorUtility.SetDirty(skyboxMat);
                EditorUtility.SetDirty(stoneMat);
                EditorUtility.SetDirty(pillarMat);
                EditorUtility.SetDirty(waterMat);
                EditorUtility.SetDirty(raftMat);
                EditorUtility.SetDirty(ropeMat);
                EditorUtility.SetDirty(goalGlowMat);
                AssetDatabase.SaveAssets();
            }

            EditorSceneManager.SaveScene(scene, GameScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(GameScenePath, true)
            };

            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Built playable Phase 4 Game.unity scene and set as build scene 0.");
        }

        private static WaterGaugeUI CreateWaterGauge(RectTransform parent, Sprite pill, Sprite circle)
        {
            var container = new GameObject("WaterGauge", typeof(RectTransform), typeof(WaterGaugeUI));
            container.transform.SetParent(parent, false);
            var contRt = container.GetComponent<RectTransform>();
            contRt.anchorMin = new Vector2(1f, 0.5f);
            contRt.anchorMax = new Vector2(1f, 0.5f);
            contRt.pivot = new Vector2(1f, 0.5f);
            contRt.anchoredPosition = new Vector2(-42f, -10f);
            contRt.sizeDelta = new Vector2(116f, 540f);

            // Outer glass tube backing
            var tubeBg = new GameObject("GlassTube", typeof(RectTransform), typeof(Image));
            tubeBg.transform.SetParent(contRt, false);
            var tubeRt = tubeBg.GetComponent<RectTransform>();
            StretchFull(tubeRt, 22f, 20f);
            var tubeImg = tubeBg.GetComponent<Image>();
            tubeImg.sprite = pill;
            tubeImg.type = Image.Type.Sliced;
            tubeImg.color = new Color(0.95f, 0.98f, 1f, 0.24f);
            tubeImg.raycastTarget = true;

            // Inner track mask area
            var trackGo = new GameObject("FillTrack", typeof(RectTransform), typeof(Mask), typeof(Image));
            trackGo.transform.SetParent(tubeRt, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            StretchFull(trackRt, 8f, 10f);
            var maskImg = trackGo.GetComponent<Image>();
            maskImg.sprite = pill;
            maskImg.type = Image.Type.Sliced;
            maskImg.color = new Color(0.14f, 0.24f, 0.36f, 0.28f);
            trackGo.GetComponent<Mask>().showMaskGraphic = true;

            // Animated teal water fill
            var fillGo = new GameObject("WaterFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackRt, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 0.35f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0.38f, 0.82f, 0.82f, 0.84f);
            fillImg.raycastTarget = false;

            // 4 snap marks (0..3)
            var marks = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float norm = Mathf.Lerp(0.14f, 0.94f, i / 3f);
                var markGo = new GameObject($"SnapMark_{i}", typeof(RectTransform), typeof(Image));
                markGo.transform.SetParent(tubeRt, false);
                var mRt = markGo.GetComponent<RectTransform>();
                mRt.anchorMin = new Vector2(0f, norm);
                mRt.anchorMax = new Vector2(1f, norm);
                mRt.offsetMin = new Vector2(16f, -2f);
                mRt.offsetMax = new Vector2(-16f, 2f);
                var mImg = markGo.GetComponent<Image>();
                mImg.color = new Color(1f, 1f, 1f, 0.85f);
                mImg.raycastTarget = false;
                marks[i] = mImg;
            }

            // Luminous pearl drag handle
            var handleGo = new GameObject("GaugeHandle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(trackRt, false);
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.anchorMin = new Vector2(0.5f, 0.35f);
            handleRt.anchorMax = new Vector2(0.5f, 0.35f);
            handleRt.sizeDelta = new Vector2(44f, 44f);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = circle;
            handleImg.color = new Color(1f, 0.99f, 0.96f, 0.96f);
            handleImg.raycastTarget = false;
            handleGo.AddComponent<Shadow>().effectColor = new Color(0.10f, 0.22f, 0.32f, 0.35f);

            var gaugeUI = container.GetComponent<WaterGaugeUI>();
            gaugeUI.ConfigureReferences(trackRt, fillRt, handleRt, contRt, fillImg, marks, handleImg);
            return gaugeUI;
        }

        private static Button CreateCircleButton(RectTransform parent, string name, string glyph, Sprite circle, Font font, Vector2 topRightPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = topRightPos;
            rt.sizeDelta = new Vector2(82f, 82f);

            var img = go.GetComponent<Image>();
            img.sprite = circle;
            img.color = new Color(0.96f, 0.98f, 1f, 0.28f);

            Text label = CreateText(rt, "Label", glyph, font, 38, TextAnchor.MiddleCenter, Color.white);
            StretchFull(label.rectTransform, 0f, 0f);
            return go.GetComponent<Button>();
        }

        private static Button CreatePillButton(RectTransform parent, string name, string text, Sprite pill, Font font, Color bgColor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = pill;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Text label = CreateText(rt, "Label", text, font, 32, TextAnchor.MiddleCenter, Color.white);
            StretchFull(label.rectTransform, 10f, 4f);
            return go.GetComponent<Button>();
        }

        private static Text CreateText(RectTransform parent, string name, string content, Font font, int fontSize, TextAnchor align, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            return t;
        }

        private static void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void StretchMarginsZero(RectTransform rt)
        {
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static T LoadPrefabComponent<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static T[] LoadAllAssetsOfType<T>(string folder) where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            System.Array.Sort(guids);
            var list = new System.Collections.Generic.List<T>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) list.Add(asset);
            }
            return list.ToArray();
        }

        private static Sprite CreateOrLoadRoundedRectSprite(string path, int w, int h, int radius, bool sliced)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, radius, w - 1 - radius);
                    float cy = Mathf.Clamp(y, radius, h - 1 - radius);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D CreateOrLoadRingTexture(string path, int size)
        {
            if (!File.Exists(path))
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
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(ring * ring * 255f));
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
