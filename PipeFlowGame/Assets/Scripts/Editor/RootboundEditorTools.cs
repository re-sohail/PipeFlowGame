using UnityEditor;
using UnityEngine;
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
    }
}
