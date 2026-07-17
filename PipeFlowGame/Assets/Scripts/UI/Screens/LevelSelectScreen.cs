using UnityEngine;
using UnityEngine.UI;
using PipeFlow.App;
using PipeFlow.Save;

namespace PipeFlow.UI
{
    /// <summary>
    /// M1 stub: a small fixed set of level buttons wired to global indices, so the
    /// full end-to-end flow can be exercised before the scrollable, catalog-driven
    /// level map (M2). Each button plays its index; locked levels are dimmed and
    /// non-interactive based on save state.
    /// </summary>
    public class LevelSelectScreen : UIScreen
    {
        [SerializeField] private GameFlow gameFlow;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private Button backButton;

        [Tooltip("Buttons in order; element index == global level index.")]
        [SerializeField] private Button[] levelButtons;

        protected override void Awake()
        {
            base.Awake();

            for (int i = 0; i < levelButtons.Length; i++)
            {
                int index = i; // capture per-iteration
                if (levelButtons[i] != null)
                    levelButtons[i].onClick.AddListener(() => OnLevelPressed(index));
            }

            if (backButton != null) backButton.onClick.AddListener(OnBack);
        }

        public override void OnBeforeShow(object args)
        {
            RefreshLockState();
        }

        private void RefreshLockState()
        {
            if (saveManager == null) return;

            for (int i = 0; i < levelButtons.Length; i++)
            {
                if (levelButtons[i] == null) continue;
                bool unlocked = saveManager.IsUnlocked(i);
                levelButtons[i].interactable = unlocked;
            }
        }

        private void OnLevelPressed(int index)
        {
            if (gameFlow != null) gameFlow.PlayLevel(index);
        }

        private void OnBack()
        {
            if (gameFlow != null) gameFlow.OnBackToMenu();
        }
    }
}
