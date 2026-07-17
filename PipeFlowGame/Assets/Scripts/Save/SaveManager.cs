using System;
using UnityEngine;
using PipeFlow.Levels;

namespace PipeFlow.Save
{
    /// <summary>
    /// The game's save facade. Owns the in-memory <see cref="SaveData"/>, exposes typed
    /// getters/mutators, and delegates raw storage to an <see cref="ISaveStore"/> (local
    /// file today; a cloud decorator later). Autosaves on every meaningful change and,
    /// critically for mobile, on app background — mobile apps are killed, not quit, so
    /// OnApplicationPause is the load-bearing save hook.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [Tooltip("Persist immediately on every change (in addition to lifecycle flushes).")]
        [SerializeField] private bool autoSaveOnChange = true;
        [SerializeField] private int startingBoosterCount = 3;

        private ISaveStore store;

        public SaveData Data { get; private set; }
        public int Coins => Data?.coins ?? 0;
        public LivesState Lives => Data?.lives;
        public SettingsData Settings => Data?.settings;
        public int CurrentLevel => Data?.currentLevel ?? 0;

        public event Action CoinsChanged;
        public event Action LivesChanged;

        private static long NowUtc() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private void Awake()
        {
            store ??= new LocalFileSaveStore(Application.persistentDataPath);
        }

        // ---- Lifecycle: guarantee a flush when the OS backgrounds/kills us ----
        private void OnApplicationPause(bool paused) { if (paused) FlushNow(); }
        private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) FlushNow(); }
        private void OnApplicationQuit() => FlushNow();

        // ---- Load / save ----
        public void Load()
        {
            store ??= new LocalFileSaveStore(Application.persistentDataPath);
            Data = store.Load();
            EnsureSize();
            LivesSystem.Refresh(Data.lives, NowUtc());
        }

        /// <summary>Writes the current data to storage immediately.</summary>
        public void FlushNow()
        {
            if (Data == null || store == null) return;
            Data.savedAtUtc = NowUtc();
            Data.lastVersionPlayed = Application.version;
            store.Persist(Data);
        }

        /// <summary>Back-compat alias.</summary>
        public void Save() => FlushNow();

        private void MarkDirty()
        {
            if (autoSaveOnChange) FlushNow();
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

            if (total > 0 && Data.levels[0] != null) Data.levels[0].unlocked = true;
            if (Data.currentLevel < 0) Data.currentLevel = 0;
            if (total > 0 && Data.currentLevel >= total) Data.currentLevel = total - 1;

            SeedBooster(BoosterIds.Shovel);
            SeedBooster(BoosterIds.WaterDrop);
            SeedBooster(BoosterIds.Hint);
        }

        // ---- Level progression ----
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
            MarkDirty();
        }

        public void UnlockNext(int index)
        {
            var next = Get(index + 1);
            if (next != null && !next.unlocked)
            {
                next.unlocked = true;
                if (index + 1 > Data.highestUnlocked) Data.highestUnlocked = index + 1;
                MarkDirty();
            }
        }

        public void SetCurrentLevel(int index)
        {
            if (Data == null) return;
            Data.currentLevel = Mathf.Max(0, index);
            MarkDirty();
        }

        // ---- Economy ----
        public void AddCoins(int amount)
        {
            if (Data == null || amount == 0) return;
            Data.coins = Mathf.Max(0, Data.coins + amount);
            if (amount > 0) Data.stats.lifetimeCoins += amount;
            CoinsChanged?.Invoke();
            MarkDirty();
        }

        public bool TrySpendCoins(int amount)
        {
            if (Data == null || amount <= 0 || Data.coins < amount) return false;
            Data.coins -= amount;
            CoinsChanged?.Invoke();
            MarkDirty();
            return true;
        }

        // ---- Boosters (power-up inventory) ----
        private void SeedBooster(string id)
        {
            if (IndexOfBooster(id) < 0) AppendBooster(id, startingBoosterCount);
        }

        private int IndexOfBooster(string id)
        {
            if (Data?.boosters == null) return -1;
            for (int i = 0; i < Data.boosters.Length; i++)
                if (Data.boosters[i] != null && Data.boosters[i].id == id) return i;
            return -1;
        }

        private void AppendBooster(string id, int count)
        {
            var arr = Data.boosters ?? Array.Empty<Booster>();
            Array.Resize(ref arr, arr.Length + 1);
            arr[arr.Length - 1] = new Booster { id = id, count = count };
            Data.boosters = arr;
        }

        public int GetBooster(string id)
        {
            int i = IndexOfBooster(id);
            return i >= 0 ? Data.boosters[i].count : 0;
        }

        public void AddBooster(string id, int amount)
        {
            if (Data == null || amount == 0) return;
            int i = IndexOfBooster(id);
            if (i >= 0) Data.boosters[i].count = Mathf.Max(0, Data.boosters[i].count + amount);
            else AppendBooster(id, Mathf.Max(0, amount));
            MarkDirty();
        }

        public bool TrySpendBooster(string id)
        {
            int i = IndexOfBooster(id);
            if (i < 0 || Data.boosters[i].count <= 0) return false;
            Data.boosters[i].count--;
            MarkDirty();
            return true;
        }

        // ---- Lives ----
        public bool HasLife() => Data != null && LivesSystem.HasLife(Data.lives, NowUtc());

        public void SpendLife()
        {
            if (Data == null) return;
            LivesSystem.SpendLife(Data.lives, NowUtc());
            LivesChanged?.Invoke();
            MarkDirty();
        }

        public void AddLives(int amount)
        {
            if (Data == null) return;
            LivesSystem.AddLives(Data.lives, amount, NowUtc());
            LivesChanged?.Invoke();
            MarkDirty();
        }

        public long SecondsToNextLife() =>
            Data != null ? LivesSystem.SecondsToNextLife(Data.lives, NowUtc()) : 0;

        // ---- Settings ----
        public void SetMusic(bool on) { if (Data != null) { Data.settings.musicOn = on; MarkDirty(); } }
        public void SetSfx(bool on) { if (Data != null) { Data.settings.sfxOn = on; MarkDirty(); } }
        public void SetVibration(bool on) { if (Data != null) { Data.settings.vibration = on; MarkDirty(); } }

        // ---- Stats ----
        public void RecordWin(int movesUsed)
        {
            if (Data == null) return;
            Data.stats.levelsWon++;
            if (movesUsed > 0) Data.stats.totalMoves += movesUsed;
            MarkDirty();
        }
    }
}
