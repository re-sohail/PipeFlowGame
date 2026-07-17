using System;

namespace PipeFlow.Save
{
    /// <summary>Per-level persisted progress. One entry per global level index.</summary>
    [Serializable]
    public class LevelProgress
    {
        public bool unlocked;
        public int stars;      // best stars earned (0-3)
        public int bestMoves;  // fewest moves used to solve (0 = never solved)
    }

    /// <summary>Owned power-up count. JsonUtility can't serialize dictionaries, so
    /// the booster inventory is a flat array keyed by id.</summary>
    [Serializable]
    public class Booster
    {
        public string id;
        public int count;
    }

    /// <summary>Well-known booster ids (match the power-up bar in the mockup).</summary>
    public static class BoosterIds
    {
        public const string Shovel = "shovel";
        public const string WaterDrop = "waterDrop";
        public const string Hint = "hint";
    }

    /// <summary>
    /// Lives/hearts state. We never persist a running countdown — only the count and
    /// the timestamp the count dropped below max; regenerated lives are recomputed
    /// from elapsed real time on load (see <see cref="LivesSystem"/>).
    /// </summary>
    [Serializable]
    public class LivesState
    {
        public int count = 5;
        public int max = 5;
        public int regenIntervalSec = 1800;  // 30 min per life
        public long lastLifeLostUtc;          // Unix seconds; 0 when full (timer stopped)
        public long unlimitedUntilUtc;        // Unix seconds; >now = unlimited lives active
    }

    /// <summary>Audio/haptics preferences. Scaffolded now; consumed once the audio system lands (M7).</summary>
    [Serializable]
    public class SettingsData
    {
        public bool musicOn = true;
        public bool sfxOn = true;
        public bool vibration = true;
        public float musicVolume = 1f;
        public float sfxVolume = 1f;
    }

    /// <summary>Lifetime statistics.</summary>
    [Serializable]
    public class StatsData
    {
        public int levelsWon;
        public long lifetimeCoins;
        public long totalMoves;
    }

    /// <summary>
    /// Root save blob, serialized as JSON. JsonUtility can't serialize dictionaries, so
    /// per-level progress and boosters are arrays. Integrity is stored as a separate hash
    /// line in the file (not a field here) — see <see cref="LocalFileSaveStore"/>.
    /// `schemaVersion` drives sequential migration (see <see cref="SaveMigrations"/>).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;

        // ---- Envelope ----
        public int schemaVersion = CurrentVersion;
        public string playerId;          // GUID, minted on first launch (per-user, no login)
        public long installUtc;
        public long savedAtUtc;
        public string lastVersionPlayed;

        // ---- Progression ----
        public int coins;
        public int currentLevel;         // resume point (global index) — replaces old lastPlayedWorld
        public int highestUnlocked;
        public LevelProgress[] levels = Array.Empty<LevelProgress>();

        // ---- Economy / inventory ----
        public Booster[] boosters = Array.Empty<Booster>();

        // ---- Lives / settings / stats ----
        public LivesState lives = new LivesState();
        public SettingsData settings = new SettingsData();
        public StatsData stats = new StatsData();

        // ---- Flags ----
        public bool tutorialDone;
    }
}
