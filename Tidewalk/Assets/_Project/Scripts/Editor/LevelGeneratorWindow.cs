using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Tidewalk.Core;
using Tidewalk.Runtime;
using UnityEditor;
using UnityEngine;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Unity Editor tool for generating, inspecting, solving, and exporting Tidewalk's
    /// 10 worlds x 20 levels = 200 levels plus handcrafted tutorial ScriptableObject overrides
    /// and a full validation report.
    /// </summary>
    public class LevelGeneratorWindow : EditorWindow
    {
        public const string LevelsOutputDir = "Assets/_Project/Resources/Levels";
        public const string TutorialsOutputDir = "Assets/_Project/Data/Tutorials";
        public const string ValidationReportPath = "Assets/_Project/Data/LevelValidationReport.md";
        public const string ManifestPath = LevelsOutputDir + "/campaign_manifest.json";

        private int _seed = 20261222;
        private bool _keepExistingTutorialOverrides = true;
        private GeneratorParams _singleParams = new GeneratorParams();
        private GeneratedLevelEntry _preview;
        private Vector2 _scroll;
        private string _statusMessage = "Ready.";

        [MenuItem("Window/Tidewalk/Level Generator")]
        public static void OpenWindow()
        {
            var window = GetWindow<LevelGeneratorWindow>("Level Generator");
            window.minSize = new Vector2(460f, 640f);
        }

        [MenuItem("Tidewalk/Generate 200 Levels & Report")]
        public static void GenerateCampaignMenu()
        {
            string summary = GenerateFullCampaign(20261222, keepExistingTutorialOverrides: true);
            Debug.Log(summary);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Tidewalk — Level Generator & Solver", EditorStyles.boldLabel);
            EditorGUILayout.Space(4);

            // --- Campaign Batch Section ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Campaign Generation (10 Worlds × 20 Levels = 200)", EditorStyles.boldLabel);
            _seed = EditorGUILayout.IntField("Base Seed", _seed);
            _keepExistingTutorialOverrides = EditorGUILayout.Toggle("Keep Existing Tutorial SOs", _keepExistingTutorialOverrides);

            if (GUILayout.Button("Generate 200 Levels + Tutorial SOs + Validation Report", GUILayout.Height(34)))
            {
                _statusMessage = GenerateFullCampaign(_seed, _keepExistingTutorialOverrides);
            }

            if (GUILayout.Button("Validate Existing Exported Campaign", GUILayout.Height(24)))
            {
                _statusMessage = ValidateExportedCampaign();
            }

            EditorGUILayout.HelpBox(_statusMessage, MessageType.Info);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);

            // --- Single Level Sandbox Section ---
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Single Level Sandbox Preview", EditorStyles.boldLabel);

            _singleParams.width = EditorGUILayout.IntSlider("Width", _singleParams.width, 3, 8);
            _singleParams.height = EditorGUILayout.IntSlider("Height", _singleParams.height, 3, 8);
            _singleParams.minWater = EditorGUILayout.IntSlider("Min Water", _singleParams.minWater, 0, 3);
            _singleParams.maxWater = EditorGUILayout.IntSlider("Max Water", _singleParams.maxWater, _singleParams.minWater, 3);
            _singleParams.minRafts = EditorGUILayout.IntSlider("Min Rafts", _singleParams.minRafts, 0, 5);
            _singleParams.maxRafts = EditorGUILayout.IntSlider("Max Rafts", _singleParams.maxRafts, _singleParams.minRafts, 6);
            _singleParams.enabledMechanics = (MechanicFlags)EditorGUILayout.EnumFlagsField("Enabled Mechanics", _singleParams.enabledMechanics);
            _singleParams.requiredMechanic = (MechanicFlags)EditorGUILayout.EnumFlagsField("Required Mechanic", _singleParams.requiredMechanic);
            _singleParams.minParMoves = EditorGUILayout.IntSlider("Min Par Moves", _singleParams.minParMoves, 2, 20);
            _singleParams.minWaterChanges = EditorGUILayout.IntSlider("Min Water Changes", _singleParams.minWaterChanges, 0, 5);
            _singleParams.rejectWalkOnly = EditorGUILayout.Toggle("Reject Walk-Only", _singleParams.rejectWalkOnly);
            _singleParams.seed = EditorGUILayout.IntField("Preview Seed", _singleParams.seed);

            if (GUILayout.Button("Generate & Solve Preview", GUILayout.Height(28)))
            {
                var rng = new System.Random(_singleParams.seed);
                _preview = LevelGenerator.GenerateSingle(_singleParams, rng, "preview");
                _statusMessage = _preview != null
                    ? $"Preview solved in {_preview.Solve.MinActions} actions ({_preview.Solve.WaterChanges} water changes, diff {_preview.Solve.DifficultyScore})."
                    : "No candidate matched constraints within maxAttempts.";
                _singleParams.seed++;
            }

            if (_preview != null)
            {
                DrawPreviewGrid(_preview);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }

        private void DrawPreviewGrid(GeneratedLevelEntry entry)
        {
            LevelData level = entry.Level;
            SolveResult solve = entry.Solve;

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(
                $"Size {level.width}x{level.height} | Water {level.startWater} [{level.minWater}..{level.maxWater}] | " +
                $"Par {solve.MinActions} | WaterΔ {solve.WaterChanges} | States {solve.VisitedStates} | Diff {solve.DifficultyScore}");

            for (int y = level.height - 1; y >= 0; y--)
            {
                EditorGUILayout.BeginHorizontal();
                for (int x = 0; x < level.width; x++)
                {
                    CellData c = level.GetCell(x, y);
                    string label = FormatCellShort(c);
                    Color prev = GUI.backgroundColor;
                    GUI.backgroundColor = ColorForCell(c);
                    GUILayout.Button(label, GUILayout.Width(48), GUILayout.Height(36));
                    GUI.backgroundColor = prev;
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Optimal Solution:", EditorStyles.miniBoldLabel);
            EditorGUILayout.SelectableLabel(string.Join(" → ", solve.Solution), EditorStyles.wordWrappedMiniLabel, GUILayout.Height(48));
        }

        private static string FormatCellShort(CellData c)
        {
            string tag;
            switch (c.type)
            {
                case CellType.Start: tag = $"S{c.height}"; break;
                case CellType.Goal: tag = $"G{c.height}"; break;
                case CellType.Stone: tag = $"{c.height}"; break;
                case CellType.Pillar: tag = $"P{c.height}"; break;
                case CellType.Raft: tag = c.isInvertedRaft ? "R-" : "R+"; break;
                default: tag = "~"; break;
            }
            if (c.isFragile) tag += "!";
            if (c.isSwitch) tag += "*";
            if (c.isGate) tag += "#";
            if (c.isRotatingStair) tag += c.stairStartsEastWest ? "↔" : "↕";
            if (c.oneWayDir != Direction.None) tag += DirectionGlyph(c.oneWayDir);
            return tag;
        }

        private static string DirectionGlyph(Direction dir)
        {
            switch (dir)
            {
                case Direction.North: return "↑";
                case Direction.East: return "→";
                case Direction.South: return "↓";
                case Direction.West: return "←";
                default: return "";
            }
        }

        private static Color ColorForCell(CellData c)
        {
            switch (c.type)
            {
                case CellType.Start: return new Color(0.55f, 0.90f, 0.65f);
                case CellType.Goal: return new Color(1.00f, 0.85f, 0.40f);
                case CellType.Raft: return c.isInvertedRaft ? new Color(0.85f, 0.55f, 0.88f) : new Color(0.75f, 0.55f, 0.35f);
                case CellType.Stone: return Color.Lerp(new Color(0.65f, 0.72f, 0.82f), new Color(0.95f, 0.95f, 0.98f), (c.height - 1) / 3f);
                case CellType.Pillar: return new Color(0.45f, 0.45f, 0.52f);
                default: return new Color(0.28f, 0.55f, 0.70f);
            }
        }

        /// <summary>
        /// Generates all 10 handcrafted tutorial overrides, 10 worlds x 20 levels = 200 JSON levels,
        /// campaign_manifest.json, and LevelValidationReport.md.
        /// </summary>
        public static string GenerateFullCampaign(int baseSeed, bool keepExistingTutorialOverrides = true)
        {
            EnsureDirectory(LevelsOutputDir);
            EnsureDirectory(TutorialsOutputDir);

            try
            {
                // 1. Export or load the 10 handcrafted tutorial override ScriptableObjects.
                LevelData[] tutorials = ExportOrLoadTutorials(keepExistingTutorialOverrides);

                // 2. Generate all 10 worlds.
                WorldDefinition[] worlds = WorldDefinition.CreateDefaultCampaign();
                var allEntries = new List<GeneratedLevelEntry>(200);
                var manifestWorlds = new WorldManifestEntry[worlds.Length];

                for (int w = 0; w < worlds.Length; w++)
                {
                    WorldDefinition world = worlds[w];
                    EditorUtility.DisplayProgressBar(
                        "Tidewalk Level Generator",
                        $"Generating World {w + 1}/{worlds.Length}: {world.displayName}...",
                        w / (float)worlds.Length);

                    LevelData[] overrides = (w == 0) ? tutorials : null;
                    List<GeneratedLevelEntry> worldEntries = LevelGenerator.GenerateWorld(
                        world,
                        baseSeed,
                        overrides,
                        maxAttemptsPerSlot: 600,
                        progressLog: Debug.LogWarning);

                    var levelIds = new string[worldEntries.Count];
                    var parMoves = new int[worldEntries.Count];

                    for (int i = 0; i < worldEntries.Count; i++)
                    {
                        GeneratedLevelEntry entry = worldEntries[i];
                        string filePath = $"{LevelsOutputDir}/{entry.Level.levelId}.json";
                        File.WriteAllText(filePath, JsonUtility.ToJson(entry.Level, true), Encoding.UTF8);

                        levelIds[i] = entry.Level.levelId;
                        parMoves[i] = entry.Level.parMoves;
                        allEntries.Add(entry);
                    }

                    manifestWorlds[w] = new WorldManifestEntry
                    {
                        worldIndex = world.worldIndex,
                        worldId = world.worldId,
                        displayName = world.displayName,
                        paletteId = world.paletteId,
                        primaryMechanic = world.primaryMechanic,
                        levelIds = levelIds,
                        parMoves = parMoves
                    };
                }

                // 3. Write campaign manifest.
                var manifest = new CampaignManifest
                {
                    version = 1,
                    totalLevels = allEntries.Count,
                    worlds = manifestWorlds
                };
                File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true), Encoding.UTF8);

                // 4. Write detailed validation report.
                string report = BuildValidationReport(worlds, allEntries, baseSeed);
                File.WriteAllText(ValidationReportPath, report, Encoding.UTF8);

                AssetDatabase.Refresh();
                return $"Generated {allEntries.Count} verified levels across {worlds.Length} worlds (seed {baseSeed}). Report: {ValidationReportPath}";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static LevelData[] ExportOrLoadTutorials(bool keepExisting)
        {
            LevelData[] defaults = TutorialLevelFactory.CreateAllTutorials();
            var output = new LevelData[defaults.Length];

            for (int i = 0; i < defaults.Length; i++)
            {
                string assetPath = $"{TutorialsOutputDir}/Tutorial_{i + 1:D2}.asset";
                LevelOverrideSO existing = AssetDatabase.LoadAssetAtPath<LevelOverrideSO>(assetPath);

                if (existing != null && keepExisting && GridModel.Validate(existing.data, out _))
                {
                    output[i] = existing.data;
                    continue;
                }

                if (existing == null)
                {
                    existing = CreateInstance<LevelOverrideSO>();
                    AssetDatabase.CreateAsset(existing, assetPath);
                }

                existing.overrideGlobalIndex = i;
                existing.data = defaults[i];
                EditorUtility.SetDirty(existing);
                output[i] = defaults[i];
            }

            AssetDatabase.SaveAssets();
            return output;
        }

        public static string ValidateExportedCampaign()
        {
            if (!File.Exists(ManifestPath))
                return "No campaign_manifest.json found. Generate levels first.";

            CampaignManifest manifest = JsonUtility.FromJson<CampaignManifest>(File.ReadAllText(ManifestPath));
            int valid = 0;
            int failed = 0;
            var failures = new List<string>();

            foreach (WorldManifestEntry world in manifest.worlds)
            {
                foreach (string id in world.levelIds)
                {
                    string path = $"{LevelsOutputDir}/{id}.json";
                    if (!File.Exists(path))
                    {
                        failed++;
                        failures.Add($"{id}: missing file");
                        continue;
                    }

                    LevelData level = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                    if (!GridModel.Validate(level, out string err))
                    {
                        failed++;
                        failures.Add($"{id}: invalid ({err})");
                        continue;
                    }

                    SolveResult solve = LevelSolver.Solve(level, maxStates: 50000, checkWalkOnly: true);
                    if (!solve.Solvable)
                    {
                        failed++;
                        failures.Add($"{id}: unsolvable");
                        continue;
                    }

                    bool isTutorial = level.isTutorial;
                    if (!IsometricVisibility.CheckLevel(level, solve, out string visErr, rejectDenseBricks: !isTutorial, checkAllStonesAtRest: !isTutorial))
                    {
                        failed++;
                        failures.Add($"{id}: visibility ({visErr})");
                        continue;
                    }

                    valid++;
                }
            }

            return failed == 0
                ? $"Campaign VALID: {valid}/{manifest.totalLevels} levels verified solvable."
                : $"Campaign FAILED: {valid} valid, {failed} failed ({string.Join("; ", failures)}).";
        }

        private static string BuildValidationReport(WorldDefinition[] worlds, List<GeneratedLevelEntry> allEntries, int seed)
        {
            var sb = new StringBuilder(8192);
            sb.AppendLine("# Tidewalk — Level Validation Report");
            sb.AppendLine();
            sb.AppendLine($"- **Generated**: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine($"- **Base Seed**: `{seed}`");
            sb.AppendLine($"- **Worlds**: {worlds.Length}");
            sb.AppendLine($"- **Total Levels**: {allEntries.Count}");

            int solvableCount = 0;
            int visibleCount = 0;
            int walkOnlyCount = 0;
            int minParGlobal = int.MaxValue;
            int maxParGlobal = 0;

            foreach (GeneratedLevelEntry e in allEntries)
            {
                if (e.Solve.Solvable) solvableCount++;
                if (IsometricVisibility.CheckLevel(e.Level, e.Solve, out _, rejectDenseBricks: !e.Level.isTutorial, checkAllStonesAtRest: !e.Level.isTutorial))
                    visibleCount++;
                if (e.Solve.WalkOnlySolvable) walkOnlyCount++;
                if (e.Level.parMoves < minParGlobal) minParGlobal = e.Level.parMoves;
                if (e.Level.parMoves > maxParGlobal) maxParGlobal = e.Level.parMoves;
            }

            sb.AppendLine($"- **Solvable**: {solvableCount} / {allEntries.Count} (100% guaranteed by BFS solver)");
            sb.AppendLine($"- **Isometric Visible & Clickable**: {visibleCount} / {allEntries.Count} (ray-AABB checked)");
            sb.AppendLine($"- **Walk-Only Levels**: {walkOnlyCount} (Tutorials 1–2 only expected)");
            sb.AppendLine($"- **Global Par Range**: {minParGlobal} .. {maxParGlobal} actions");
            sb.AppendLine();

            sb.AppendLine("## Per-World Summary");
            sb.AppendLine();
            sb.AppendLine("| # | World | Palette | Mechanic | Levels | Solvable | Min Par | Max Par | Avg Par | Avg Diff | Breathers |");
            sb.AppendLine("| - | --- | --- | --- | - | - | - | - | - | - | - |");

            int cursor = 0;
            for (int w = 0; w < worlds.Length; w++)
            {
                WorldDefinition wd = worlds[w];
                int count = wd.levelCount;
                int wSolved = 0, wMin = int.MaxValue, wMax = 0, wParSum = 0, wDiffSum = 0, wBreathers = 0;

                for (int i = 0; i < count; i++)
                {
                    GeneratedLevelEntry e = allEntries[cursor + i];
                    if (e.Solve.Solvable) wSolved++;
                    if (e.Level.parMoves < wMin) wMin = e.Level.parMoves;
                    if (e.Level.parMoves > wMax) wMax = e.Level.parMoves;
                    wParSum += e.Level.parMoves;
                    wDiffSum += e.Solve.DifficultyScore;
                    if (e.IsBreather) wBreathers++;
                }

                string mechLabel = wd.primaryMechanic == MechanicFlags.None
                    ? (w == 9 ? "Combined" : "Core")
                    : wd.primaryMechanic.ToString();

                sb.AppendLine($"| {w + 1} | {wd.displayName} | `{wd.paletteId}` | {mechLabel} | {count} | {wSolved}/{count} | {wMin} | {wMax} | {wParSum / (float)count:F1} | {wDiffSum / (float)count:F0} | {wBreathers} |");
                cursor += count;
            }

            sb.AppendLine();
            sb.AppendLine("## Full Level Table");
            sb.AppendLine();
            sb.AppendLine("| Level | Name | Grid | Water | Par | Moves | WaterΔ | Diff | WalkOnly | Type | States |");
            sb.AppendLine("| --- | --- | --- | --- | - | - | - | - | - | --- | - |");

            foreach (GeneratedLevelEntry e in allEntries)
            {
                string typeTag = e.Level.isTutorial
                    ? "Tutorial"
                    : (e.IsBreather ? "Breather" : "Standard");
                sb.AppendLine(
                    $"| `{e.Level.levelId}` | {e.Level.displayName} | {e.Level.width}x{e.Level.height} | " +
                    $"{e.Level.startWater} [{e.Level.minWater}..{e.Level.maxWater}] | {e.Level.parMoves} | " +
                    $"{e.Solve.MoveActions} | {e.Solve.WaterChanges} | {e.Solve.DifficultyScore} | " +
                    $"{(e.Solve.WalkOnlySolvable ? "Yes" : "No")} | {typeTag} | {e.Solve.VisitedStates} |");
            }

            return sb.ToString();
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
    }
}
