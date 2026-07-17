using UnityEngine;

namespace PipeFlow.Levels
{
    /// <summary>
    /// Pure star scoring for a solved level, based on how many moves the player
    /// spent versus the level's par. Kept as a stateless helper so both the win
    /// flow and the HUD's live star preview compute stars identically.
    /// </summary>
    public static class StarRating
    {
        public static int Evaluate(int movesUsed, LevelData level)
        {
            if (level == null) return 0;

            // 3-star threshold: authored parMoves, or 60% of the move limit.
            int threeStar = level.parMoves > 0
                ? level.parMoves
                : Mathf.CeilToInt(level.moveLimit * 0.6f);

            // 2-star threshold never sits below the 3-star one.
            int twoStar = Mathf.Max(threeStar, Mathf.CeilToInt(level.moveLimit * 0.85f));

            if (movesUsed <= threeStar) return 3;
            if (movesUsed <= twoStar) return 2;
            return 1;
        }
    }
}
