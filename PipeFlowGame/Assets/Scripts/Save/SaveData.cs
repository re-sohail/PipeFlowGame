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

    /// <summary>
    /// Root save blob, serialized as JSON. JsonUtility can't serialize
    /// dictionaries, so per-level progress is an array indexed by global level
    /// index. `version` guards future schema migrations.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins;
        public int lastPlayedWorld;
        public LevelProgress[] levels = Array.Empty<LevelProgress>();
    }
}
