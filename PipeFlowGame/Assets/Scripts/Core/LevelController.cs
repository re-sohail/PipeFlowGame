using System;
using UnityEngine;
using PipeFlow.Levels;

namespace PipeFlow.Core
{
    public enum LevelState
    {
        Playing,
        Won,
        Lost
    }

    /// <summary>
    /// Owns overall game state for the current level: moves remaining,
    /// win/lose transitions, and power-up counts. Reacts to GridManager's
    /// FlowRecalculated event rather than polling, keeping grid logic and
    /// level state decoupled per the project's event-driven pattern.
    /// </summary>
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private GridManager gridManager;
        [SerializeField] private LevelData levelData;

        [Header("Power-up starting counts")]
        [SerializeField] private int shovelCount = 3;
        [SerializeField] private int waterDropCount = 3;
        [SerializeField] private int hintCount = 3;

        public int MovesRemaining { get; private set; }
        public LevelState State { get; private set; } = LevelState.Playing;

        public int ShovelCount => shovelCount;
        public int WaterDropCount => waterDropCount;
        public int HintCount => hintCount;

        /// <summary>Fired whenever moves remaining changes.</summary>
        public event Action<int> MovesChanged;

        /// <summary>Fired once when the level transitions to Won or Lost.</summary>
        public event Action<LevelState> StateChanged;

        private bool moveIsPending;

        private void Awake()
        {
            if (gridManager == null) gridManager = GetComponent<GridManager>();
        }

        private void OnEnable()
        {
            gridManager.FlowRecalculated += OnFlowRecalculated;
        }

        private void OnDisable()
        {
            gridManager.FlowRecalculated -= OnFlowRecalculated;
        }

        private void Start()
        {
            StartLevel(levelData);
        }

        public void StartLevel(LevelData data)
        {
            levelData = data;
            MovesRemaining = data.moveLimit;
            State = LevelState.Playing;

            gridManager.BuildGrid(data);

            MovesChanged?.Invoke(MovesRemaining);
        }

        /// <summary>
        /// GridManager consumes the tap and rotates the tile itself, then
        /// recalculates flow — this handler just charges the move and checks
        /// for win/lose once that recalculation lands.
        /// </summary>
        private void OnFlowRecalculated(bool goalReached)
        {
            if (State != LevelState.Playing) return;

            SpendMove();

            if (goalReached)
            {
                SetState(LevelState.Won);
            }
            else if (MovesRemaining <= 0)
            {
                SetState(LevelState.Lost);
            }
        }

        private void SpendMove()
        {
            MovesRemaining = Mathf.Max(0, MovesRemaining - 1);
            MovesChanged?.Invoke(MovesRemaining);
        }

        private void SetState(LevelState newState)
        {
            State = newState;
            StateChanged?.Invoke(newState);
        }
    }
}
