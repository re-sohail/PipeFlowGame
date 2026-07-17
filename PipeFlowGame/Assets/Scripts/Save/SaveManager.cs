using System;
using System.IO;
using UnityEngine;
using PipeFlow.Levels;

namespace PipeFlow.Save
{
    /// <summary>
    /// Loads/saves player progress to a JSON file in persistentDataPath. Writes
    /// are atomic (temp file + File.Replace) so a crash mid-save can't corrupt
    /// the save. Level 0 is always unlocked; the progress array is grown to match
    /// the catalog so adding levels never invalidates an old save.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;

        private const string FileName = "rootbound_save.json";
        private string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public SaveData Data { get; private set; }
        public int Coins => Data != null ? Data.coins : 0;

        public event Action CoinsChanged;

        public void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    Data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
                }
                else
                {
                    Data = new SaveData();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveManager] Load failed, starting fresh: {e.Message}");
                Data = new SaveData();
            }

            EnsureSize();
        }

        private void EnsureSize()
        {
            int total = catalog != null ? catalog.TotalLevels : 0;
            if (Data.levels == null) Data.levels = Array.Empty<LevelProgress>();

            if (Data.levels.Length < total)
            {
                var resized = new LevelProgress[total];
                for (int i = 0; i < total; i++)
                    resized[i] = (i < Data.levels.Length && Data.levels[i] != null)
                        ? Data.levels[i]
                        : new LevelProgress();
                Data.levels = resized;
            }

            // The first level is always playable.
            if (total > 0 && Data.levels[0] != null) Data.levels[0].unlocked = true;
        }

        public void Save()
        {
            if (Data == null) return;

            try
            {
                string json = JsonUtility.ToJson(Data, prettyPrint: true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);

                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveManager] Save failed: {e.Message}");
            }
        }

        public LevelProgress Get(int index)
        {
            if (Data?.levels == null || index < 0 || index >= Data.levels.Length) return null;
            return Data.levels[index];
        }

        public bool IsUnlocked(int index)
        {
            var p = Get(index);
            return p != null && p.unlocked;
        }

        public bool IsCompleted(int index)
        {
            var p = Get(index);
            return p != null && p.stars > 0;
        }

        public void SetLevelResult(int index, int stars, int movesUsed)
        {
            var p = Get(index);
            if (p == null) return;

            if (stars > p.stars) p.stars = stars;
            if (p.bestMoves == 0 || (movesUsed > 0 && movesUsed < p.bestMoves)) p.bestMoves = movesUsed;
            Save();
        }

        public void UnlockNext(int index)
        {
            var next = Get(index + 1);
            if (next != null && !next.unlocked)
            {
                next.unlocked = true;
                Save();
            }
        }

        public void AddCoins(int amount)
        {
            if (Data == null || amount == 0) return;
            Data.coins = Mathf.Max(0, Data.coins + amount);
            CoinsChanged?.Invoke();
            Save();
        }
    }
}
