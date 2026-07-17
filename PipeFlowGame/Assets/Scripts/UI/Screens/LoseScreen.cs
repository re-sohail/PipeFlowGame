using UnityEngine;
using UnityEngine.UI;
using PipeFlow.App;

namespace PipeFlow.UI
{
    /// <summary>
    /// "Out of moves" modal. Offers Retry / Menu. A "watch ad for +5 moves" button
    /// can be added later, wired to LevelController.GrantMoves via GameFlow.
    /// </summary>
    public class LoseScreen : UIScreen
    {
        [SerializeField] private GameFlow gameFlow;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;

        protected override void Awake()
        {
            base.Awake();
            if (retryButton != null) retryButton.onClick.AddListener(() => gameFlow.OnReplayPressed());
            if (menuButton != null) menuButton.onClick.AddListener(() => gameFlow.OnBackToLevelSelect());
        }
    }
}
