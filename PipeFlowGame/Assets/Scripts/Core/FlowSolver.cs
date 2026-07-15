using System.Collections.Generic;

namespace PipeFlow.Core
{
    /// <summary>
    /// Static flood-fill solver. Given the grid and the source tile, walks
    /// outward through any tiles whose open sides connect to an already-wet
    /// neighbor, and returns every tile water reaches.
    /// </summary>
    public static class FlowSolver
    {
        private static readonly PipeDir[] AllDirs = { PipeDir.N, PipeDir.E, PipeDir.S, PipeDir.W };

        /// <summary>
        /// Computes the set of tiles currently receiving water from the source.
        /// The source tile emits in all directions regardless of its own
        /// open-side mask, since it represents the fountain itself rather
        /// than a rotatable pipe segment.
        /// </summary>
        public static HashSet<PipeTile> Solve(PipeTile[,] grid, PipeTile source)
        {
            var wet = new HashSet<PipeTile>();
            if (source == null) return wet;

            int width = grid.GetLength(0);
            int height = grid.GetLength(1);

            var queue = new Queue<PipeTile>();
            wet.Add(source);
            queue.Enqueue(source);

            while (queue.Count > 0)
            {
                var tile = queue.Dequeue();
                PipeDir emitSides = tile.IsSource ? PipeDir.All : tile.OpenSides;

                foreach (var dir in AllDirs)
                {
                    if ((emitSides & dir) == 0) continue;

                    int nx = tile.GridX + dir.ToGridDx();
                    int ny = tile.GridY + dir.ToGridDy();
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;

                    var neighbor = grid[nx, ny];
                    if (neighbor == null || neighbor.IsBlocked || wet.Contains(neighbor)) continue;

                    // Water only passes into the neighbor if the neighbor has a
                    // matching open side facing back toward this tile (or the
                    // neighbor is the goal, which accepts water from any side).
                    PipeDir requiredSide = dir.Opposite();
                    bool neighborAccepts = neighbor.IsGoal || (neighbor.OpenSides & requiredSide) != 0;
                    if (!neighborAccepts) continue;

                    wet.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }

            return wet;
        }
    }
}
