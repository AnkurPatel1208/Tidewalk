using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// ScriptableObject wrapper used for handcrafted override levels (e.g. the 10 tutorial levels).
    /// Generated levels (1..200) are stored as JSON under Resources/Levels.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialLevel_01", menuName = "Tidewalk/Level Override", order = 10)]
    public class LevelOverrideSO : ScriptableObject
    {
        [Tooltip("Target slot index in the campaign that this handcrafted level overrides (0-based global index, e.g., 0..9 for World 1 tutorials).")]
        public int overrideGlobalIndex = -1;

        public LevelData data = LevelData.CreateEmpty(4, 4, "w01_l01");

        public string ToJson(bool prettyPrint = true) => JsonUtility.ToJson(data, prettyPrint);

        public void ApplyJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;

            JsonUtility.FromJsonOverwrite(json, data);
        }
    }
}
