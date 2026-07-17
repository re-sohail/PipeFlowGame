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

        [Tooltip("If true, the level builds on Start() — so a gameplay scene (like SampleScene) " +
                 "plays immediately. Set FALSE on the LevelController in the full menu flow, where " +
                 "GameFlow chooses the level after Splash/Menu, or the level would build before the menu.")]
        [SerializeField] private bool autoStartOnPlay = true;

        [Header("Power-up starting counts")]
        [SerializeField] private int shovelCount = 3;
        [SerializeField] private int waterDropCount = 3;
        [SerializeField] private int hintCount = 3;

        public int MovesRemaining { get; private set; }
        public LevelState State { get; private set; } = LevelState.Playing;

        public int ShovelCount => shovelCount;
        public int WaterDropCount => waterDropCount;
        public int HintCount => hintCount;

        /// <summary>The level currently loaded (for stars/labels/replay).</summary>
        public LevelData CurrentLevel => levelData;

        /// <summary>Moves spent so far this level (used for star scoring).</summary>
        public int MovesUsed => levelData != null ? Mathf.Max(0, levelData.moveLimit - MovesRemaining) : 0;

        /// <summary>Fired whenever moves remaining changes.</summary>
        public event Action<int> MovesChanged;

        /// <summary>Fired once when the level transitions to Won or Lost.</summary>
        public event Action<LevelState> StateChanged;

        /// <summary>Fired whenever the goal's wet state changes (initial build and every move).</summary>
        public event Action<bool> GoalWetChanged;

        private bool moveIsPending;

        private void Awake()
        {
            if (gridManager == null) gridManager = GetComponent<GridManager>();
        }

        private void OnEnable()
        {
            gridManager.FlowRecalculated += OnFlowRecalculated;
            gridManager.InitialFlowCalculated += OnInitialFlow;
        }

        private void OnDisable()
        {
            gridManager.FlowRecalculated -= OnFlowRecalculated;
            gridManager.InitialFlowCalculated -= OnInitialFlow;
        }

        private void Start()
        {
            if (autoStartOnPlay && levelData != null) StartLevel(levelData);
        }

        /// <summary>Rebuilds the current level from scratch (Replay / Retry).</summary>
        public void RestartLevel()
        {
            if (levelData != null) StartLevel(levelData);
        }

        /// <summary>Grants extra moves (e.g. a "watch ad for +5 moves" reward) and resumes play.</summary>
        public void GrantMoves(int amount)
        {
            if (amount <= 0) return;
            MovesRemaining += amount;
            if (State == LevelState.Lost) State = LevelState.Playing;
            MovesChanged?.Invoke(MovesRemaining);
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
            GoalWetChanged?.Invoke(goalReached);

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

        /// <summary>Initial build reports the goal's wet state without charging a move.</summary>
        private void OnInitialFlow(bool goalReached)
        {
            GoalWetChanged?.Invoke(goalReached);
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
