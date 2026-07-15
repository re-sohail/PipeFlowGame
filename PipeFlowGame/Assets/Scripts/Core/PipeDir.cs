using System;

namespace PipeFlow.Core
{
    /// <summary>
    /// Bitmask of the sides a pipe tile is open on. A straight pipe is
    /// N|S, an elbow is e.g. N|E, a T-junction is N|E|S, a cross is all four.
    /// </summary>
    [Flags]
    public enum PipeDir
    {
        None = 0,
        N = 1 << 0,
        E = 1 << 1,
        S = 1 << 2,
        W = 1 << 3,
        All = N | E | S | W
    }

    public static class PipeDirExtensions
    {
        /// <summary>Rotates a direction mask 90 degrees clockwise (N->E->S->W->N).</summary>
        public static PipeDir RotateClockwise(this PipeDir dir)
        {
            var result = PipeDir.None;
            if ((dir & PipeDir.N) != 0) result |= PipeDir.E;
            if ((dir & PipeDir.E) != 0) result |= PipeDir.S;
            if ((dir & PipeDir.S) != 0) result |= PipeDir.W;
            if ((dir & PipeDir.W) != 0) result |= PipeDir.N;
            return result;
        }

        /// <summary>The side that touches this one when stepping to the neighboring tile.</summary>
        public static PipeDir Opposite(this PipeDir dir)
        {
            switch (dir)
            {
                case PipeDir.N: return PipeDir.S;
                case PipeDir.E: return PipeDir.W;
                case PipeDir.S: return PipeDir.N;
                case PipeDir.W: return PipeDir.E;
                default: return PipeDir.None;
            }
        }

        public static int ToGridDx(this PipeDir dir)
        {
            if (dir == PipeDir.E) return 1;
            if (dir == PipeDir.W) return -1;
            return 0;
        }

        public static int ToGridDy(this PipeDir dir)
        {
            if (dir == PipeDir.N) return 1;
            if (dir == PipeDir.S) return -1;
            return 0;
        }
    }
}
