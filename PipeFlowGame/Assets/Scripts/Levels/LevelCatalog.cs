using System;
using UnityEngine;

namespace PipeFlow.Levels
{
    /// <summary>
    /// The ordered list of all levels, grouped into worlds. Levels are addressed
    /// by a flat global index (0..TotalLevels-1); the catalog maps that index to
    /// its world and local position. Save data keys off the same global index.
    ///
    /// Direct LevelData references (not Resources/Addressables) keep wiring
    /// compile-safe and cheap — a few hundred tiny ScriptableObjects cost almost
    /// nothing in memory. Revisit only if per-level art grows large.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Rootbound/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        [Serializable]
        public class World
        {
            public string displayName = "World";
            public LevelData[] levels;
        }

        public World[] worlds;

        public int WorldCount => worlds != null ? worlds.Length : 0;

        public int TotalLevels
        {
            get
            {
                int n = 0;
                if (worlds != null)
                    foreach (var w in worlds)
                        if (w?.levels != null) n += w.levels.Length;
                return n;
            }
        }

        /// <summary>Returns the LevelData at a flat global index, or null if out of range.</summary>
        public LevelData GetLevel(int globalIndex)
        {
            if (worlds == null || globalIndex < 0) return null;

            int i = globalIndex;
            foreach (var w in worlds)
            {
                if (w?.levels == null) continue;
                if (i < w.levels.Length) return w.levels[i];
                i -= w.levels.Length;
            }
            return null;
        }

        /// <summary>Maps a flat global index to (world index, local index within that world).</summary>
        public bool TryLocate(int globalIndex, out int worldIndex, out int localIndex)
        {
            worldIndex = 0;
            localIndex = 0;
            if (worlds == null || globalIndex < 0) return false;

            int i = globalIndex;
            for (int w = 0; w < worlds.Length; w++)
            {
                int len = worlds[w]?.levels != null ? worlds[w].levels.Length : 0;
                if (i < len)
                {
                    worldIndex = w;
                    localIndex = i;
                    return true;
                }
                i -= len;
            }
            return false;
        }

        /// <summary>Global index of the first level in the given world (for level-select headers).</summary>
        public int WorldStartIndex(int worldIndex)
        {
            int start = 0;
            for (int w = 0; w < worldIndex && worlds != null && w < worlds.Length; w++)
                start += worlds[w]?.levels != null ? worlds[w].levels.Length : 0;
            return start;
        }
    }
}
