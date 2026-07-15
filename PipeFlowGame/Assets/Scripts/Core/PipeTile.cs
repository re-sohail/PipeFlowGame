using System;
using UnityEngine;

namespace PipeFlow.Core
{
    /// <summary>
    /// Single grid tile. Holds which sides are open to water flow and
    /// rotates 90 degrees clockwise when tapped. Source and goal tiles are
    /// fixed in place (rotating them would trivialize or break the puzzle),
    /// and blocked tiles never carry water.
    /// </summary>
    [DisallowMultipleComponent]
    public class PipeTile : MonoBehaviour
    {
        [SerializeField] private PipeDir openSides;
        [SerializeField] private bool isSource;
        [SerializeField] private bool isGoal;
        [SerializeField] private bool isBlocked;

        public int GridX { get; private set; }
        public int GridY { get; private set; }

        public PipeDir OpenSides => openSides;
        public bool IsSource => isSource;
        public bool IsGoal => isGoal;
        public bool IsBlocked => isBlocked;

        /// <summary>Whether this tile can be rotated by the player.</summary>
        public bool IsRotatable => !isSource && !isGoal && !isBlocked;

        public bool IsFilled { get; private set; }

        /// <summary>Fired after this tile rotates, with the new open-side mask.</summary>
        public event Action<PipeTile> Rotated;

        public void Initialize(int gridX, int gridY, PipeDir startingOpenSides, bool source, bool goal, bool blocked)
        {
            GridX = gridX;
            GridY = gridY;
            openSides = startingOpenSides;
            isSource = source;
            isGoal = goal;
            isBlocked = blocked;
        }

        public void SetFilled(bool filled)
        {
            IsFilled = filled;
        }

        /// <summary>Attempts to rotate the tile 90 degrees clockwise. Returns false if the tile is fixed.</summary>
        public bool TryRotateClockwise()
        {
            if (!IsRotatable) return false;

            openSides = openSides.RotateClockwise();
            Rotated?.Invoke(this);
            return true;
        }
    }
}
