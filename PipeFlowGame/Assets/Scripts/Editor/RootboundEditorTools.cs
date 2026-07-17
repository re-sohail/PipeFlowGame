using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PipeFlow.Core;
using PipeFlow.Levels;

namespace PipeFlow.EditorTools
{
    /// <summary>
    /// Editor-only helpers for standing up the Rootbound shell. Kept out of runtime
    /// code (Editor folder) per project conventions — these are manual, human-run
    /// steps, not things that should execute in a build.
    /// </summary>
    public static class RootboundEditorTools
    {
        private const string TestLevelPath = "Assets/Scripts/Levels/TestLevel01.asset";
        private const string CatalogDir = "Assets/Levels";
        private const string CatalogPath = "Assets/Levels/LevelCatalog.asset";

        /// <summary>
        /// Creates a minimal LevelCatalog referencing the existing TestLevel01 three
        /// times, so the full flow (play → win → Next → next level) can be exercised
        /// in M1 before real level content exists. Re-run to reset it.
        /// </summary>
        [MenuItem("Rootbound/Create Starter Catalog")]
        public static void CreateStarterCatalog()
        {
            var testLevel = AssetDatabase.LoadAssetAtPath<LevelData>(TestLevelPath);
            if (testLevel == null)
            {
                Debug.LogError($"[Rootbound] Could not find {TestLevelPath}. " +
                               "Run 'PipeFlow/Build Test Level Asset' first, then try again.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(CatalogDir))
                AssetDatabase.CreateFolder("Assets", "Levels");

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            bool isNew = catalog == null;
            if (isNew) catalog = ScriptableObject.CreateInstance<LevelCatalog>();

            catalog.worlds = new[]
            {
                new LevelCatalog.World
                {
                    displayName = "Tiny Seed",
                    levels = new[] { testLevel, testLevel, testLevel }
                }
            };

            if (isNew) AssetDatabase.CreateAsset(catalog, CatalogPath);
            else EditorUtility.SetDirty(catalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = catalog;

            Debug.Log($"[Rootbound] Starter catalog created at {CatalogPath} with " +
                      $"{catalog.TotalLevels} levels (all TestLevel01 — for flow testing). " +
                      "Assign it to GameFlow.catalog and SaveManager.catalog.");
        }

        /// <summary>
        /// Makes SampleScene immediately playable: centers the orthographic camera on the grid,
        /// gives it a solid background (not the 3D skybox), and ensures the level auto-builds on
        /// Play. One-click alternative to hand-wiring, so you can see the pipe puzzle running.
        /// </summary>
        [MenuItem("Rootbound/Fix Test Scene (Camera + Playable)")]
        public static void FixTestScene()
        {
            const string scenePath = "Assets/Scenes/SampleScene.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Center the camera on the grid (world origin) with a solid background.
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.5f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.10f, 0.20f, 0.18f, 1f);
                EditorUtility.SetDirty(cam);
            }
            else
            {
                Debug.LogWarning("[Rootbound] No Main Camera found in SampleScene.");
            }

            // Ensure the level builds on Play (bake it into the scene, not just the code default).
            var lc = Object.FindFirstObjectByType<LevelController>();
            if (lc != null)
            {
                var so = new SerializedObject(lc);
                var prop = so.FindProperty("autoStartOnPlay");
                if (prop != null)
                {
                    prop.boolValue = true;
                    so.ApplyModifiedProperties();
                }
                EditorUtility.SetDirty(lc);
            }
            else
            {
                Debug.LogWarning("[Rootbound] No LevelController found in SampleScene.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Rootbound] SampleScene fixed — camera centered on the grid, level auto-starts. " +
                      "Press Play to see the pipe puzzle.");
        }
    }
}
