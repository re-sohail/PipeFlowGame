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
    /// Headless correctness checks for the pure game logic — runnable from the menu or via
    /// -executeMethod in batch mode (CI). Exercises the real production code (PipeDir,
    /// FlowSolver, StarRating, LevelCatalog, the save engine, and LivesSystem), not copies.
    /// Scene/flow integration (GameFlow coroutines, wiring) is verified in the Editor Play
    /// test instead — see ROOTBOUND_M1_SETUP.md / ROOTBOUND_SAVE_SETUP.md.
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
            TestSaveStore();
            TestSaveMigration();
            TestLives();
            TestSaveManagerFacade();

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
            lvl.moveLimit = 20;
            lvl.parMoves = 0;
            Check(StarRating.Evaluate(10, lvl) == 3, "10/20 moves -> 3 stars");
            Check(StarRating.Evaluate(12, lvl) == 3, "12/20 moves -> 3 stars (at par)");
            Check(StarRating.Evaluate(13, lvl) == 2, "13/20 moves -> 2 stars");
            Check(StarRating.Evaluate(17, lvl) == 2, "17/20 moves -> 2 stars");
            Check(StarRating.Evaluate(18, lvl) == 1, "18/20 moves -> 1 star");

            lvl.parMoves = 5;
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

        // ---- Local save store: round-trip + integrity + .bak auto-recovery (isolated temp dir) ----
        private static void TestSaveStore()
        {
            string dir = Path.Combine(Application.temporaryCachePath, "rb_store_test");
            Directory.CreateDirectory(dir);
            CleanupDir(dir);
            try
            {
                var store = new LocalFileSaveStore(dir, "t.json");

                var d1 = new SaveData { coins = 111 };
                d1.levels = new[] { new LevelProgress { unlocked = true, stars = 3, bestMoves = 5 } };
                store.Persist(d1);

                var loaded = store.Load();
                Check(loaded.coins == 111, "store round-trip: coins");
                Check(loaded.levels.Length == 1 && loaded.levels[0].stars == 3, "store round-trip: level record");
                Check(!string.IsNullOrEmpty(loaded.playerId), "store mints playerId");
                Check(loaded.schemaVersion == SaveData.CurrentVersion, "store sets current schema version");

                // Second write creates the .bak from the previous good file.
                var d2 = new SaveData { coins = 222 };
                store.Persist(d2);

                // Corrupt the primary; Load must recover from .bak (coins == 111).
                File.WriteAllText(Path.Combine(dir, "t.json"), "GARBAGE-NOT-A-VALID-SAVE");
                var recovered = store.Load();
                Check(recovered.coins == 111, "corrupt primary recovers from .bak");
            }
            finally { CleanupDir(dir); }
        }

        // ---- Save migration: an old v1 file upgrades without data loss ----
        private static void TestSaveMigration()
        {
            string dir = Path.Combine(Application.temporaryCachePath, "rb_mig_test");
            Directory.CreateDirectory(dir);
            CleanupDir(dir);
            try
            {
                // Simulate a v1 save: only a few fields, schemaVersion 1, no playerId.
                string v1json = "{\"schemaVersion\":1,\"coins\":42,\"levels\":[{\"unlocked\":true,\"stars\":2,\"bestMoves\":7}]}";
                string hash = SaveIntegrity.Compute(v1json);
                File.WriteAllText(Path.Combine(dir, "m.json"), hash + "\n" + v1json);

                var data = new LocalFileSaveStore(dir, "m.json").Load();
                Check(data.schemaVersion == SaveData.CurrentVersion, "migration bumps schemaVersion to current");
                Check(!string.IsNullOrEmpty(data.playerId), "migration mints playerId for old save");
                Check(data.coins == 42, "migration preserves coins");
                Check(data.levels.Length == 1 && data.levels[0].stars == 2, "migration preserves level records");
                Check(data.lives != null && data.lives.max == 5, "migration back-fills lives defaults");
                Check(data.settings != null && data.settings.musicOn, "migration back-fills settings defaults");
            }
            finally { CleanupDir(dir); }
        }

        // ---- Lives regeneration math ----
        private static void TestLives()
        {
            var s = new LivesState { count = 5, max = 5, regenIntervalSec = 1800, lastLifeLostUtc = 12345 };
            LivesSystem.Refresh(s, 20000);
            Check(s.count == 5 && s.lastLifeLostUtc == 0, "lives: full stays full, timer cleared");

            s = new LivesState { count = 2, max = 5, regenIntervalSec = 1800, lastLifeLostUtc = 1000 };
            LivesSystem.Refresh(s, 1000 + 3600); // two intervals elapsed
            Check(s.count == 4, "lives: regenerated 2 -> count 4");
            Check(s.lastLifeLostUtc == 1000 + 3600, "lives: timer advanced by consumed intervals (remainder kept)");

            s = new LivesState { count = 2, max = 5, regenIntervalSec = 1800, lastLifeLostUtc = 10000 };
            LivesSystem.Refresh(s, 5000); // clock moved backward
            Check(s.count == 2 && s.lastLifeLostUtc == 5000, "lives: backward clock clamps, grants nothing");

            s = new LivesState { count = 5, max = 5, regenIntervalSec = 1800, lastLifeLostUtc = 0 };
            LivesSystem.SpendLife(s, 7000);
            Check(s.count == 4 && s.lastLifeLostUtc == 7000, "lives: spend from full starts the timer");

            s = new LivesState { count = 0, max = 5, regenIntervalSec = 1800, lastLifeLostUtc = 1000 };
            Check(!LivesSystem.HasLife(s, 1000), "lives: HasLife false at 0");

            s = new LivesState { count = 2, max = 5, regenIntervalSec = 1800, lastLifeLostUtc = 1000 };
            Check(LivesSystem.SecondsToNextLife(s, 1000 + 600) == 1200, "lives: seconds to next life");

            s = new LivesState { count = 0, max = 5, regenIntervalSec = 1800, unlimitedUntilUtc = 99999 };
            Check(LivesSystem.HasLife(s, 1000), "lives: unlimited grants play at 0 count");
        }

        // ---- SaveManager facade end-to-end (real path; snapshot+restore so the real save is untouched) ----
        private static void TestSaveManagerFacade()
        {
            string main = Path.Combine(Application.persistentDataPath, "rootbound_save.json");
            string bak = main + ".bak";
            string tmp = main + ".tmp";
            byte[] snapMain = Snapshot(main);
            byte[] snapBak = Snapshot(bak);

            try
            {
                if (File.Exists(main)) File.Delete(main);
                if (File.Exists(bak)) File.Delete(bak);

                var cat = ScriptableObject.CreateInstance<LevelCatalog>();
                var levels = new LevelData[3];
                for (int i = 0; i < 3; i++) levels[i] = ScriptableObject.CreateInstance<LevelData>();
                cat.worlds = new[] { new LevelCatalog.World { displayName = "W", levels = levels } };

                var go1 = new GameObject("SaveA");
                var sm = go1.AddComponent<SaveManager>();
                SetCatalog(sm, cat);

                sm.Load();
                Check(sm.IsUnlocked(0), "facade: level 0 unlocked");
                Check(!sm.IsUnlocked(1), "facade: level 1 locked");
                Check(sm.GetBooster(BoosterIds.Shovel) == 3, "facade: shovel booster seeded to 3");
                Check(sm.Lives != null && sm.Lives.count == 5, "facade: lives start at 5");

                sm.SetLevelResult(0, 3, 8);
                sm.UnlockNext(0);
                sm.AddCoins(50);
                sm.SetCurrentLevel(2);
                sm.TrySpendBooster(BoosterIds.Hint);
                sm.SpendLife();
                Check(sm.IsUnlocked(1), "facade: level 1 unlocked after win");
                Check(sm.Get(0).stars == 3, "facade: stars saved");
                Check(sm.Coins == 50, "facade: coins");
                Check(sm.GetBooster(BoosterIds.Hint) == 2, "facade: hint booster spent -> 2");
                Check(sm.Lives.count == 4, "facade: a life spent -> 4");

                sm.SetLevelResult(0, 2, 12);
                Check(sm.Get(0).stars == 3, "facade: worse replay keeps best stars");
                Check(sm.Get(0).bestMoves == 8, "facade: worse replay keeps best moves");

                var go2 = new GameObject("SaveB");
                var sm2 = go2.AddComponent<SaveManager>();
                SetCatalog(sm2, cat);
                sm2.Load();
                Check(sm2.IsUnlocked(1), "facade: unlock persists across reload");
                Check(sm2.Coins == 50, "facade: coins persist");
                Check(sm2.GetBooster(BoosterIds.Hint) == 2, "facade: booster spend persists");
                Check(sm2.CurrentLevel == 2, "facade: resume point persists");
                Check(sm2.Lives.count == 4, "facade: lives persist");

                Object.DestroyImmediate(go1);
                Object.DestroyImmediate(go2);
                Object.DestroyImmediate(cat);
                foreach (var l in levels) Object.DestroyImmediate(l);
            }
            finally
            {
                if (File.Exists(tmp)) { try { File.Delete(tmp); } catch { } }
                Restore(main, snapMain);
                Restore(bak, snapBak);
            }
        }

        // ---- helpers ----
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

        private static void CleanupDir(string dir)
        {
            try
            {
                if (Directory.Exists(dir))
                    foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            }
            catch { }
        }

        private static byte[] Snapshot(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

        private static void Restore(string path, byte[] snapshot)
        {
            try
            {
                if (snapshot != null) File.WriteAllBytes(path, snapshot);
                else if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }
    }
}
