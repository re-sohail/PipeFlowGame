using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using PipeFlow.Core;
using PipeFlow.Levels;
using PipeFlow.Save;

namespace PipeFlow.EditorTools
{
    /// <summary>
    /// Headless correctness checks for the pure game logic — runnable from the menu
    /// or via -executeMethod in batch mode (CI). Exercises the real production code
    /// (PipeDir, FlowSolver, StarRating, LevelCatalog, SaveManager), not copies.
    /// Integration/flow (GameFlow coroutines, scene wiring) is verified in the
    /// Editor Play test instead — see ROOTBOUND_M1_SETUP.md.
    /// </summary>
    public static class RootboundSelfTest
    {
        private static int passed;
        private static int failed;
        private static readonly List<string> failures = new List<string>();

        [MenuItem("Rootbound/Run Self-Test")]
        public static void RunFromMenu() => RunInternal();

        /// <summary>Batch entry point: sets a non-zero exit code if anything fails.</summary>
        public static void RunAll()
        {
            RunInternal();
            EditorApplication.Exit(failed > 0 ? 1 : 0);
        }

        private static void RunInternal()
        {
            passed = 0;
            failed = 0;
            failures.Clear();

            TestPipeDir();
            TestFlowSolver();
            TestStarRating();
            TestLevelCatalog();
            TestSaveRoundTrip();

            Debug.Log($"[RootboundSelfTest] RESULT: {passed} passed, {failed} failed.");
            foreach (var f in failures)
                Debug.LogError("[RootboundSelfTest] FAIL: " + f);
            Debug.Log(failed == 0
                ? "[RootboundSelfTest] ALL TESTS PASSED"
                : "[RootboundSelfTest] SOME TESTS FAILED");
        }

        private static void Check(bool condition, string label)
        {
            if (condition) passed++;
            else { failed++; failures.Add(label); }
        }

        // ---- PipeDir rotation / opposite math ----
        private static void TestPipeDir()
        {
            Check(PipeDir.N.RotateClockwise() == PipeDir.E, "N rotates CW to E");
            Check(PipeDir.E.RotateClockwise() == PipeDir.S, "E rotates CW to S");
            Check(PipeDir.S.RotateClockwise() == PipeDir.W, "S rotates CW to W");
            Check(PipeDir.W.RotateClockwise() == PipeDir.N, "W rotates CW to N");
            Check((PipeDir.N | PipeDir.S).RotateClockwise() == (PipeDir.E | PipeDir.W), "straight N|S rotates to E|W");
            Check(PipeDir.All.RotateClockwise() == PipeDir.All, "cross is rotation-invariant");
            Check(PipeDir.N.Opposite() == PipeDir.S, "N opposite is S");
            Check(PipeDir.E.Opposite() == PipeDir.W, "E opposite is W");
        }

        // ---- FlowSolver flood-fill ----
        private static void TestFlowSolver()
        {
            // Connected: source -[E|W]- goal  (horizontal 3x1)
            {
                var grid = new PipeTile[3, 1];
                grid[0, 0] = MakeTile(0, 0, PipeDir.None, source: true, goal: false, blocked: false);
                grid[1, 0] = MakeTile(1, 0, PipeDir.E | PipeDir.W, false, false, false);
                grid[2, 0] = MakeTile(2, 0, PipeDir.None, false, goal: true, false);

                var wet = FlowSolver.Solve(grid, grid[0, 0]);
                Check(wet.Contains(grid[2, 0]), "connected line: goal is wet");
                Check(wet.Contains(grid[1, 0]), "connected line: middle pipe is wet");
                DestroyGrid(grid);
            }

            // Broken: middle pipe is vertical (N|S) so it can't carry water east/west
            {
                var grid = new PipeTile[3, 1];
                grid[0, 0] = MakeTile(0, 0, PipeDir.None, source: true, goal: false, blocked: false);
                grid[1, 0] = MakeTile(1, 0, PipeDir.N | PipeDir.S, false, false, false);
                grid[2, 0] = MakeTile(2, 0, PipeDir.None, false, goal: true, false);

                var wet = FlowSolver.Solve(grid, grid[0, 0]);
                Check(!wet.Contains(grid[2, 0]), "broken line: goal is NOT wet");
                Check(!wet.Contains(grid[1, 0]), "broken line: mismatched pipe is NOT wet");
                DestroyGrid(grid);
            }

            // Blocked tile stops flow even if shapes would otherwise connect
            {
                var grid = new PipeTile[3, 1];
                grid[0, 0] = MakeTile(0, 0, PipeDir.None, source: true, goal: false, blocked: false);
                grid[1, 0] = MakeTile(1, 0, PipeDir.E | PipeDir.W, false, false, blocked: true);
                grid[2, 0] = MakeTile(2, 0, PipeDir.None, false, goal: true, false);

                var wet = FlowSolver.Solve(grid, grid[0, 0]);
                Check(!wet.Contains(grid[2, 0]), "blocked tile: goal is NOT wet");
                DestroyGrid(grid);
            }
        }

        // ---- StarRating thresholds ----
        private static void TestStarRating()
        {
            var lvl = ScriptableObject.CreateInstance<LevelData>();
            lvl.moveLimit = 20; // par auto = ceil(12), twoStar = ceil(17)
            lvl.parMoves = 0;
            Check(StarRating.Evaluate(10, lvl) == 3, "10/20 moves -> 3 stars");
            Check(StarRating.Evaluate(12, lvl) == 3, "12/20 moves -> 3 stars (at par)");
            Check(StarRating.Evaluate(13, lvl) == 2, "13/20 moves -> 2 stars");
            Check(StarRating.Evaluate(17, lvl) == 2, "17/20 moves -> 2 stars");
            Check(StarRating.Evaluate(18, lvl) == 1, "18/20 moves -> 1 star");

            lvl.parMoves = 5; // explicit par
            Check(StarRating.Evaluate(5, lvl) == 3, "authored par 5: 5 moves -> 3 stars");
            Check(StarRating.Evaluate(6, lvl) == 2, "authored par 5: 6 moves -> 2 stars");
            Object.DestroyImmediate(lvl);
        }

        // ---- LevelCatalog flat-index addressing ----
        private static void TestLevelCatalog()
        {
            var levels = new LevelData[5];
            for (int i = 0; i < 5; i++) levels[i] = ScriptableObject.CreateInstance<LevelData>();

            var cat = ScriptableObject.CreateInstance<LevelCatalog>();
            cat.worlds = new[]
            {
                new LevelCatalog.World { displayName = "W0", levels = new[] { levels[0], levels[1] } },
                new LevelCatalog.World { displayName = "W1", levels = new[] { levels[2], levels[3], levels[4] } },
            };

            Check(cat.TotalLevels == 5, "catalog total = 5");
            Check(cat.GetLevel(0) == levels[0], "GetLevel(0) = first of W0");
            Check(cat.GetLevel(2) == levels[2], "GetLevel(2) = first of W1");
            Check(cat.GetLevel(4) == levels[4], "GetLevel(4) = last of W1");
            Check(cat.GetLevel(5) == null, "GetLevel(5) out of range = null");

            Check(cat.TryLocate(0, out int w0, out int l0) && w0 == 0 && l0 == 0, "locate(0) = (0,0)");
            Check(cat.TryLocate(2, out int w2, out int l2) && w2 == 1 && l2 == 0, "locate(2) = (1,0)");
            Check(cat.TryLocate(4, out int w4, out int l4) && w4 == 1 && l4 == 2, "locate(4) = (1,2)");
            Check(!cat.TryLocate(5, out _, out _), "locate(5) fails");
            Check(cat.WorldStartIndex(1) == 2, "W1 starts at global index 2");

            Object.DestroyImmediate(cat);
            foreach (var l in levels) Object.DestroyImmediate(l);
        }

        // ---- SaveManager end-to-end file round-trip (persist + reload) ----
        private static void TestSaveRoundTrip()
        {
            string path = Path.Combine(Application.persistentDataPath, "rootbound_save.json");
            byte[] backup = File.Exists(path) ? File.ReadAllBytes(path) : null;

            try
            {
                var cat = ScriptableObject.CreateInstance<LevelCatalog>();
                var levels = new LevelData[3];
                for (int i = 0; i < 3; i++) levels[i] = ScriptableObject.CreateInstance<LevelData>();
                cat.worlds = new[] { new LevelCatalog.World { displayName = "W", levels = levels } };

                if (File.Exists(path)) File.Delete(path); // fresh start

                var go1 = new GameObject("SaveA");
                var sm = go1.AddComponent<SaveManager>();
                SetCatalog(sm, cat);

                sm.Load();
                Check(sm.IsUnlocked(0), "fresh save: level 0 unlocked");
                Check(!sm.IsUnlocked(1), "fresh save: level 1 locked");

                sm.SetLevelResult(0, 3, 8);
                sm.UnlockNext(0);
                sm.AddCoins(50);
                Check(sm.IsUnlocked(1), "after win: level 1 unlocked");
                Check(sm.Get(0).stars == 3, "level 0 stars = 3");
                Check(sm.Get(0).bestMoves == 8, "level 0 bestMoves = 8");
                Check(sm.Coins == 50, "coins = 50");

                // Best-of semantics: a worse replay must not overwrite stars/bestMoves.
                sm.SetLevelResult(0, 2, 12);
                Check(sm.Get(0).stars == 3, "worse replay keeps best stars (3)");
                Check(sm.Get(0).bestMoves == 8, "worse replay keeps best moves (8)");

                // Reload in a second instance to prove persistence.
                var go2 = new GameObject("SaveB");
                var sm2 = go2.AddComponent<SaveManager>();
                SetCatalog(sm2, cat);
                sm2.Load();
                Check(sm2.IsUnlocked(1), "persisted: level 1 still unlocked after reload");
                Check(sm2.Get(0).stars == 3, "persisted: stars survive reload");
                Check(sm2.Coins == 50, "persisted: coins survive reload");

                Object.DestroyImmediate(go1);
                Object.DestroyImmediate(go2);
                Object.DestroyImmediate(cat);
                foreach (var l in levels) Object.DestroyImmediate(l);
            }
            finally
            {
                // Restore the player's real save (or remove the test file).
                if (backup != null) File.WriteAllBytes(path, backup);
                else if (File.Exists(path)) File.Delete(path);
            }
        }

        private static void SetCatalog(SaveManager sm, LevelCatalog cat)
        {
            var field = typeof(SaveManager).GetField("catalog", BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(sm, cat);
        }

        private static PipeTile MakeTile(int x, int y, PipeDir open, bool source, bool goal, bool blocked)
        {
            var go = new GameObject($"T{x}_{y}");
            var t = go.AddComponent<PipeTile>();
            t.Initialize(x, y, open, source, goal, blocked);
            return t;
        }

        private static void DestroyGrid(PipeTile[,] grid)
        {
            foreach (var t in grid)
                if (t != null) Object.DestroyImmediate(t.gameObject);
        }
    }
}
