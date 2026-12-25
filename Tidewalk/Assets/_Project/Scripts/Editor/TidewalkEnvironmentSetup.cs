using Tidewalk.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tidewalk.Editor
{
    /// <summary>
    /// Attaches the procedural EnvironmentDecorator sanctuary (distant temples, arches,
    /// floating monoliths, cypress outcrops, drifting mist ribbons, lotus pads, and glowing lanterns)
    /// cleanly to Game.unity without modifying existing gameplay or UI hierarchies.
    /// </summary>
    public static class TidewalkEnvironmentSetup
    {
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Tidewalk/Enhance Environment Aesthetics")]
        public static void AttachDecorator()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            var gm = Object.FindAnyObjectByType<GameManager>();
            var wc = Object.FindAnyObjectByType<WaterController>();
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Stone.mat");
            var pillarMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Pillar.mat");
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/FX_SoftGlow.png");

            if (gm == null || wc == null)
            {
                Debug.LogError("[Tidewalk] Game.unity missing GameManager or WaterController.");
                return;
            }

            var old = GameObject.Find("EnvironmentSanctuary");
            if (old != null) Object.DestroyImmediate(old);

            var go = new GameObject("EnvironmentSanctuary");
            var decorator = go.AddComponent<EnvironmentDecorator>();
            decorator.Configure(gm, wc, stoneMat, pillarMat, glowTex);
            EditorUtility.SetDirty(decorator);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[Tidewalk] Attached EnvironmentDecorator sanctuary to Game.unity.");
        }
    }
}
