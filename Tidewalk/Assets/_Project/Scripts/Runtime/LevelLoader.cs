using System;
using System.Collections.Generic;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Loads the campaign manifest, all 200 JSON levels from Resources/Levels,
    /// optional handcrafted LevelOverrideSO overrides, and world palettes.
    /// Zero hardcoding for 10 worlds: adding World 11+ works purely from manifest + palette list.
    /// </summary>
    public class LevelLoader : MonoBehaviour
    {
        public const string ManifestResourcePath = "Levels/campaign_manifest";
        public const string LevelsResourceFolder = "Levels/";

        [SerializeField] private WorldPaletteSO[] worldPalettes = Array.Empty<WorldPaletteSO>();
        [SerializeField] private LevelOverrideSO[] tutorialOverrides = Array.Empty<LevelOverrideSO>();

        private CampaignManifest _manifest;
        private readonly List<string> _flatLevelIds = new List<string>(220);
        private readonly List<int> _flatWorldIndices = new List<int>(220);
        private readonly Dictionary<int, LevelOverrideSO> _overrideByGlobalIndex = new Dictionary<int, LevelOverrideSO>();
        private readonly Dictionary<string, WorldPaletteSO> _paletteById = new Dictionary<string, WorldPaletteSO>();
        private bool _initialized;

        public CampaignManifest Manifest
        {
            get { EnsureInitialized(); return _manifest; }
        }

        public int TotalLevelCount
        {
            get { EnsureInitialized(); return _flatLevelIds.Count; }
        }

        public void ConfigureAssets(WorldPaletteSO[] palettes, LevelOverrideSO[] overrides)
        {
            worldPalettes = palettes ?? Array.Empty<WorldPaletteSO>();
            tutorialOverrides = overrides ?? Array.Empty<LevelOverrideSO>();
            _initialized = false;
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _flatLevelIds.Clear();
            _flatWorldIndices.Clear();
            _overrideByGlobalIndex.Clear();
            _paletteById.Clear();

            for (int i = 0; i < worldPalettes.Length; i++)
            {
                WorldPaletteSO p = worldPalettes[i];
                if (p != null && !string.IsNullOrEmpty(p.paletteId))
                    _paletteById[p.paletteId] = p;
            }

            for (int i = 0; i < tutorialOverrides.Length; i++)
            {
                LevelOverrideSO ov = tutorialOverrides[i];
                if (ov != null && ov.overrideGlobalIndex >= 0)
                    _overrideByGlobalIndex[ov.overrideGlobalIndex] = ov;
            }

            TextAsset manifestAsset = Resources.Load<TextAsset>(ManifestResourcePath);
            if (manifestAsset == null)
            {
                Debug.LogError($"[LevelLoader] Missing Resources/{ManifestResourcePath}.json. Run Tidewalk -> Generate 200 Levels & Report.");
                _manifest = new CampaignManifest();
                return;
            }

            _manifest = JsonUtility.FromJson<CampaignManifest>(manifestAsset.text);
            if (_manifest?.worlds == null) return;

            for (int w = 0; w < _manifest.worlds.Length; w++)
            {
                WorldManifestEntry entry = _manifest.worlds[w];
                if (entry?.levelIds == null) continue;
                for (int i = 0; i < entry.levelIds.Length; i++)
                {
                    _flatLevelIds.Add(entry.levelIds[i]);
                    _flatWorldIndices.Add(entry.worldIndex);
                }
            }
        }

        public bool TryLoadLevelByGlobalIndex(int globalIndex, out LevelData levelData, out WorldPaletteSO palette)
        {
            EnsureInitialized();
            levelData = null;
            palette = null;

            if (globalIndex < 0 || globalIndex >= _flatLevelIds.Count)
                return false;

            // Check handcrafted ScriptableObject override first.
            if (_overrideByGlobalIndex.TryGetValue(globalIndex, out LevelOverrideSO ov) && ov.data != null)
            {
                if (GridModel.Validate(ov.data, out _))
                {
                    levelData = ov.data;
                    palette = GetPaletteForWorld(levelData.worldIndex);
                    return true;
                }
            }

            string id = _flatLevelIds[globalIndex];
            TextAsset jsonAsset = Resources.Load<TextAsset>(LevelsResourceFolder + id);
            if (jsonAsset == null)
            {
                Debug.LogError($"[LevelLoader] Missing level JSON in Resources/{LevelsResourceFolder}{id}.json");
                return false;
            }

            levelData = JsonUtility.FromJson<LevelData>(jsonAsset.text);
            if (!GridModel.Validate(levelData, out string err))
            {
                Debug.LogError($"[LevelLoader] Level {id} failed validation: {err}");
                return false;
            }

            palette = GetPaletteForWorld(_flatWorldIndices[globalIndex]);
            return true;
        }

        public string GetLevelId(int globalIndex)
        {
            EnsureInitialized();
            return (globalIndex >= 0 && globalIndex < _flatLevelIds.Count) ? _flatLevelIds[globalIndex] : string.Empty;
        }

        public WorldPaletteSO GetPaletteForWorld(int worldIndex)
        {
            EnsureInitialized();
            if (_manifest?.worlds != null && worldIndex >= 0 && worldIndex < _manifest.worlds.Length)
            {
                string palId = _manifest.worlds[worldIndex].paletteId;
                if (!string.IsNullOrEmpty(palId) && _paletteById.TryGetValue(palId, out WorldPaletteSO byId))
                    return byId;
            }

            if (worldPalettes != null && worldPalettes.Length > 0)
                return worldPalettes[Mathf.Clamp(worldIndex, 0, worldPalettes.Length - 1)];

            return null;
        }
    }
}
