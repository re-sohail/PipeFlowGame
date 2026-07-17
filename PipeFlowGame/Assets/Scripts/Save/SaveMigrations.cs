using System;

namespace PipeFlow.Save
{
    /// <summary>
    /// Upgrades an older save to the current schema in sequential steps, so adding fields
    /// never wipes progress. JsonUtility already back-fills missing fields with defaults;
    /// this handles structural/semantic changes and mints first-run identity.
    /// </summary>
    public static class SaveMigrations
    {
        public static void Migrate(SaveData data)
        {
            if (data == null) return;

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (string.IsNullOrEmpty(data.playerId)) data.playerId = Guid.NewGuid().ToString("N");
            if (data.installUtc == 0) data.installUtc = now;
            if (data.lives == null) data.lives = new LivesState();
            if (data.settings == null) data.settings = new SettingsData();
            if (data.stats == null) data.stats = new StatsData();

            // v1 -> v2: envelope + lives/settings/stats/boosters blocks added. JsonUtility
            // supplies their defaults; nothing structural to remap.
            if (data.schemaVersion < 2)
            {
                data.schemaVersion = 2;
            }

            // Future: if (data.schemaVersion < 3) { ...; data.schemaVersion = 3; }

            data.schemaVersion = SaveData.CurrentVersion;
        }
    }
}
