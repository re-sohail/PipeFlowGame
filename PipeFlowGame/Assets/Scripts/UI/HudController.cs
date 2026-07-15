using UnityEngine;
using UnityEngine.UI;
using PipeFlow.Core;

namespace PipeFlow.UI
{
    /// <summary>
    /// Displays moves remaining and the win/lose panel. Purely reactive to
    /// LevelController events — no gameplay logic lives here, per the
    /// project's event-driven pattern (UI never drives grid/level state).
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private LevelController levelController;
        [SerializeField] private Text movesText;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;

        private void OnEnable()
        {
            levelController.MovesChanged += OnMovesChanged;
            levelController.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            levelController.MovesChanged -= OnMovesChanged;
            levelController.StateChanged -= OnStateChanged;
        }

        private void Start()
        {
            if (winPanel != null) winPanel.SetActive(false);
            if (losePanel != null) losePanel.SetActive(false);
        }

        private void OnMovesChanged(int movesRemaining)
        {
            if (movesText != null) movesText.text = movesRemaining.ToString();
        }

        private void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Won && winPanel != null) winPanel.SetActive(true);
            if (state == LevelState.Lost && losePanel != null) losePanel.SetActive(true);
        }
    }
}
