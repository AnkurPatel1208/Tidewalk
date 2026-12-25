using NUnit.Framework;
using Tidewalk.Core;
using Tidewalk.Runtime;
using UnityEngine;

namespace Tidewalk.Tests.EditMode
{
    [TestFixture]
    public class SaveSystemTests
    {
        [Test]
        public void ComputeStars_Awards3ForParOrUnder_2ForWithinTwo_1Otherwise()
        {
            Assert.AreEqual(3, SaveSystem.ComputeStars(4, 4));
            Assert.AreEqual(3, SaveSystem.ComputeStars(3, 4));
            Assert.AreEqual(2, SaveSystem.ComputeStars(5, 4));
            Assert.AreEqual(2, SaveSystem.ComputeStars(6, 4));
            Assert.AreEqual(1, SaveSystem.ComputeStars(7, 4));
            Assert.AreEqual(1, SaveSystem.ComputeStars(20, 4));
        }

        [Test]
        public void SaveData_JsonRoundTripsProgressAndSettings()
        {
            var original = new SaveData
            {
                lastPlayedLevel = 14,
                musicVolume = 0.42f,
                sfxVolume = 0.77f,
                isMuted = true,
                hapticsEnabled = false
            };
            original.completedLevels.Add(new LevelProgressEntry { levelId = "w01_l01", bestStars = 3, bestMoves = 3 });
            original.completedLevels.Add(new LevelProgressEntry { levelId = "w01_l03", bestStars = 2, bestMoves = 7 });

            string json = JsonUtility.ToJson(original);
            SaveData loaded = JsonUtility.FromJson<SaveData>(json);

            Assert.AreEqual(14, loaded.lastPlayedLevel);
            Assert.AreEqual(0.42f, loaded.musicVolume, 0.001f);
            Assert.AreEqual(0.77f, loaded.sfxVolume, 0.001f);
            Assert.IsTrue(loaded.isMuted);
            Assert.IsFalse(loaded.hapticsEnabled);
            Assert.AreEqual(2, loaded.completedLevels.Count);
            Assert.AreEqual("w01_l03", loaded.completedLevels[1].levelId);
            Assert.AreEqual(2, loaded.completedLevels[1].bestStars);
        }

        [Test]
        public void IsWorldUnlocked_RequiresThresholdInPreviousWorld()
        {
            var go = new GameObject("TempSave");
            try
            {
                var save = go.AddComponent<SaveSystem>();
                save.UseDiskFile = false;
                save.ResetAllProgress();

                var manifest = new CampaignManifest
                {
                    worlds = new[]
                    {
                        new WorldManifestEntry { worldIndex = 0, levelIds = new[] { "a1","a2","a3","a4","a5","a6","a7","a8","a9","a10" } },
                        new WorldManifestEntry { worldIndex = 1, levelIds = new[] { "b1" } }
                    }
                };

                Assert.IsTrue(save.IsWorldUnlocked(0, manifest));
                Assert.IsFalse(save.IsWorldUnlocked(1, manifest));

                for (int i = 1; i <= 10; i++)
                    save.RecordLevelWin($"a{i}", 4, 4, i - 1);

                Assert.IsTrue(save.IsWorldUnlocked(1, manifest));
            }
            finally
            {
                PlayerPrefs.DeleteKey(SaveSystem.PlayerPrefsKey);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RecordLevelWin_PersistsLastPlayedLevelAcrossReload()
        {
            var go = new GameObject("TempSaveReload");
            try
            {
                var save = go.AddComponent<SaveSystem>();
                save.UseDiskFile = false;
                save.ResetAllProgress();
                save.RecordLevelWin("w01_l01", 3, 3, 0);
                save.RecordLevelWin("w01_l02", 7, 7, 1);

                // Simulate cold reload on a fresh SaveSystem instance.
                var save2 = go.AddComponent<SaveSystem>();
                save2.UseDiskFile = false;
                save2.Load();

                Assert.AreEqual(2, save2.Data.lastPlayedLevel);
                Assert.AreEqual(3, save2.GetStars("w01_l01"));
                Assert.AreEqual(3, save2.GetStars("w01_l02"));
            }
            finally
            {
                PlayerPrefs.DeleteKey(SaveSystem.PlayerPrefsKey);
                Object.DestroyImmediate(go);
            }
        }
    }
}
