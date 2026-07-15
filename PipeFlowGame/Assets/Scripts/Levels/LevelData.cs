using System;
using UnityEngine;
using PipeFlow.Core;

namespace PipeFlow.Levels
{
    public enum TileKind
    {
        Straight,
        Elbow,
        Tee,
        Cross,
        Source,
        Goal,
        Blocked
    }

    [Serializable]
    public struct TileDefinition
    {
        public TileKind kind;
        [Tooltip("Open sides in the tile's authored (pre-shuffle) orientation.")]
        public PipeDir openSides;
    }

    /// <summary>
    /// Data-driven level layout: grid size, move limit, and one TileDefinition
    /// per cell (row-major, bottom-to-top to match world Y). Authored as an
    /// asset so level content never lives in code.
    /// </summary>
    [CreateAssetMenu(fileName = "Level", menuName = "PipeFlow/Level Data")]
    public class LevelData : ScriptableObject
    {
        public int width = 7;
        public int height = 8;
        public int moveLimit = 25;
        public TileDefinition[] tiles;

        public TileDefinition GetTile(int x, int y) => tiles[y * width + x];
    }
}
