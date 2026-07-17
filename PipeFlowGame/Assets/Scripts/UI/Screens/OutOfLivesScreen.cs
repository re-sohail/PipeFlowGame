using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PipeFlow.App;
using PipeFlow.Save;

namespace PipeFlow.UI
{
    /// <summary>
    /// Shown (as a modal) when the player tries to start a level with no lives left.
    /// Displays the countdown to the next life and offers Wait / Menu, plus stubbed
    /// "watch ad for +1 life" (wired to ads at M7) and "buy full lives" (IAP later).
    /// </summary>
    public class OutOfLivesScreen : UIScreen
    {
        [SerializeField] private GameFlow gameFlow;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Button waitButton;      // dismiss, back to level select
        [SerializeField] private Button watchAdButton;   // stub: grants +1 life for now
        [SerializeField] private Button menuButton;

        protected override void Awake()
        {
            base.Awake();
            if (waitButton != null) waitButton.onClick.AddListener(OnDismiss);
            if (menuButton != null) menuButton.onClick.AddListener(OnDismiss);
            if (watchAdButton != null) watchAdButton.onClick.AddListener(OnWatchAd);
        }

        private void Update()
        {
            if (!IsShown || timerText == null || saveManager == null) return;
            timerText.SetText(FormatTime(saveManager.SecondsToNextLife()));
        }

        private void OnDismiss()
        {
            if (gameFlow != null) gameFlow.OnBackToLevelSelect();
        }

        private void OnWatchAd()
        {
            // Placeholder until the ads SDK lands (M7): grant a life, then let the player retry.
            if (saveManager != null) saveManager.AddLives(1);
            OnDismiss();
        }

        private static string FormatTime(long seconds)
        {
            if (seconds <= 0) return "Ready!";
            long m = seconds / 60;
            long s = seconds % 60;
            return $"{m:00}:{s:00}";
        }
    }
}
