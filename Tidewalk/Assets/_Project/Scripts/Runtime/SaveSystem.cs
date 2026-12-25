using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tidewalk.Runtime
{
    [Serializable]
    public class LevelProgressEntry
    {
        public string levelId;
        public int bestStars; // 1..3
        public int bestMoves;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int lastPlayedLevel = 0;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.80f;
        public bool isMuted = false;
        public bool hapticsEnabled = true;
        public List<LevelProgressEntry> completedLevels = new List<LevelProgressEntry>();
    }

    /// <summary>
    /// JSON + PlayerPrefs backed auto-save system for progress, stars, unlocked worlds, and settings.
    /// Safe across iOS, Android, and Editor with clean reset support.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        public const string PlayerPrefsKey = "Tidewalk_SaveData_v1";
        public const int CompletedRequiredToUnlockNextWorld = 10;

        [SerializeField] private bool useDiskFile = true;

        private SaveData _data = new SaveData();
        private readonly Dictionary<string, LevelProgressEntry> _lookup = new Dictionary<string, LevelProgressEntry>();
        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "tidewalk_save.json");

        public SaveData Data => _data;
        public bool UseDiskFile { get => useDiskFile; set => useDiskFile = value; }
        public event Action OnProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Load();
        }

        public void Load()
        {
            string json = null;

            if (useDiskFile && File.Exists(SaveFilePath))
            {
                try
                {
                    json = File.ReadAllText(SaveFilePath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSystem] Disk read failed, falling back to PlayerPrefs: {ex.Message}");
                }
            }

            if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(PlayerPrefsKey))
                json = PlayerPrefs.GetString(PlayerPrefsKey);

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                    if (loaded != null)
                        _data = loaded;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSystem] Corrupt save JSON, resetting defaults: {ex.Message}");
                    _data = new SaveData();
                }
            }
            else
            {
                _data = new SaveData();
            }

            if (_data.completedLevels == null)
                _data.completedLevels = new List<LevelProgressEntry>();

            RebuildLookup();
        }

        public void Save()
        {
            string json = JsonUtility.ToJson(_data, true);
            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();

            if (useDiskFile)
            {
                try
                {
                    File.WriteAllText(SaveFilePath, json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSystem] Disk write failed (PlayerPrefs copy retained): {ex.Message}");
                }
            }
        }

        public void RecordLevelWin(string levelId, int actions, int parMoves, int globalLevelIndex)
        {
            if (string.IsNullOrEmpty(levelId)) return;
            int stars = ComputeStars(actions, parMoves);

            if (_lookup.TryGetValue(levelId, out LevelProgressEntry existing))
            {
                if (stars > existing.bestStars) existing.bestStars = stars;
                if (existing.bestMoves <= 0 || actions < existing.bestMoves) existing.bestMoves = actions;
            }
            else
            {
                var entry = new LevelProgressEntry
                {
                    levelId = levelId,
                    bestStars = stars,
                    bestMoves = actions
                };
                _data.completedLevels.Add(entry);
                _lookup[levelId] = entry;
            }

            // Advance lastPlayedLevel to the next level (capped only by campaign length at load time).
            _data.lastPlayedLevel = Mathf.Max(_data.lastPlayedLevel, globalLevelIndex + 1);
            Save();
            OnProgressChanged?.Invoke();
        }

        public void SetLastPlayedLevel(int globalIndex)
        {
            _data.lastPlayedLevel = Mathf.Max(0, globalIndex);
            Save();
        }

        public void SetAudioSettings(float musicVol, float sfxVol, bool muted)
        {
            _data.musicVolume = Mathf.Clamp01(musicVol);
            _data.sfxVolume = Mathf.Clamp01(sfxVol);
            _data.isMuted = muted;
            Save();
        }

        public void SetHapticsEnabled(bool enabled)
        {
            _data.hapticsEnabled = enabled;
            Save();
        }

        public void ResetAllProgress()
        {
            float m = _data.musicVolume;
            float s = _data.sfxVolume;
            bool muted = _data.isMuted;
            bool haptics = _data.hapticsEnabled;

            _data = new SaveData
            {
                musicVolume = m,
                sfxVolume = s,
                isMuted = muted,
                hapticsEnabled = haptics
            };
            RebuildLookup();
            Save();
            OnProgressChanged?.Invoke();
        }

        public int GetStars(string levelId)
        {
            return (!string.IsNullOrEmpty(levelId) && _lookup.TryGetValue(levelId, out var e)) ? e.bestStars : 0;
        }

        public bool IsCompleted(string levelId) => GetStars(levelId) > 0;

        public int GetWorldCompletedCount(string[] levelIds)
        {
            if (levelIds == null) return 0;
            int count = 0;
            for (int i = 0; i < levelIds.Length; i++)
                if (IsCompleted(levelIds[i])) count++;
            return count;
        }

        public int GetWorldStars(string[] levelIds)
        {
            if (levelIds == null) return 0;
            int total = 0;
            for (int i = 0; i < levelIds.Length; i++)
                total += GetStars(levelIds[i]);
            return total;
        }

        public bool IsWorldUnlocked(int worldIndex, Tidewalk.Core.CampaignManifest manifest)
        {
            if (worldIndex <= 0) return true;
            if (manifest?.worlds == null || worldIndex >= manifest.worlds.Length) return false;

            var prev = manifest.worlds[worldIndex - 1];
            return GetWorldCompletedCount(prev.levelIds) >= CompletedRequiredToUnlockNextWorld;
        }

        public static int ComputeStars(int actions, int parMoves)
        {
            if (actions <= parMoves) return 3;
            if (actions <= parMoves + 2) return 2;
            return 1;
        }

        private void RebuildLookup()
        {
            _lookup.Clear();
            for (int i = 0; i < _data.completedLevels.Count; i++)
            {
                var entry = _data.completedLevels[i];
                if (entry != null && !string.IsNullOrEmpty(entry.levelId))
                    _lookup[entry.levelId] = entry;
            }
        }
    }
}
