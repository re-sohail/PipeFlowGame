using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PipeFlow.App;
using PipeFlow.Core;

namespace PipeFlow.UI
{
    /// <summary>
    /// In-game HUD. Purely reactive to LevelController events (moves, goal wet
    /// state), never driving grid/level logic — same decoupled pattern as the old
    /// HudController it replaces. Win/Lose visuals live in their own modal screens.
    /// </summary>
    public class GameplayHudScreen : UIScreen
    {
        [SerializeField] private GameFlow gameFlow;
        [SerializeField] private LevelController levelController;

        [Header("HUD bindings")]
        [SerializeField] private TMP_Text movesText;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private TMP_Text goalText;   // e.g. "0/1"
        [SerializeField] private Button backButton;

        protected override void Awake()
        {
            base.Awake();
            if (backButton != null) backButton.onClick.AddListener(OnBack);
        }

        private void OnEnable()
        {
            if (levelController == null) return;
            levelController.MovesChanged += OnMovesChanged;
            levelController.GoalWetChanged += OnGoalWetChanged;
        }

        private void OnDisable()
        {
            if (levelController == null) return;
            levelController.MovesChanged -= OnMovesChanged;
            levelController.GoalWetChanged -= OnGoalWetChanged;
        }

        public override void OnBeforeShow(object args)
        {
            if (args is string label && levelLabel != null)
                levelLabel.text = label;
        }

        private void OnMovesChanged(int movesRemaining)
        {
            if (movesText != null) movesText.text = movesRemaining.ToString();
        }

        private void OnGoalWetChanged(bool wet)
        {
            if (goalText != null) goalText.text = wet ? "1/1" : "0/1";
        }

        private void OnBack()
        {
            if (gameFlow != null) gameFlow.OnBackToLevelSelect();
        }
    }
}
